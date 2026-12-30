using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using GoToWindow.Api;
using GoToWindow.Extensibility;
using GoToWindow.Extensibility.ViewModel;
using GoToWindow.Properties;
using GoToWindow.Updates;
using GoToWindow.ViewModels;
using log4net;

namespace GoToWindow.Windows
{
	public partial class MainWindow
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(MainWindow).Assembly, "GoToWindow");

		private bool _releasedControlKey;
		private bool _closeOnControlKeyUp;
		private bool _isClosed;

		/// <summary>
		/// Applications take the focus when one of their tabs is closed, this should not close the list
		/// </summary>
		public bool IsClosingEntry { get; private set; }

		private MainViewModel ViewModel => (MainViewModel)DataContext;

		public MainWindow()
		{
			InitializeComponent();
		}

		protected override void OnClosed(EventArgs e)
		{
			_isClosed = true;
			base.OnClosed(e);
		}

		public void ShortcutAgain()
		{
			if (!_releasedControlKey)
				_closeOnControlKeyUp = true;

			if (Keyboard.IsKeyDown(Key.LeftShift))
				ScrollToPreviousWindowEntry(1);
			else
				ScrollToNextWindowEntry(1);
		}

		public void SetFocus()
		{
			Activate();
			SearchTextBox.Focus();
		}

		private void WindowsListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
		{
			if (!Settings.Default.WindowListSingleClick)
				FocusSelectedWindowItem();
		}

		private void WindowsListView_MouseClick(object sender, MouseButtonEventArgs e)
		{
			if (Settings.Default.WindowListSingleClick)
				FocusSelectedWindowItem();
		}

		private void FocusSelectedWindowItem()
		{
			if (!(WindowsListView.SelectedItem is ISearchResult windowEntry)) return;

			windowEntry.Select();

			ViewModel.AskClose(this, true);
		}

		private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
		{
			if (ViewModel.Windows.View == null)
				return;

			WindowsListView.SelectedItem = ViewModel.ApplySearch(SearchTextBox.Text, WindowsListView.SelectedItem as ISearchResult);

			if (WindowsListView.SelectedItem != null)
				WindowsListView.ScrollIntoView(WindowsListView.SelectedItem);
		}

		public void DataReady()
		{
			_releasedControlKey = false;
			_closeOnControlKeyUp = false;

			var bestEntry = ViewModel.ApplySearch(SearchTextBox.Text, null);

			// Something was typed while the list was loading
			if (SearchTextBox.Text != "")
			{
				WindowsListView.SelectedItem = bestEntry;
				return;
			}

			WindowsListView.SelectedIndex = SearchResultsOrder.GetPreviousWindowIndex(WindowsListView.Items.Cast<ISearchResult>().ToArray());

			if (WindowsListView.SelectedItem != null)
				WindowsListView.ScrollIntoView(WindowsListView.SelectedItem);
		}

		private void SearchBox_MouseDown(object sender, MouseButtonEventArgs e)
		{
			SearchTextBox.Focus();
			SearchTextBox.CaretIndex = SearchTextBox.Text.Length;
		}

		private void SearchTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			switch (e.Key)
			{
				case Key.Enter:
					FocusSelectedWindowItem();
					break;

				case Key.Down:
					ScrollToNextWindowEntry(1);
					break;

				case Key.Up:
					ScrollToPreviousWindowEntry(1);
					break;

				case Key.PageDown:
					ScrollToNextWindowEntry(GetVisibleEntriesCount());
					break;

				case Key.PageUp:
					ScrollToPreviousWindowEntry(GetVisibleEntriesCount());
					break;

				default:
					return;
			}

			e.Handled = true;
		}

		private int GetVisibleEntriesCount()
		{
			// The list scrolls by entry, so its height is a number of entries
			var scrollViewer = FindScrollViewer(WindowsListView);
			return Math.Max(1, (int)(scrollViewer?.ViewportHeight ?? 1));
		}

		private static ScrollViewer FindScrollViewer(DependencyObject parent)
		{
			for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
			{
				var child = VisualTreeHelper.GetChild(parent, i);
				var scrollViewer = child as ScrollViewer ?? FindScrollViewer(child);

				if (scrollViewer != null)
					return scrollViewer;
			}

			return null;
		}

		private async void CloseSelectedWindowEntry()
		{
			if (IsClosingEntry || !(WindowsListView.SelectedItem is IClosableSearchResult entry)) return;

			IsClosingEntry = true;

			try
			{
				var closed = await CloseEntry(entry);

				if (_isClosed)
					return;

				if (closed)
					RemoveEntry(entry);

				// The focus can be lost a little later
				await Task.Delay(100);

				if (_isClosed || IsActive)
					return;

				if (closed)
				{
					WindowToForeground.ForceWindowToForeground(new WindowInteropHelper(this).Handle);
					SetFocus();
				}
				else
				{
					// The application is probably asking for a confirmation
					ViewModel.AskClose(this, false);
				}
			}
			catch (Exception exc)
			{
				Log.Error("Could not update the list after closing an entry", exc);
			}
			finally
			{
				IsClosingEntry = false;
			}
		}

		private static async Task<bool> CloseEntry(IClosableSearchResult entry)
		{
			try
			{
				return await Task.Run(entry.Close);
			}
			catch (Exception exc)
			{
				Log.Error("Could not close the selected entry", exc);
				return false;
			}
		}

		private void RemoveEntry(ISearchResult entry)
		{
			var index = WindowsListView.Items.IndexOf(entry);
			var wasSelected = ReferenceEquals(WindowsListView.SelectedItem, entry);

			ViewModel.Remove(entry);

			if (wasSelected)
				WindowsListView.SelectedIndex = Math.Min(index, WindowsListView.Items.Count - 1);
		}

		private void ScrollToPreviousWindowEntry(int count)
		{
			const int minIndex = 0;

			if (WindowsListView.SelectedIndex <= 0)
			{
				WindowsListView.SelectedIndex = WindowsListView.Items.Count - 1;
			}
			else
			{
				var newIndex = WindowsListView.SelectedIndex - count;

				WindowsListView.SelectedIndex = newIndex <= minIndex ? minIndex : newIndex;
			}
			WindowsListView.ScrollIntoView(WindowsListView.SelectedItem);
		}

		private void ScrollToNextWindowEntry(int count)
		{
			var maxIndex = WindowsListView.Items.Count - 1;

			if (WindowsListView.SelectedIndex >= maxIndex)
			{
				WindowsListView.SelectedIndex = 0;
			}
			else
			{
				var newIndex = WindowsListView.SelectedIndex + count;

				WindowsListView.SelectedIndex = newIndex >= maxIndex ? maxIndex : newIndex;
			}
			WindowsListView.ScrollIntoView(WindowsListView.SelectedItem);
		}

		private void WindowsListView_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				FocusSelectedWindowItem();
				e.Handled = true;
			}
		}

		private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
		{
			ViewModel.AskClose(this, true);
		}

		private void Window_Activated(object sender, EventArgs e)
		{
			Log.Debug("Window activated.");
		}

		private void Window_Deactivated(object sender, EventArgs e)
		{
			Log.Debug("Window deactivated.");
			ViewModel.AskClose(this, false);
		}

		private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			UpdateRowIndexVisibility();

			if (e.Key == Key.W && Keyboard.Modifiers == ModifierKeys.Control)
			{
				// Keeping the keys pressed would close all windows
				if (!e.IsRepeat)
					CloseSelectedWindowEntry();

				e.Handled = true;
			}

			if (e.Key == Key.Escape)
				ViewModel.AskClose(this, true);
		}

		private void UpdateRowIndexVisibility()
		{
			ViewModel.IsRowIndexVisible = Settings.Default.AlwaysShowRowIndex || Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.LeftAlt);
		}

		private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
		{
			UpdateRowIndexVisibility();

			// Otherwise the window menu would get the next key
			if (e.Key == Key.System && e.SystemKey == Key.LeftAlt)
				e.Handled = true;

			var controlVirtualKeyCode = KeyboardShortcut.FromString(Settings.Default.OpenShortcut).ControlVirtualKeyCode;
			if (KeyInterop.VirtualKeyFromKey(e.Key) != controlVirtualKeyCode && (e.Key != Key.System || e.SystemKey != Key.LeftAlt)) 
				return;

			if (_closeOnControlKeyUp)
				FocusSelectedWindowItem();

			_releasedControlKey = true;
		}
		
		private void Window_Loaded(object sender, RoutedEventArgs e)
		{
			WindowControlMenuDisabler.DisableControlMenu(
				new WindowInteropHelper(this).Handle
				);
		}

		private void UpdateButton_OnClick(object sender, RoutedEventArgs e)
		{
			AppUpdater.ShowUpdateWindow();
		}
	}
}

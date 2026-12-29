using System;
using System.ComponentModel;
using System.Windows;
using GoToWindow.Themes;
using GoToWindow.Updates;
using GoToWindow.ViewModels;
using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Navigation;

namespace GoToWindow.Windows
{
	public partial class SettingsWindow
	{
		public SettingsWindow()
		{
			Theme.Apply();
			InitializeComponent();
		}

		private void Window_Initialized(object sender, EventArgs e)
		{
			var help = Properties.Resources.Help;

			// The embedded browser does not know about the Windows dark mode
			if (Theme.IsDark)
				help = help.Replace("</style>", "html { scrollbar-base-color: #404040; scrollbar-track-color: #202020; scrollbar-arrow-color: #F2F2F2; } body { background: #202020; color: #F2F2F2; } a { color: #99EBFF; }</style>");

			HelpWebBrowser.NavigateToString(help);
		}

		private void OkButton_Click(object sender, RoutedEventArgs e)
		{
			((SettingsViewModel)DataContext).Apply();
			Close();
		}

		private void CancelButton_Click(object sender, RoutedEventArgs e)
		{
			Close();
		}

		private void UpdateNow_RequestNavigate(object sender, RequestNavigateEventArgs e)
		{
			AppUpdater.ShowUpdateWindow();
			Close();
			e.Handled = true;
		}

		private void OfficialWebsite_RequestNavigate(object sender, RequestNavigateEventArgs e)
		{
			Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
			e.Handled = true;
		}

		private void Window_Closing(object sender, CancelEventArgs e)
		{
			if (DataContext != null && !((SettingsViewModel)DataContext).Enabled)
				e.Cancel = true;
		}

		private void ShortcutKey_OnPreviewKeyDown(object sender, KeyEventArgs e)
		{
			e.Handled = true;

			if (e.IsUp)
				return;

			if (DataContext == null)
				return;

			((SettingsViewModel)DataContext).ShortcutKey = KeyInterop.VirtualKeyFromKey(e.Key);
		}
	}
}

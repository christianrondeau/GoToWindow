using System;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GoToWindow.Extensibility.ViewModel;
using GoToWindow.Plugins.ExpandBrowsersTabs.Contracts;

namespace GoToWindow.Plugins.ExpandBrowsersTabs.ViewModel
{
	public class TabSearchResult : SearchResultBase, IBasicSearchResult, IClosableSearchResult
	{
		private const int MaxCloseMilliseconds = 1000;

		private readonly IWindowSearchResult _item;
		private readonly ITab _tab;
		private string _error;

		public BitmapFrame Icon => _item.Icon;

		public string Title => _tab.Title;

		public string ProcessName => _item.ProcessName;

		public string Error => _error ?? _item.Error;

		public TabSearchResult(IWindowSearchResult item, ITab tab, Func<UserControl> viewCtor)
			: base(viewCtor)
		{
			_item = item;
			_tab = tab;
		}

		public void Select()
		{
			_item.Select();
			_tab.Select();
		}

		public bool Close()
		{
			try
			{
				if (!_tab.Close())
				{
					SetError("* Error: This tab cannot be closed from here");
					return false;
				}

				if (SpinWait.SpinUntil(() => { Thread.Sleep(10); return !_tab.IsOpen(); }, MaxCloseMilliseconds))
					return true;
			}
			catch (ElementNotAvailableException)
			{
				// Already closed
				return true;
			}

			SetError("* Waiting for the application to close this tab");
			return false;
		}

		private void SetError(string message)
		{
			_error = message;
			OnPropertyChanged("Error");
		}

		public bool IsShown(string searchQuery)
		{
			return IsShown(searchQuery, ProcessName, Title);
		}
	}
}

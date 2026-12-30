using System;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GoToWindow.Extensibility.ViewModel;
using GoToWindow.Plugins.ExpandBrowsersTabs.Contracts;
using log4net;

namespace GoToWindow.Plugins.ExpandBrowsersTabs.ViewModel
{
	public class TabSearchResult : SearchResultBase, IBasicSearchResult, IClosableSearchResult, IRankedSearchResult, ITabSearchResult
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(TabSearchResult).Assembly, "GoToWindow");

		private const int MaxCloseMilliseconds = 1000;

		private readonly IWindowSearchResult _item;
		private readonly ITab _tab;
		private string _error;

		public IWindowSearchResult Window => _item;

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

			try
			{
				_tab.Select();
			}
			catch (Exception exc)
			{
				// The tab was closed, or the application does not respond
				Log.Warn($"Could not select a tab of '{ProcessName}'", exc);
			}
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
			catch (Exception exc)
			{
				Log.Warn($"Could not close a tab of '{ProcessName}'", exc);
				SetError("* Error: Could not close this tab");
				return false;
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

		public int GetRank(string searchQuery)
		{
			return SearchHelper.GetRank(searchQuery, ProcessName, Title);
		}
	}
}

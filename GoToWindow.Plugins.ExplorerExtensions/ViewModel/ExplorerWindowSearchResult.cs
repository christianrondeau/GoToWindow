using System;
using System.Windows.Media.Imaging;
using GoToWindow.Extensibility.ViewModel;

namespace GoToWindow.Plugins.ExplorerExtensions.ViewModel
{
	public class ExplorerWindowSearchResult : SearchResultBase, IWindowSearchResult, IClosableSearchResult, IRankedSearchResult
	{
		private readonly IWindowSearchResult _window;

		public BitmapFrame Icon => _window.Icon;
		public string Title { get; }

		public string ProcessName => _window.ProcessName;
		public string Error => _window.Error;
		public IntPtr HWnd => _window.HWnd;

		public bool IsVisible => _window.IsVisible;

		public bool IsShown(string searchQuery)
		{
			return IsShown(searchQuery, ProcessName, Title);
		}

		public int GetRank(string searchQuery)
		{
			return SearchHelper.GetRank(searchQuery, ProcessName, Title);
		}

		public ExplorerWindowSearchResult(IWindowSearchResult window, string path)
			: base(() => window.View)
		{
			_window = window;
			Title = path;
		}

		public void Select()
		{
			_window.Select();
		}

		public bool Close()
		{
			var closed = (_window as IClosableSearchResult)?.Close() ?? false;
			OnPropertyChanged("Error");
			return closed;
		}

		public void SetError(string message)
		{
			_window.SetError(message);
			OnPropertyChanged("Error");
		}
	}
}
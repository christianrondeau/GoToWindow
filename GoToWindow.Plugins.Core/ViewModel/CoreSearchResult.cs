using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GoToWindow.Api;
using GoToWindow.Extensibility.ViewModel;
using GoToWindow.Plugins.Core.Utils;

namespace GoToWindow.Plugins.Core.ViewModel
{
	public class CoreSearchResult : SearchResultBase, IWindowSearchResult, IClosableSearchResult, IRankedSearchResult
	{
		private const int MaxCloseMilliseconds = 1000;

		private readonly IWindowEntry _entry;
		private BitmapFrame _icon;

		public BitmapFrame Icon => _icon ?? (_icon = LoadIcon());
		public string Title => _entry.Title;
		public string ProcessName => _entry.ProcessName;
		public IntPtr HWnd => _entry.HWnd;

		public bool IsVisible => _entry.IsVisible;
		public string Error { get; private set; }

		public CoreSearchResult(IWindowEntry entry, Func<UserControl> viewCtor)
			: base(viewCtor)
		{
			_entry = entry;
		}

		public void Select()
		{
			_entry.Focus();
		}

		public bool Close()
		{
			if (!_entry.Close())
			{
				SetError("* Error: Windows does not allow closing this window");
				return false;
			}

			if (SpinWait.SpinUntil(() => { Thread.Sleep(10); return !_entry.IsOpen(); }, MaxCloseMilliseconds))
				return true;

			SetError("* Waiting for the application to close this window");
			return false;
		}

		public bool IsShown(string searchQuery)
		{
			return IsShown(searchQuery, ProcessName, Title);
		}

		public int GetRank(string searchQuery)
		{
			return SearchHelper.GetRank(searchQuery, ProcessName, Title);
		}

		public void SetError(string message)
		{
			Error = message;
			OnPropertyChanged("Error");
		}

		private BitmapFrame LoadIcon()
		{
			string executable;

			using (var process = Process.GetProcessById((int) _entry.ProcessId))
			{
				executable = process.GetExecutablePath();
			}

			return IconLoader.LoadIcon(_entry.IconHandle, executable);
		}
	}
}
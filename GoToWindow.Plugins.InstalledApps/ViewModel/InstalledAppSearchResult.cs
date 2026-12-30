using System;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GoToWindow.Extensibility.ViewModel;
using log4net;

namespace GoToWindow.Plugins.InstalledApps.ViewModel
{
	public class InstalledAppSearchResult : SearchResultBase, IBasicSearchResult, IRankedSearchResult
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(InstalledAppSearchResult).Assembly, "GoToWindow");

		private const int AfterWindows = SearchHelper.StartOfWord * 2 + 1;

		private readonly InstalledApp _app;
		private bool _iconRequested;

		/// <summary>
		/// Only requested for the visible entries. Some icons take a long time to load, so they are shown later.
		/// </summary>
		public BitmapFrame Icon
		{
			get
			{
				if (_app.Icon == null && !_iconRequested)
				{
					_iconRequested = true;
					Task.Run(LoadIcon);
				}

				return _app.Icon;
			}
		}

		public string Title => _app.Name;

		public string ProcessName => "Launch";

		public string Error => null;

		public InstalledAppSearchResult(InstalledApp app, Func<UserControl> viewCtor)
			: base(viewCtor)
		{
			_app = app;
		}

		public void Select()
		{
			try
			{
				AppsFolder.Launch(_app.Id);
			}
			catch (Exception exc)
			{
				Log.Error($"Could not launch '{_app.Name}'", exc);
			}
		}

		public bool IsShown(string searchQuery)
		{
			return !string.IsNullOrWhiteSpace(searchQuery) && IsShown(searchQuery, Title);
		}

		public int GetRank(string searchQuery)
		{
			// There is no recent order to follow for applications, so Paint comes before MediBang Paint
			var startsWithQuery = Title.StartsWith(searchQuery.Trim(), StringComparison.CurrentCultureIgnoreCase);
			var rank = SearchHelper.GetRank(searchQuery, Title) * 2 + (startsWithQuery ? 1 : 0);

			// Always after the opened windows
			return rank - AfterWindows;
		}

		private void LoadIcon()
		{
			try
			{
				_app.Icon = AppsFolder.LoadIcon(_app.Id, AppsFolder.IconSize);
				OnPropertyChanged("Icon");
			}
			catch (Exception exc)
			{
				Log.Warn($"Could not load the icon of '{_app.Name}'", exc);
			}
		}
	}
}

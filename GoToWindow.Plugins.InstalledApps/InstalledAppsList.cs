using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using log4net;

namespace GoToWindow.Plugins.InstalledApps
{
	/// <summary>
	/// Reading the applications takes too long to do it every time the list is opened: keep them, and read them again in the background
	/// </summary>
	public class InstalledAppsList
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(InstalledAppsList).Assembly, "GoToWindow");

		// Windows takes a few seconds to update the applications after a shortcut was created or deleted
		private static readonly TimeSpan RefreshDelay = TimeSpan.FromSeconds(10);

		// Applications from the Microsoft Store do not create shortcuts
		private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(10);

		private readonly object _lock = new object();
		private readonly List<FileSystemWatcher> _watchers = new List<FileSystemWatcher>();
		private readonly Timer _timer;
		private bool _started;
		private long _loadedAt;

		public IReadOnlyList<InstalledApp> Apps { get; private set; } = Array.Empty<InstalledApp>();

		public InstalledAppsList()
		{
			_timer = new Timer(_ => Load());
		}

		public void Start()
		{
			lock (_lock)
			{
				if (_started)
					return;

				_started = true;
			}

			Task.Run(() =>
			{
				Watch(Environment.SpecialFolder.Programs);
				Watch(Environment.SpecialFolder.CommonPrograms);
				Load();
			});
		}

		public void RefreshIfOld()
		{
			var loadedAt = Interlocked.Read(ref _loadedAt);

			if (loadedAt != 0 && Stopwatch.GetElapsedTime(loadedAt) > MaxAge)
				RefreshLater();
		}

		private void RefreshLater()
		{
			_timer.Change(RefreshDelay, Timeout.InfiniteTimeSpan);
		}

		private void Load()
		{
			lock (_timer)
			{
				try
				{
					var known = Apps.ToLookup(app => (app.Name, app.Id));

					// Keep the known ones, because their icon may be loaded
					Apps = AppsFolder.Load()
						.Where(app => app.IsApplication)
						.Select(app => known[(app.Name, app.Id)].FirstOrDefault() ?? app)
						.OrderBy(app => app.Name, StringComparer.CurrentCultureIgnoreCase)
						.ToArray();

					Log.DebugFormat("Loaded {0} installed applications", Apps.Count);
				}
				catch (Exception exc)
				{
					Log.Error("Could not list the installed applications", exc);
				}

				Interlocked.Exchange(ref _loadedAt, Stopwatch.GetTimestamp());
			}
		}

		private void Watch(Environment.SpecialFolder folder)
		{
			try
			{
				var watcher = new FileSystemWatcher(Environment.GetFolderPath(folder))
				{
					IncludeSubdirectories = true,
					NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName
				};

				watcher.Created += (sender, e) => RefreshLater();
				watcher.Deleted += (sender, e) => RefreshLater();
				watcher.Renamed += (sender, e) => RefreshLater();
				watcher.EnableRaisingEvents = true;

				_watchers.Add(watcher);
			}
			catch (Exception exc)
			{
				Log.Warn($"Could not watch the {folder} folder", exc);
			}
		}
	}
}

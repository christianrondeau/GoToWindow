using System;
using System.Windows;
using GoToWindow.ViewModels;
using GoToWindow.Windows;
using log4net;
using Velopack;
using Velopack.Sources;

namespace GoToWindow.Updates
{
	public enum UpdateStatus
	{
		Undefined,
		Downloading,
		Restarting,
		Error
	}

	public class AppUpdater
	{
		private const string RepositoryUrl = "https://github.com/christianrondeau/GoToWindow";

		private static readonly ILog Log = LogManager.GetLogger(typeof(AppUpdater).Assembly, "GoToWindow");
		private static readonly Lazy<AppUpdater> LazyInstance = new Lazy<AppUpdater>(() => new AppUpdater());

		public static AppUpdater Instance => LazyInstance.Value;

		private readonly UpdateManager _updateManager;
		private UpdateInfo _updateInfo;

		private AppUpdater()
		{
			var customUpdateUrl = GetCustomUpdateUrl();

			_updateManager = customUpdateUrl != null
				? new UpdateManager(customUpdateUrl)
				: new UpdateManager(new GithubSource(RepositoryUrl, accessToken: null, prerelease: false));

			if (!_updateManager.IsInstalled)
				Log.Info("Updates are disabled because GoToWindow was not installed using the installer.");
		}

		/// <summary>
		/// Allows testing updates, using <c>-updateUrl</c> followed by a url or a local directory
		/// </summary>
		private static string GetCustomUpdateUrl()
		{
			var args = Environment.GetCommandLineArgs();
			var index = Array.IndexOf(args, "-updateUrl");
			return index != -1 && args.Length > index + 1 ? args[index + 1] : null;
		}

		public async void CheckForUpdates(Action<string> callback, Action<Exception> errCallback)
		{
			try
			{
				if (_updateManager.IsInstalled)
					_updateInfo = await _updateManager.CheckForUpdatesAsync();

				callback(_updateInfo?.TargetFullRelease.Version.ToString());
			}
			catch (Exception exc)
			{
				Log.Error("Error while trying to check for updates", exc);
				errCallback?.Invoke(exc);
			}
		}

		public async void Update(Action<UpdateStatus, int> progressCallback, Action<Exception> errCallback)
		{
			try
			{
				if (_updateInfo == null)
					throw new InvalidOperationException("Cannot update because no update is available.");

				progressCallback(UpdateStatus.Downloading, 0);
				Log.InfoFormat("Downloading version {0}...", _updateInfo.TargetFullRelease.Version);
				await _updateManager.DownloadUpdatesAsync(_updateInfo, progress => progressCallback(UpdateStatus.Downloading, progress));

				progressCallback(UpdateStatus.Restarting, 100);
				Log.Info("Shutting down to apply the update.");
				_updateManager.WaitExitThenApplyUpdates(_updateInfo.TargetFullRelease);
				Application.Current.Shutdown();
			}
			catch (Exception exc)
			{
				Log.Error("Error while trying to update", exc);
				errCallback?.Invoke(exc);
			}
		}

		public static void ShowUpdateWindow()
		{
			var updateWindow = new UpdateWindow();
			var updateViewModel = new UpdateViewModel();
			updateWindow.DataContext = updateViewModel;
			updateViewModel.Update();
			updateWindow.ShowDialog();
		}
	}
}

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using GoToWindow.Api;
using GoToWindow.Properties;
using GoToWindow.Updates;
using log4net;

namespace GoToWindow.ViewModels
{
	public enum CheckForUpdatesStatus
	{
		Undefined,
		Checking,
		UpdateAvailable,
		AlreadyUpToDate,
		Error
	}

	public class SettingsViewModel : NotifyPropertyChangedViewModelBase
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(SettingsViewModel).Assembly, "GoToWindow");

		private readonly IGoToWindowContext _context;

		protected SettingsViewModel()
		{

		}

		public SettingsViewModel(IGoToWindowContext context)
		{
			_context = context;
			_enabled = true;

			Load();
		}

		public bool WindowListSingleClick { get; set; }
		public bool KeepOpenOnLostFocus { get; set; }
		public bool AlwaysShowRowIndex { get; set; }
		public bool NoElevatedPrivilegesWarning { get; set; }
		public string Version { get; set; }
		public List<SettingsPluginViewModel> Plugins { get; protected set; }

		private int _shortcutPressesBeforeOpen;
		public int ShortcutPressesBeforeOpen
		{
			get => _shortcutPressesBeforeOpen;
			set
			{
				_shortcutPressesBeforeOpen = value;
				UpdateShortcutDescription();
			}
		}

		private string _latestAvailableRelease;
		public string LatestAvailableRelease
		{
			get => _latestAvailableRelease;
			set
			{
				_latestAvailableRelease = value;
				OnPropertyChanged("LatestAvailableRelease");
			}
		}

		private CheckForUpdatesStatus _updateAvailable;
		public CheckForUpdatesStatus UpdateAvailable
		{
			get => _updateAvailable;
			set
			{
				_updateAvailable = value;
				OnPropertyChanged("UpdateAvailable");
			}
		}

		private bool _enabled;
		public bool Enabled
		{
			get => _enabled;
			set
			{
				_enabled = value;
				OnPropertyChanged("Enabled");
			}
		}

		private ModifierVirtualKeys _shortcutControlKey;
		public ModifierVirtualKeys ShortcutControlKey
		{
			get => _shortcutControlKey;
			set
			{
				_shortcutControlKey = value;
				OnPropertyChanged("ShortcutControlKey");
				UpdateShortcutValidity();
				UpdateShortcutDescription();
			}
		}

		private bool _isShortcutInvalid;
		public bool IsShortcutInvalid
		{
			get => _isShortcutInvalid;
			set
			{
				_isShortcutInvalid = value;
				OnPropertyChanged("IsShortcutInvalid");
			}
		}

		private int _shortcutKey;
		public int ShortcutKey
		{
			get => _shortcutKey;
			set
			{
				_shortcutKey = value;
				OnPropertyChanged("ShortcutKey");
				UpdateShortcutValidity();
				UpdateShortcutDescription();
			}
		}

		private bool _showCustomShortcutKey;
		public bool ShowCustomShortcutKey
		{
			get => _showCustomShortcutKey;
			set
			{
				_showCustomShortcutKey = value;
				OnPropertyChanged("ShowCustomShortcutKey");
			}
		}

		public string ShortcutDescription => CreateShortcut().ToHumanReadableString();

		public void UpdateShortcutDescription()
		{
			OnPropertyChanged("ShortcutDescription");
		}

		public void Load()
		{
			// Settings
			WindowListSingleClick = Settings.Default.WindowListSingleClick;
			KeepOpenOnLostFocus = Settings.Default.KeepOpenOnLostFocus;
			AlwaysShowRowIndex = Settings.Default.AlwaysShowRowIndex;

			// Shortcut
			var shortcut = KeyboardShortcut.FromString(Settings.Default.OpenShortcut);
			ShortcutControlKey = Enum.IsDefined(typeof(ModifierVirtualKeys), shortcut.ControlVirtualKeyCode) ? (ModifierVirtualKeys)shortcut.ControlVirtualKeyCode : ModifierVirtualKeys.Undefined;
			ShortcutKey = shortcut.VirtualKeyCode;
			ShortcutPressesBeforeOpen = shortcut.ShortcutPressesBeforeOpen;

			// Warnings
			NoElevatedPrivilegesWarning = !WindowsRuntimeHelper.GetHasElevatedPrivileges();

			// Plugins
			var disabledPlugins = Settings.Default.DisabledPlugins ?? new StringCollection();

			Plugins = _context.PluginsContainer.Plugins
				.Select(plugin => new SettingsPluginViewModel
					{
						Id = plugin.Id,
						Enabled = !disabledPlugins.Contains(plugin.Id),
						Name = plugin.Title
					})
				.OrderBy(plugin => plugin.Name)
				.ToList();
			var currentVersion = Assembly.GetExecutingAssembly().GetName().Version;
			Version = $"{currentVersion.Major}.{currentVersion.Minor}.{currentVersion.Build}";

			// Updates
			UpdateAvailable = CheckForUpdatesStatus.Checking;
			AppUpdater.Instance.CheckForUpdates(CheckForUpdatesCallback, CheckForUpdatesError);
		}

		public void Apply()
		{
			// Update Shortcut
			var shortcut = CreateShortcut();
			Settings.Default.OpenShortcut = shortcut.ToString();
			_context.EnableKeyboardHook(shortcut);

			// Settings
			Settings.Default.WindowListSingleClick = WindowListSingleClick;
			Settings.Default.KeepOpenOnLostFocus = KeepOpenOnLostFocus;
			Settings.Default.AlwaysShowRowIndex = AlwaysShowRowIndex;

			// Plugins
			var disabledPlugins = new StringCollection();
			disabledPlugins.AddRange(Plugins.Where(plugin => !plugin.Enabled).Select(plugin => plugin.Id).ToArray());
			Settings.Default.DisabledPlugins = disabledPlugins;

			// Save
			Settings.Default.Save();
			Log.InfoFormat("Settings updated. Shortcut is '{0}' ({1})", shortcut.ToHumanReadableString(), shortcut);
		}

		private KeyboardShortcut CreateShortcut()
		{
			// ReSharper disable RedundantArgumentName
			return new KeyboardShortcut
				(
				controlVirtualKeyCode: (int) ShortcutControlKey,
				virtualKeyCode: ShortcutKey,
				shortcutPressesBeforeOpen: ShortcutPressesBeforeOpen
				);
			// ReSharper restore RedundantArgumentName
		}

		private void CheckForUpdatesCallback(string latestVersion)
		{
			UpdateAvailable = latestVersion != null ? CheckForUpdatesStatus.UpdateAvailable : CheckForUpdatesStatus.AlreadyUpToDate;
			LatestAvailableRelease = latestVersion;
		}

		private void CheckForUpdatesError(Exception exc)
		{
			UpdateAvailable = CheckForUpdatesStatus.Error;
			Enabled = true;
		}

		private void UpdateShortcutValidity()
		{
			IsShortcutInvalid = !CheckShortcutValidity();
		}

		private bool CheckShortcutValidity()
		{
			if (ShortcutControlKey == ModifierVirtualKeys.Undefined)
				return false;

			if (ShortcutKey == 0)
				return false;

			return new KeyboardShortcut((int)ShortcutControlKey, ShortcutKey, ShortcutKey).IsValid;
		}
	}
}

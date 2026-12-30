using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using GoToWindow.Extensibility;
using GoToWindow.Extensibility.Controls;
using GoToWindow.Extensibility.ViewModel;
using GoToWindow.Plugins.InstalledApps.ViewModel;

namespace GoToWindow.Plugins.InstalledApps
{
	[Export(GoToWindowConstants.PluginContractName, typeof(IGoToWindowPlugin))]
	public class InstalledAppsPlugin : IPreloadedPlugin
	{
		private readonly InstalledAppsList _installedApps = new InstalledAppsList();

		public string Id => "GoToWindow.InstalledApps";

		public string Title => "GoToWindow Installed Apps";

		public GoToWindowPluginSequence Sequence => GoToWindowPluginSequence.AfterCore;

		public void Preload()
		{
			_installedApps.Start();
		}

		public void BuildList(List<ISearchResult> list)
		{
			// When the plugin was just enabled in the settings
			_installedApps.Start();
			_installedApps.RefreshIfOld();

			// After the windows, but before commands such as Windows Search
			var index = list.FindIndex(result => result is IBasicCommandResult);

			list.InsertRange(
				index == -1 ? list.Count : index,
				_installedApps.Apps.Select(app => new InstalledAppSearchResult(app, () => new BasicListEntry())));
		}
	}
}

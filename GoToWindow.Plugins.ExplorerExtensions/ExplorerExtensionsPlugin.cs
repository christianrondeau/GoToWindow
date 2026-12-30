using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using GoToWindow.Extensibility;
using GoToWindow.Extensibility.ViewModel;
using GoToWindow.Plugins.ExplorerExtensions.ViewModel;
using log4net;

namespace GoToWindow.Plugins.ExplorerExtensions
{
	[Export(GoToWindowConstants.PluginContractName, typeof(IGoToWindowPlugin))]
	public class ExplorerExtensionsPlugin : IGoToWindowPlugin
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(ExplorerExtensionsPlugin).Assembly, "GoToWindow");
		private List<ExplorerFolder> _explorerWindows;

		public string Id => "GoToWindow.ExplorerExtensions";

		public string Title => "GoToWindow Explorer Extensions";

		public GoToWindowPluginSequence Sequence => GoToWindowPluginSequence.AfterCore;

		public void BuildList(List<ISearchResult> list)
		{
			for (var i = 0; i < list.Count; i++)
			{
				var result = list[i];
				var window = result as IWindowSearchResult;

				if (window == null || !string.Equals(window.ProcessName, "explorer", StringComparison.OrdinalIgnoreCase)) continue;

				list[i] = ProcessExplorerWindow(window);
			}

			list.Add(new OpenExplorerCommandResult());

			_explorerWindows = null;
		}

		private void UpdateExplorerWindows()
		{
			if (_explorerWindows != null)
				return;

			_explorerWindows = new List<ExplorerFolder>();

			// Late bound, because COM references are not supported by dotnet build
			dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
			var shellWindows = shell.Windows();

			for (var i = 0; i < shellWindows.Count; i++)
			{
				try
				{
					var explorer = shellWindows.Item(i);

					if (explorer == null) continue; // Closed since we got the list

					_explorerWindows.Add(new ExplorerFolder(new IntPtr((long)explorer.HWND), (string)explorer.LocationName, (string)explorer.LocationURL));
				}
				catch (Exception exc)
				{
					// The window may be closing or hung, this should not affect the others
					Log.Warn("Could not read the location of an explorer window", exc);
				}
			}
		}

		/// <summary>
		/// Explorer tabs share the same window, and only its title tells which one is active
		/// </summary>
		private string GetActiveLocation(IWindowSearchResult window)
		{
			var folders = _explorerWindows.Where(folder => folder.HWnd == window.HWnd).ToArray();

			if (folders.Length > 1)
			{
				var matches = folders
					.Where(folder => !string.IsNullOrEmpty(folder.Name) && window.Title?.StartsWith(folder.Name, StringComparison.CurrentCulture) == true)
					.ToArray();

				var longestName = matches.Select(folder => folder.Name.Length).DefaultIfEmpty().Max();
				folders = matches.Where(folder => folder.Name.Length == longestName).ToArray();
			}

			return folders.Length == 1 ? folders[0].Url : null;
		}

		private record ExplorerFolder(IntPtr HWnd, string Name, string Url);

		private IWindowSearchResult ProcessExplorerWindow(IWindowSearchResult window)
		{
			try
			{
				UpdateExplorerWindows();

				var locationUrl = GetActiveLocation(window);

				if (string.IsNullOrEmpty(locationUrl) || !Uri.IsWellFormedUriString(locationUrl, UriKind.Absolute))
					return window;

				return new ExplorerWindowSearchResult(window, new Uri(locationUrl).LocalPath);
			}
			catch (Exception exc)
			{
				Log.Error("Could not extract path from explorer window", exc);
			}

			return window;
		}
	}
}

using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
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
		private Dictionary<IntPtr, string> _explorerWindows;

		public string Id => "GoToWindow.ExplorerExtensions";

		public string Title => "GoToWindow Explorer Extensions";

		public GoToWindowPluginSequence Sequence => GoToWindowPluginSequence.AfterCore;

		public void BuildList(List<ISearchResult> list)
		{
			for (var i = 0; i < list.Count; i++)
			{
				var result = list[i];
				var window = result as IWindowSearchResult;

				if (window == null || window.ProcessName != "explorer") continue;

				list[i] = ProcessExplorerWindow(window);
			}

			list.Add(new OpenExplorerCommandResult());

			_explorerWindows = null;
		}

		private void UpdateExplorerWindows()
		{
			if (_explorerWindows != null)
				return;

			_explorerWindows = new Dictionary<IntPtr, string>();

			// Late bound, because COM references are not supported by dotnet build
			dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
			var shellWindows = shell.Windows();

			for (var i = 0; i < shellWindows.Count; i++)
			{
				try
				{
					var explorer = shellWindows.Item(i);

					if (explorer == null) continue; // Closed since we got the list

					// Explorer tabs share the same window handle: keep the first one
					_explorerWindows.TryAdd(new IntPtr((long)explorer.HWND), (string)explorer.LocationURL);
				}
				catch (Exception exc)
				{
					// The window may be closing or hung, this should not affect the others
					Log.Warn("Could not read the location of an explorer window", exc);
				}
			}
		}

		private IWindowSearchResult ProcessExplorerWindow(IWindowSearchResult window)
		{
			try
			{
				UpdateExplorerWindows();

				if (!_explorerWindows.TryGetValue(window.HWnd, out var locationUrl))
					return window;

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

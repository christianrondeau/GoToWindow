using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using GoToWindow.Extensibility.ViewModel;
using GoToWindow.Plugins.ExpandBrowsersTabs.Browsers;
using GoToWindow.Plugins.ExpandBrowsersTabs.Contracts;
using log4net;

namespace GoToWindow.Plugins.ExpandBrowsersTabs.Explorer
{
	/// <summary>
	/// Windows with a single tab are left as is, since the Explorer Extensions plugin already shows their path
	/// </summary>
	public class ExplorerTabsFinder : BrowserTabsFinder, ITabsFinder
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(ExplorerTabsFinder).Assembly, "GoToWindow");

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string className, string windowName);

		public override bool CanGetTabsOfWindow(IWindowSearchResult item, out string errorMessage)
		{
			errorMessage = null;
			return HasManyTabs(item.HWnd) && base.CanGetTabsOfWindow(item, out errorMessage);
		}

		public override IEnumerable<ITab> GetTabsOfWindow(IntPtr hWnd)
		{
			var tabs = base.GetTabsOfWindow(hWnd).ToArray();
			var paths = ExplorerTabPaths.Match(tabs.Select(tab => tab.Title).ToArray(), GetFolders(hWnd));

			for (var i = 0; i < tabs.Length; i++)
				tabs[i].Title = paths[i] ?? tabs[i].Title;

			return tabs;
		}

		private static bool HasManyTabs(IntPtr hWnd)
		{
			const string tabClassName = "ShellTabWindowClass";

			var firstTab = FindWindowEx(hWnd, IntPtr.Zero, tabClassName, null);
			return firstTab != IntPtr.Zero && FindWindowEx(hWnd, firstTab, tabClassName, null) != IntPtr.Zero;
		}

		private static List<ExplorerFolder> GetFolders(IntPtr hWnd)
		{
			var folders = new List<ExplorerFolder>();

			try
			{
				// Late bound, because COM references are not supported by dotnet build
				dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
				var shellWindows = shell.Windows();

				for (var i = 0; i < shellWindows.Count; i++)
				{
					var explorer = shellWindows.Item(i);

					if (explorer != null && new IntPtr((long)explorer.HWND) == hWnd)
						folders.Add(new ExplorerFolder((string)explorer.LocationName, GetPath((string)explorer.LocationURL)));
				}
			}
			catch (Exception exc)
			{
				// The names of the tabs can still be shown
				Log.Warn("Could not read the paths of the explorer tabs", exc);
				folders.Clear();
			}

			return folders;
		}

		private static string GetPath(string url)
		{
			return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.IsFile ? uri.LocalPath : null;
		}
	}
}

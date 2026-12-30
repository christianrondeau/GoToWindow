using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoToWindow.Extensibility;
using GoToWindow.Extensibility.Controls;
using GoToWindow.Extensibility.ViewModel;
using GoToWindow.Plugins.ExpandBrowsersTabs.Browsers;
using GoToWindow.Plugins.ExpandBrowsersTabs.Contracts;
using GoToWindow.Plugins.ExpandBrowsersTabs.Explorer;
using GoToWindow.Plugins.ExpandBrowsersTabs.NotepadPlusPlus;
using GoToWindow.Plugins.ExpandBrowsersTabs.ViewModel;
using log4net;

namespace GoToWindow.Plugins.ExpandBrowsersTabs
{
	[Export(GoToWindowConstants.PluginContractName, typeof(IGoToWindowPlugin))]
	public class ExpandBrowsersTabsPlugin : IGoToWindowPlugin
	{
		private const int TimeoutMilliseconds = 1500;

		private static readonly ILog Log = LogManager.GetLogger(typeof(ExpandBrowsersTabsPlugin).Assembly, "GoToWindow");

		public string Id => "GoToWindow.ExpandBrowsersTabs";

		public string Title => "GoToWindow Expand Browser Tabs";

		public GoToWindowPluginSequence Sequence => GoToWindowPluginSequence.AfterCore;

		private static readonly IDictionary<string, Func<ITabsFinder>> TabsFinders = new Dictionary<string, Func<ITabsFinder>>(StringComparer.OrdinalIgnoreCase)
		{
			{ "chrome", () => new BrowserTabsFinder() },
			{ "msedge", () => new BrowserTabsFinder() },
			{ "firefox", () => new BrowserTabsFinder() },
			{ "WindowsTerminal", () => new BrowserTabsFinder() },
			{ "explorer", () => new ExplorerTabsFinder() },
			{ "notepad++", () => new NotepadPlusPlusTabsFinder() }
		};

		public void BuildList(List<ISearchResult> list)
		{
			var finders = new Dictionary<string, ITabsFinder>();

			for (var index = list.Count - 1; index >= 0; index--)
			{
				var item = list[index] as IWindowSearchResult;

				var browserName = item?.ProcessName;

				if (browserName == null)
					continue;

				if (!finders.TryGetValue(browserName, out ITabsFinder finder))
				{
					if (TabsFinders.TryGetValue(browserName, out Func<ITabsFinder> finderCtor))
						finder = finderCtor();
					else
						continue;

					finders.Add(browserName, finder);
				}

				if (!finder.CanGetTabsOfWindow(item, out string errorMessage))
				{
					if (errorMessage != null)
						item.SetError(errorMessage);

					continue;
				}

				IEnumerable<ITab> tabs = null;

				var tokenSource = new CancellationTokenSource();
				var token = tokenSource.Token;

				var task = Task.Factory.StartNew(() => tabs = finder.GetTabsOfWindow(item.HWnd).ToArray(), token);

				try
				{
					if (!task.Wait(TimeoutMilliseconds, token))
					{
						item.SetError("* Error: Timeout trying to get tabs");
						Log.WarnFormat("Timeout trying to get tabs for '{0}'", browserName);
						continue;
					}
				}
				catch (AggregateException exc)
				{
					// The window may be closing, this should not affect the others
					item.SetError("* Error: Could not get tabs");
					Log.Warn($"Could not get tabs for '{browserName}'", exc);
					continue;
				}

				var tabResults = tabs.Select(tab => ConvertTabToResult(item, tab)).ToArray();

				if (tabResults.Length <= 0) continue;

				list.RemoveAt(index);
				list.InsertRange(index, tabResults);
			}
		}

		private static ISearchResult ConvertTabToResult(IWindowSearchResult item, ITab tab)
		{
			return new TabSearchResult(item, tab, () => new BasicListEntry());
		}
	}
}

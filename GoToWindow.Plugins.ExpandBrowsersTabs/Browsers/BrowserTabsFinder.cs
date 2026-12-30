using System;
using System.Collections.Generic;
using System.Windows.Automation;
using GoToWindow.Plugins.ExpandBrowsersTabs.Common;
using GoToWindow.Plugins.ExpandBrowsersTabs.Contracts;

namespace GoToWindow.Plugins.ExpandBrowsersTabs.Browsers
{
	/// <summary>
	/// Finds the tabs of Chrome, Edge, Firefox and Windows Terminal. Only relies on the type of the elements, because their names and hierarchy
	/// change between browsers, versions and languages.
	/// </summary>
	public class BrowserTabsFinder : UIAutomationTabsFinderBase, ITabsFinder
	{
		public virtual IEnumerable<ITab> GetTabsOfWindow(IntPtr hWnd)
		{
			var tabs = new List<ITab>();

			// Gets the properties of all elements at once, instead of asking the browser for each of them
			var cacheRequest = new CacheRequest();
			cacheRequest.Add(AutomationElement.NameProperty);
			cacheRequest.Add(AutomationElement.ControlTypeProperty);

			using (cacheRequest.Activate())
			{
				var tabBarElement = FindTabBar(AutomationElement.FromHandle(hWnd));

				if (tabBarElement == null)
					return tabs;

				var isTab = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem);

				foreach (AutomationElement tabElement in tabBarElement.FindAll(TreeScope.Descendants, isTab))
					tabs.Add(new AutomationTab(tabElement.Cached.Name, tabElement));
			}

			return tabs;
		}

		/// <summary>
		/// Web pages are skipped: they can be very large, and contain tabs too
		/// </summary>
		private static AutomationElement FindTabBar(AutomationElement window)
		{
			var elements = new Queue<AutomationElement>();
			elements.Enqueue(window);

			while (elements.Count > 0)
			{
				foreach (AutomationElement child in elements.Dequeue().FindAll(TreeScope.Children, Condition.TrueCondition))
				{
					if (child.Cached.ControlType == ControlType.Tab)
						return child;

					if (child.Cached.ControlType != ControlType.Document)
						elements.Enqueue(child);
				}
			}

			return null;
		}
	}
}

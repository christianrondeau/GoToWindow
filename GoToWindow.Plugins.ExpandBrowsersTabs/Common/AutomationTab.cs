using System.Windows.Automation;
using GoToWindow.Api;
using GoToWindow.Plugins.ExpandBrowsersTabs.Contracts;

namespace GoToWindow.Plugins.ExpandBrowsersTabs.Common
{
	public class AutomationTab : TabBase, ITab
	{
		private readonly AutomationElement _tabElement;

		public AutomationTab(string title, AutomationElement tabElement)
			: base(title)
		{
			_tabElement = tabElement;
		}

		public void Select()
		{
			if (_tabElement.TryGetCurrentPattern(SelectionItemPattern.Pattern, out object o))
			{
				((SelectionItemPattern)o).Select();
			}
			else
			{
				var pos = _tabElement.GetClickablePoint();
				MouseSend.Click((int)pos.X, (int)pos.Y);
			}
		}
	}
}

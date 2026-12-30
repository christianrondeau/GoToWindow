using System;
using System.Linq;
using System.Windows.Automation;
using GoToWindow.Api;
using GoToWindow.Plugins.ExpandBrowsersTabs.Contracts;

namespace GoToWindow.Plugins.ExpandBrowsersTabs.Common
{
	public class AutomationTab : TabBase, ITab
	{
		private readonly AutomationElement _tabElement;
		private AutomationElement _tabBarElement;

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

		public bool Close()
		{
			_tabBarElement = TreeWalker.ControlViewWalker.GetParent(_tabElement);

			var isButton = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);

			foreach (AutomationElement button in _tabElement.FindAll(TreeScope.Descendants, isButton))
			{
				if (!IsCloseButton(button) || !button.TryGetCurrentPattern(InvokePattern.Pattern, out object o))
					continue;

				((InvokePattern)o).Invoke();
				return true;
			}

			return false;
		}

		public bool IsOpen()
		{
			try
			{
				// Windows Terminal and Explorer keep the elements of closed tabs, but remove them from the tab bar
				return _tabBarElement == null || _tabBarElement
					.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem))
					.Cast<AutomationElement>()
					.Any(element => Automation.Compare(element, _tabElement));
			}
			catch (ElementNotAvailableException)
			{
				return false;
			}
		}

		/// <summary>
		/// Tabs can have other buttons, e.g. to mute them. The name is not used, because it depends on the language.
		/// </summary>
		private static bool IsCloseButton(AutomationElement button)
		{
			return button.Current.ClassName.Contains("close", StringComparison.OrdinalIgnoreCase)
				|| button.Current.AutomationId.Contains("close", StringComparison.OrdinalIgnoreCase);
		}
	}
}

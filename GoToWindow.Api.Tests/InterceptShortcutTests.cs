using System;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GoToWindow.Api.Tests
{
	[TestClass]
	[TestCategory("Desktop")]
	public class InterceptShortcutTests
	{
		[TestMethod]
		public void CanInterceptAltTab()
		{
			Assert.IsTrue(IsIntercepted(ModifierVirtualKeys.LAlt, KeyboardSend.LAlt, 1), "Alt + Tab was not intercepted");
		}

		[TestMethod]
		public void CanInterceptWinTab()
		{
			Assert.IsTrue(IsIntercepted(ModifierVirtualKeys.LWin, KeyboardSend.LWin, 1), "Win + Tab was not intercepted");
		}

		[TestMethod]
		public void CanInterceptWinTabTab()
		{
			Assert.IsTrue(IsIntercepted(ModifierVirtualKeys.LWin, KeyboardSend.LWin, 2), "Win + Tab + Tab was not intercepted");
		}

		private static bool IsIntercepted(ModifierVirtualKeys modifier, byte modifierKey, int presses)
		{
			using (var intercepted = new ManualResetEventSlim())
			using (KeyboardHook.Hook(new KeyboardShortcut((int)modifier, KeyboardSend.Tab, presses), intercepted.Set))
			{
				KeyboardSend.KeyDown(modifierKey);
				for (var i = 0; i < presses; i++)
					KeyboardSend.KeyPress(KeyboardSend.Tab);
				KeyboardSend.KeyUp(modifierKey);

				return intercepted.Wait(TimeSpan.FromSeconds(5));
			}
		}
	}
}

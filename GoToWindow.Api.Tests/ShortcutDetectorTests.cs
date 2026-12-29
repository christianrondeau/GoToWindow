using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GoToWindow.Api.Tests
{
	[TestClass]
	public class ShortcutDetectorTests
	{
		private const int Tab = 0x09;
		private const int Right = 0x27;
		private const int LShift = 0xA0;
		private const int LWin = (int)ModifierVirtualKeys.LWin;
		private const int LAlt = (int)ModifierVirtualKeys.LAlt;
		private const int LCtrl = (int)ModifierVirtualKeys.LCtrl;

		private ShortcutDetector _detector;

		private void Given(int modifier, int presses) => _detector = new ShortcutDetector(new KeyboardShortcut(modifier, Tab, presses));
		private ShortcutAction TabDown() => _detector.Process(Tab, true, true);
		private ShortcutAction Down(int key) => _detector.Process(key, true, false);
		private ShortcutAction Up(int key) => _detector.Process(key, false, false);

		[TestMethod]
		public void TwoPresses_AreHiddenFromWindows()
		{
			Given(LWin, 2);
			Assert.AreEqual(ShortcutAction.Pass, Down(LWin));
			Assert.AreEqual(ShortcutAction.Swallow, TabDown());
			Assert.IsTrue(_detector.IsPending);
			Assert.AreEqual(ShortcutAction.Swallow, Up(Tab));
			Assert.AreEqual(ShortcutAction.Trigger, TabDown());
			Assert.IsFalse(_detector.IsPending);
			Assert.AreEqual(ShortcutAction.Swallow, Up(Tab));
			Assert.AreEqual(ShortcutAction.Trigger, TabDown(), "Pressing again selects the next window");
			Assert.AreEqual(ShortcutAction.Swallow, Up(Tab));
			Assert.AreEqual(ShortcutAction.Pass, Up(LWin));
		}

		[TestMethod]
		public void SinglePress_IsReplayedWhenModifierIsReleased()
		{
			Given(LWin, 2);
			TabDown();
			Up(Tab);
			Assert.AreEqual(ShortcutAction.Replay, Up(LWin));
			Assert.IsFalse(_detector.Expire(), "Must not be sent twice");
			Assert.AreEqual(ShortcutAction.Swallow, TabDown(), "Must start over");
		}

		[TestMethod]
		public void HoldingWin_WaitsForTheSecondPress()
		{
			Given(LWin, 2);
			TabDown();
			Up(Tab);
			Assert.IsTrue(_detector.IsPending);
			Assert.IsFalse(_detector.IsExpirable);
		}

		[TestMethod]
		public void HoldingAlt_LeavesTheSwitcherToWindowsUntilReleased()
		{
			Given(LAlt, 2);
			TabDown();
			Up(Tab);
			Assert.IsTrue(_detector.IsExpirable);
			Assert.IsTrue(_detector.Expire());
			Assert.IsFalse(_detector.Expire(), "Must not be sent twice");
			Assert.AreEqual(ShortcutAction.Pass, TabDown());
			Assert.AreEqual(ShortcutAction.Pass, Up(Tab));
			Assert.AreEqual(ShortcutAction.Pass, Down(Right));
			Assert.AreEqual(ShortcutAction.Pass, TabDown());
			Up(Tab);
			Assert.AreEqual(ShortcutAction.Pass, Up(LAlt));
			Assert.AreEqual(ShortcutAction.Swallow, TabDown(), "Must start over");
		}

		[TestMethod]
		public void HoldingTheKey_IsNotASecondPress()
		{
			Given(LWin, 2);
			TabDown();
			Assert.AreEqual(ShortcutAction.Swallow, TabDown());
			Assert.IsTrue(_detector.IsPending);
		}

		[TestMethod]
		public void OtherKey_CancelsWinShortcutAndPassesThrough()
		{
			Given(LWin, 2);
			TabDown();
			Up(Tab);
			Assert.AreEqual(ShortcutAction.Pass, Down('L'));
			Assert.IsFalse(_detector.IsPending);
			Assert.AreEqual(ShortcutAction.Swallow, TabDown());
		}

		[TestMethod]
		public void OtherKey_IsReplayedInOrderWithAlt()
		{
			Given(LAlt, 2);
			TabDown();
			Up(Tab);
			Assert.AreEqual(ShortcutAction.Replay, Down(Right));
			Assert.AreEqual(ShortcutAction.Pass, Up(Right));
		}

		[TestMethod]
		public void Shift_DoesNotStartOver()
		{
			Given(LWin, 2);
			TabDown();
			Up(Tab);
			TabDown();
			Up(Tab);
			Assert.AreEqual(ShortcutAction.Pass, Down(LShift));
			Assert.AreEqual(ShortcutAction.Trigger, TabDown());
		}

		[TestMethod]
		public void ApplicationShortcuts_AreNotHeldBack()
		{
			Given(LCtrl, 2);
			Assert.AreEqual(ShortcutAction.Pass, TabDown());
			Assert.IsFalse(_detector.IsPending);
			Assert.AreEqual(ShortcutAction.Pass, Up(Tab));
			Assert.AreEqual(ShortcutAction.Trigger, TabDown());
		}

		[TestMethod]
		public void OnePressShortcut_TriggersImmediately()
		{
			Given(LAlt, 1);
			Assert.AreEqual(ShortcutAction.Trigger, TabDown());
			Assert.AreEqual(ShortcutAction.Swallow, Up(Tab));
			Assert.AreEqual(ShortcutAction.Pass, Up(LAlt));
		}
	}
}

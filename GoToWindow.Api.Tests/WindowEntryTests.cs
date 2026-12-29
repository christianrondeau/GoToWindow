using System;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GoToWindow.Api.Tests
{
	[TestClass]
	[TestCategory("Desktop")]
	public class WindowEntryTests
	{
		[TestMethod]
		public void CanGiveFocusToAWindow()
		{
			using (var app1 = new GivenAnApp("GoToWindow.GetGetWindowEntry_FromTestWindow1"))
			{
				var window1 = WindowEntryFactory.Create(app1.Process.MainWindowHandle);

				using (var app2 = new GivenAnApp("GoToWindow.GetGetWindowEntry_FromTestWindow2"))
				{
					var window2 = WindowEntryFactory.Create(app2.Process.MainWindowHandle);

					window2.Focus();

					Assert.IsFalse(window1.IsForeground());
					Assert.IsTrue(window2.IsForeground());

					window1.Focus();

					Assert.IsTrue(window1.IsForeground());
				}
			}
		}

		[TestMethod]
		public void CanGiveFocusToAWindow_WhenTheStartMenuIsOpen()
		{
			using (var app = new GivenAnApp("GoToWindow.CanGiveFocus_WhenTheStartMenuIsOpen"))
			{
				var window = WindowEntryFactory.Create(app.Process.MainWindowHandle);
				Assert.IsTrue(window.Focus());

				KeyboardSend.KeyPress(KeyboardSend.LWin);
				Assert.IsTrue(SpinWait.SpinUntil(() => !window.IsForeground(), TimeSpan.FromSeconds(5)), "The Start menu did not open");
				Thread.Sleep(500);

				Assert.IsTrue(window.Focus());
				Assert.IsTrue(window.IsForeground());
			}
		}

		[TestMethod]
		public void ToString_GetsTheWindowTitle()
		{
			Assert.AreEqual("process (1234): \"Title\"", new WindowEntry { Title = "Title", ProcessId = 1234, ProcessName = "process" }.ToString());
		}
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GoToWindow.Api.Tests
{
	[TestClass]
	[TestCategory("Desktop")]
	public class WindowListFactoryTests
	{
		private const int GWL_EXSTYLE = -20;
		private const int WS_EX_NOACTIVATE = 0x08000000;
		private const uint SWP_NOSIZE_NOMOVE_NOACTIVATE = 0x0013;
		private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

		[DllImport("user32.dll")]
		private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

		[DllImport("user32.dll")]
		private static extern int GetWindowLong(IntPtr hWnd, int index);

		[DllImport("user32.dll")]
		private static extern int SetWindowLong(IntPtr hWnd, int index, int value);

		[TestMethod]
		public void CanGetAListOfActiveWindows_VerifyTestProcess()
		{
			using (var app = new GivenAnApp("GoToWindow.CanGetAListOfActiveWindows_VerifyTestProcess"))
			{
				var windowsList = WindowsListFactory.Load();
				var windows = windowsList.Windows;

				AssertExists(windows, app.ExpectedWindow);
			}
		}

		[TestMethod]
		public void WindowsAlwaysOnTop_AreAfterOtherWindows_UnlessActive()
		{
			using (var topmost = new GivenAnApp("GoToWindow.WindowsAlwaysOnTop_Topmost"))
			using (var normal = new GivenAnApp("GoToWindow.WindowsAlwaysOnTop_Normal"))
			{
				SetWindowPos(topmost.ExpectedWindow.HWnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE_NOMOVE_NOACTIVATE);

				try
				{
					WindowsListFactory.ActiveWindow = IntPtr.Zero;
					Assert.IsTrue(IndexOf(topmost) > IndexOf(normal));

					WindowsListFactory.ActiveWindow = topmost.ExpectedWindow.HWnd;
					Assert.AreEqual(0, IndexOf(topmost));
				}
				finally
				{
					WindowsListFactory.ActiveWindow = IntPtr.Zero;
				}
			}
		}

		[TestMethod]
		public void WindowsThatCannotBeActivated_AreNotListed()
		{
			using (var app = new GivenAnApp("GoToWindow.WindowsThatCannotBeActivated"))
			{
				Assert.AreNotEqual(-1, IndexOf(app));

				var hWnd = app.ExpectedWindow.HWnd;
				SetWindowLong(hWnd, GWL_EXSTYLE, (GetWindowLong(hWnd, GWL_EXSTYLE) | WS_EX_NOACTIVATE) & ~0x00040000);

				Assert.AreEqual(-1, IndexOf(app));
			}
		}

		[TestMethod]
		public void CanCloseAWindow()
		{
			using (var app = new GivenAnApp("GoToWindow.CanCloseAWindow"))
			{
				Assert.IsTrue(WindowsListFactory.Load().Windows[IndexOf(app)].Close());
				Assert.IsTrue(app.Process.WaitForExit(5000));
			}
		}

		private static int IndexOf(GivenAnApp app)
		{
			return WindowsListFactory.Load().Windows.ToList().FindIndex(app.ExpectedWindow.IsSameWindow);
		}

		private void AssertExists(IList<IWindowEntry> windows, IWindowEntry expected)
		{
			var containsExpected = windows.Any(expected.IsSameWindow);
			Assert.IsTrue(containsExpected, $"Expected window {expected}.\r\nWindows List:\r\n{string.Join("\r\n", windows)}");
		}
	}
}

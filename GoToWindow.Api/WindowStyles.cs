using System;
using System.Runtime.InteropServices;

namespace GoToWindow.Api
{
	internal static class WindowStyles
	{
		// ReSharper disable InconsistentNaming
		private const int GWL_EXSTYLE = -20;
		private const long WS_EX_TOPMOST = 0x00000008;
		private const long WS_EX_APPWINDOW = 0x00040000;
		private const long WS_EX_NOACTIVATE = 0x08000000;
		private const uint GA_ROOT = 2;
		// ReSharper restore InconsistentNaming

		[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
		private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);

		[DllImport("user32.dll")]
		private static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);

		/// <summary>
		/// Windows 10 apps are listed using a child window
		/// </summary>
		public static IntPtr GetRootWindow(IntPtr hWnd)
		{
			var root = GetAncestor(hWnd, GA_ROOT);
			return root == IntPtr.Zero ? hWnd : root;
		}

		public static bool IsTopmost(IntPtr hWnd)
		{
			return (GetExtendedStyle(GetRootWindow(hWnd)) & WS_EX_TOPMOST) != 0;
		}

		/// <summary>
		/// Overlays, which are not shown in the task bar either
		/// </summary>
		public static bool IsNeverActivated(IntPtr hWnd)
		{
			return (GetExtendedStyle(hWnd) & (WS_EX_NOACTIVATE | WS_EX_APPWINDOW)) == WS_EX_NOACTIVATE;
		}

		private static long GetExtendedStyle(IntPtr hWnd)
		{
			return GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64();
		}
	}
}

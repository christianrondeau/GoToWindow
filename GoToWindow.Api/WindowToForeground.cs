using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using log4net;

namespace GoToWindow.Api
{
	public static class WindowToForeground
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(WindowToForeground).Assembly, "GoToWindow");

// ReSharper disable InconsistentNaming
		private const int SC_RESTORE = 0xF120;
		private const uint WM_SYSCOMMAND = 0x0112;
		private const int MaxFocusMilliseconds = 800;

		[Serializable]
		[StructLayout(LayoutKind.Sequential)]
		internal struct WINDOWPLACEMENT
		{
			public int Length;
			public int Flags;
			public ShowWindowCommands ShowCmd;
			public POINT MinPosition;
			public POINT MaxPosition;
			public RECT NormalPosition;
		}

		public enum ShowWindowCommands
		{
			Hide = 0,
			Normal = 1,
			ShowMinimized = 2,
			Maximize = 3,
			ShowMaximized = 3,
			ShowNoActivate = 4,
			Show = 5,
			Minimize = 6,
			ShowMinNoActive = 7,
			ShowNA = 8,
			Restore = 9,
			ShowDefault = 10,
			ForceMinimize = 11
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct POINT
		{
			public int X, Y;
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct RECT
		{
			public int Left, Top, Right, Bottom;
		}
		// ReSharper restore InconsistentNaming

		[DllImport("user32.dll")]
		private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out int processId);

		[DllImport("user32.dll")]
		public static extern IntPtr GetForegroundWindow();

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxLength);

		[DllImport("user32.dll")]
		private static extern bool SetForegroundWindow(IntPtr hWnd);

		[DllImport("user32.dll")]
		internal static extern bool GetWindowPlacement(IntPtr hWnd, out WINDOWPLACEMENT lpwndpl);

		[DllImport("user32.dll")]
		private static extern bool PostMessage(IntPtr hWnd, uint msg, int wParam, int lParam);

		/// <summary>
		/// Windows does not let any application take the focus while the Start menu, the Search or the Task View is open.
		/// It gives the focus back to the previous window once closed, so we must wait for it or we would lose the focus.
		/// </summary>
		private static void CloseWindowsMenu()
		{
			if (!IsWindowsMenu(GetForegroundWindow()))
				return;

			KeyboardInput.SendEscape();

			SpinWait.SpinUntil(() =>
			{
				Thread.Sleep(5);
				var foregroundWindow = GetForegroundWindow();
				return foregroundWindow != IntPtr.Zero && !IsWindowsMenu(foregroundWindow);
			}, MaxFocusMilliseconds);
		}

		private static bool IsWindowsMenu(IntPtr hwnd)
		{
			var className = new StringBuilder(64);
			GetClassName(hwnd, className, className.Capacity);

			switch (className.ToString())
			{
				case "Windows.UI.Core.CoreWindow": // Start, Search (Store applications have another class)
				case "XamlExplorerHostIslandWindow": // Task View
				case "MultitaskingViewFrame": // Task View, Windows 10
					return true;
				default:
					return false;
			}
		}

		public static bool ForceWindowToForeground(IntPtr hwnd)
		{
			CloseWindowsMenu();

			GetWindowPlacement(hwnd, out WINDOWPLACEMENT state);
			if (state.ShowCmd == ShowWindowCommands.ShowMinimized)
				PostMessage(hwnd, WM_SYSCOMMAND, SC_RESTORE, 0);

			// Keys are processed asynchronously, so the first attempt can be too early
			var elapsed = Stopwatch.StartNew();
			while (elapsed.ElapsedMilliseconds < MaxFocusMilliseconds)
			{
				SetForegroundWindow(hwnd);

				var foregroundWindow = GetForegroundWindow();
				if (foregroundWindow == hwnd)
					return true;

				// Only the process that has the focus or received the last input is allowed to change the foreground window.
				// This is lost as soon as the user presses or releases a key, so it must be done for each attempt.
				GetWindowThreadProcessId(foregroundWindow, out var foregroundProcessId);
				if (foregroundProcessId != Environment.ProcessId)
					KeyboardInput.SendUnassignedKey();

				Thread.Sleep(5);
			}

			Log.Warn($"Windows refused to bring window {hwnd} to the foreground.");
			return false;
		}
	}
}

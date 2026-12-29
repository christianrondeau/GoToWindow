using System;
using System.Runtime.InteropServices;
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

		[DllImport("user32.dll")]
		private static extern bool SetForegroundWindow(IntPtr hWnd);

		[DllImport("user32.dll")]
		internal static extern bool GetWindowPlacement(IntPtr hWnd, out WINDOWPLACEMENT lpwndpl);

		[DllImport("user32.dll")]
		private static extern bool PostMessage(IntPtr hWnd, uint msg, int wParam, int lParam);

		public static bool ForceWindowToForeground(IntPtr hwnd)
		{
			// Only the process that has the focus or received the last input is allowed to change the foreground window
			GetWindowThreadProcessId(GetForegroundWindow(), out var foregroundProcessId);
			if (foregroundProcessId != Environment.ProcessId)
				KeyboardInput.SendUnassignedKey();

			GetWindowPlacement(hwnd, out WINDOWPLACEMENT state);
			if (state.ShowCmd == ShowWindowCommands.ShowMinimized)
				PostMessage(hwnd, WM_SYSCOMMAND, SC_RESTORE, 0);

			// The key we sent is processed asynchronously, so the first attempt can be too early
			for (var i = 0; i < 20; i++)
			{
				SetForegroundWindow(hwnd);

				if (GetForegroundWindow() == hwnd)
					return true;

				Thread.Sleep(5);
			}

			Log.Warn($"Windows refused to bring window {hwnd} to the foreground.");
			return false;
		}
	}
}

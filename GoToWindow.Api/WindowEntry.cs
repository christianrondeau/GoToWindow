using System;
using System.Runtime.InteropServices;

namespace GoToWindow.Api
{
	public class WindowEntry : IWindowEntry
	{
		private const uint WM_CLOSE = 0x0010;

		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		private static extern bool IsWindowVisible(IntPtr hWnd);

		public IntPtr HWnd { get; set; }
		public uint ProcessId { get; set; }
		public string Title { get; set; }
		public IntPtr IconHandle { get; set; }
		public bool IsVisible { get; set; }
		public bool IsTopmost { get; set; }
		public string ProcessName { get; set; }

		private IntPtr _closingWindow;

		public bool Focus()
		{
			return WindowToForeground.ForceWindowToForeground(HWnd);
		}

		/// <summary>
		/// Same as clicking the close button: the application may ask for a confirmation, or ignore it
		/// </summary>
		/// <returns>False when Windows does not allow it, e.g. because only the other application runs as an administrator</returns>
		public bool Close()
		{
			_closingWindow = WindowStyles.GetRootWindow(HWnd);
			return PostMessage(_closingWindow, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
		}

		public bool IsOpen()
		{
			return IsWindowVisible(HWnd) && !WindowStyles.IsHiddenStoreApp(_closingWindow);
		}

		public bool IsForeground()
		{
			return WindowToForeground.GetForegroundWindow() == HWnd;
		}

		public bool IsSameWindow(IWindowEntry other)
		{
			if (other == null)
				return false;

			return ProcessId == other.ProcessId && HWnd == other.HWnd;
		}

		public override string ToString()
		{
			return $"{ProcessName} ({ProcessId}): \"{Title}\"";
		}
	}
}

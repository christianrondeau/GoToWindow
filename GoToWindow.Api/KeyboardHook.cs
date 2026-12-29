using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using log4net;

namespace GoToWindow.Api
{
	/// <summary>
	/// Every key typed in Windows waits for this hook, so it runs on its own thread instead of waiting for the user interface.
	/// </summary>
	public class KeyboardHook : IDisposable
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(KeyboardHook).Assembly, "GoToWindow");

		[StructLayout(LayoutKind.Sequential)]
		private struct Kbdllhookstruct
		{
			public int VkCode;
			public int ScanCode;
			public int Flags;
			public int Time;
			public IntPtr Extra;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct MSG
		{
			public IntPtr HWnd;
			public uint Message;
			public IntPtr WParam;
			public IntPtr LParam;
			public uint Time;
			public int X, Y;
		}

		private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

		[DllImport("user32.dll")]
		private static extern bool UnhookWindowsHookEx(IntPtr hhk);

		[DllImport("user32.dll")]
		private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
		private static extern IntPtr GetModuleHandle(string lpModuleName);

		[DllImport("kernel32.dll")]
		private static extern uint GetCurrentThreadId();

		[DllImport("user32.dll")]
		private static extern short GetAsyncKeyState(int vKey);

		[DllImport("user32.dll")]
		private static extern uint GetDoubleClickTime();

		[DllImport("user32.dll")]
		private static extern uint MapVirtualKey(uint code, uint mapType);

		[DllImport("user32.dll")]
		private static extern UIntPtr SetTimer(IntPtr hWnd, UIntPtr id, uint elapse, IntPtr callback);

		[DllImport("user32.dll")]
		private static extern bool KillTimer(IntPtr hWnd, UIntPtr id);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetMessage(out MSG message, IntPtr hWnd, uint min, uint max);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern bool PeekMessage(out MSG message, IntPtr hWnd, uint min, uint max, uint remove);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern bool PostThreadMessage(uint threadId, uint message, IntPtr wParam, IntPtr lParam);

		// ReSharper disable InconsistentNaming
		private const int HC_ACTION = 0;
		private const int WH_KEYBOARD_LL = 13;
		private const int WM_QUIT = 0x0012;
		private const int WM_KEYDOWN = 0x0100;
		private const int WM_SYSKEYDOWN = 0x0104;
		private const int WM_TIMER = 0x0113;
		private const int LLKHF_EXTENDED = 0x01;
		private const int LLKHF_UP = 0x80;
		// ReSharper restore InconsistentNaming

		private readonly KeyboardShortcut _shortcut;
		private readonly Action _callback;
		private readonly ShortcutDetector _detector;
		private readonly LowLevelKeyboardProc _proc;
		private readonly Thread _thread;
		private readonly ManualResetEventSlim _ready = new ManualResetEventSlim();

		private uint _threadId;
		private UIntPtr _timer;

		/// <param name="shortcut">The shortcut to look for</param>
		/// <param name="callback">Called from the hook's thread. Must return quickly.</param>
		public static KeyboardHook Hook(KeyboardShortcut shortcut, Action callback)
		{
			return new KeyboardHook(shortcut, callback);
		}

		private KeyboardHook(KeyboardShortcut shortcut, Action callback)
		{
			_shortcut = shortcut;
			_callback = callback;
			_detector = new ShortcutDetector(shortcut);
			_proc = HookCallback; // Keeps the delegate alive as long as the hook

			_thread = new Thread(Run) { IsBackground = true, Name = "Keyboard hook", Priority = ThreadPriority.AboveNormal };
			_thread.Start();
			_ready.Wait();
		}

		public void Dispose()
		{
			PostThreadMessage(_threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
			_thread.Join();
			_ready.Dispose();
		}

		private void Run()
		{
			_threadId = GetCurrentThreadId();
			PeekMessage(out _, IntPtr.Zero, 0, 0, 0); // Creates the message queue, required by Dispose

			var hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
			if (hook == IntPtr.Zero)
				Log.Error("Could not listen to the keyboard. The shortcut will not work.", new Win32Exception());

			_ready.Set();

			while (GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
			{
				if (message.Message == WM_TIMER)
					OnTimer();
			}

			OnTimer();
			UnhookWindowsHookEx(hook);
		}

		private void OnTimer()
		{
			StopTimer();

			if (_detector.Expire())
				KeyboardInput.Send(ShortcutKey(false), ShortcutKey(true));
		}

		private void StopTimer()
		{
			if (_timer == UIntPtr.Zero)
				return;

			KillTimer(IntPtr.Zero, _timer);
			_timer = UIntPtr.Zero;
		}

		private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
		{
			if (nCode != HC_ACTION || !_shortcut.IsValid)
				return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);

			var key = Marshal.PtrToStructure<Kbdllhookstruct>(lParam);

			if (key.Extra == KeyboardInput.Marker)
				return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);

			var expectedKeyDown = _shortcut.ControlVirtualKeyCode == (int)ModifierVirtualKeys.LAlt ? WM_SYSKEYDOWN : WM_KEYDOWN;
			var isShortcutKeyDown = (int)wParam == expectedKeyDown
				&& key.VkCode == _shortcut.VirtualKeyCode
				&& GetAsyncKeyState(_shortcut.ControlVirtualKeyCode) < 0;
			var isUp = (key.Flags & LLKHF_UP) != 0;

			var action = _detector.Process(key.VkCode, !isUp, isShortcutKeyDown);

			if (!_detector.IsExpirable)
				StopTimer();
			else if (_timer == UIntPtr.Zero)
				_timer = SetTimer(IntPtr.Zero, UIntPtr.Zero, GetDoubleClickTime(), IntPtr.Zero);

			switch (action)
			{
				case ShortcutAction.Pass:
					return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);

				case ShortcutAction.Trigger:
					KeyboardInput.SendUnassignedKey();
					_callback();
					break;

				case ShortcutAction.Replay:
					KeyboardInput.Send(
						ShortcutKey(false),
						ShortcutKey(true),
						KeyboardInput.INPUT.Key(key.VkCode, key.ScanCode, (key.Flags & LLKHF_EXTENDED) != 0, isUp));
					break;
			}

			return (IntPtr)1;
		}

		private KeyboardInput.INPUT ShortcutKey(bool isUp)
		{
			return KeyboardInput.INPUT.Key(_shortcut.VirtualKeyCode, (int)MapVirtualKey((uint)_shortcut.VirtualKeyCode, 0), false, isUp);
		}
	}
}

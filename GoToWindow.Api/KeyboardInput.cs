using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using log4net;

namespace GoToWindow.Api
{
	/// <summary>
	/// Sends keys that our own <see cref="KeyboardHook"/> ignores. Keys sent together cannot be interleaved with what the user types.
	/// </summary>
	internal static class KeyboardInput
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(KeyboardInput).Assembly, "GoToWindow");

		public static readonly IntPtr Marker = new IntPtr(0x47545721); // "GTW!"

		// Not assigned to any key, so applications ignore it
		private const ushort VK_UNASSIGNED = 0xFF;

		private const int VK_ESCAPE = 0x1B;

		// Left and right Win, Shift, Ctrl and Alt
		private static readonly int[] Modifiers = { 0x5B, 0x5C, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5 };

		private const uint INPUT_KEYBOARD = 1;
		private const uint KEYEVENTF_EXTENDEDKEY = 1;
		private const uint KEYEVENTF_KEYUP = 2;

		[StructLayout(LayoutKind.Sequential)]
		private struct KEYBDINPUT
		{
			public ushort VirtualKey;
			public ushort ScanCode;
			public uint Flags;
			public uint Time;
			public IntPtr ExtraInfo;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct MOUSEINPUT
		{
			public int X, Y;
			public uint MouseData, Flags, Time;
			public IntPtr ExtraInfo;
		}

		// MOUSEINPUT is the largest member, and gives the structure the size Windows expects
		[StructLayout(LayoutKind.Explicit)]
		private struct INPUTUNION
		{
			[FieldOffset(0)] public KEYBDINPUT Keyboard;
			[FieldOffset(0)] public MOUSEINPUT Mouse;
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct INPUT
		{
			private uint _type;
			private INPUTUNION _data;

			public static INPUT Key(int virtualKeyCode, int scanCode, bool isExtended, bool isUp)
			{
				return new INPUT
				{
					_type = INPUT_KEYBOARD,
					_data = new INPUTUNION
					{
						Keyboard = new KEYBDINPUT
						{
							VirtualKey = (ushort)virtualKeyCode,
							ScanCode = (ushort)scanCode,
							Flags = (isExtended ? KEYEVENTF_EXTENDEDKEY : 0) | (isUp ? KEYEVENTF_KEYUP : 0),
							ExtraInfo = Marker
						}
					}
				};
			}
		}

		[DllImport("user32.dll", SetLastError = true)]
		private static extern uint SendInput(uint count, INPUT[] inputs, int size);

		[DllImport("user32.dll")]
		private static extern short GetAsyncKeyState(int vKey);

		public static void Send(params INPUT[] inputs)
		{
			if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>()) != inputs.Length)
				Log.Warn("Could not send keys.", new Win32Exception());
		}

		/// <summary>
		/// Windows only lets the process that received the last input change the foreground window.
		/// This also prevents the Start menu (Win) or the window menu (Alt) from opening when the modifier is released.
		/// </summary>
		public static void SendUnassignedKey()
		{
			Send(INPUT.Key(VK_UNASSIGNED, 0, false, false), INPUT.Key(VK_UNASSIGNED, 0, false, true));
		}

		/// <summary>
		/// The modifiers are released first, because Win + Escape closes the Magnifier, Ctrl + Escape opens the Start menu, and
		/// Alt + Escape switches to another window. They are not pressed again, since the user may have released them already.
		/// </summary>
		public static void SendEscape()
		{
			SendUnassignedKey();

			foreach (var modifier in Modifiers)
			{
				if (GetAsyncKeyState(modifier) < 0)
					Send(INPUT.Key(modifier, 0, modifier is 0x5B or 0x5C or 0xA3 or 0xA5, true));
			}

			Send(INPUT.Key(VK_ESCAPE, 0, false, false), INPUT.Key(VK_ESCAPE, 0, false, true));
		}
	}
}

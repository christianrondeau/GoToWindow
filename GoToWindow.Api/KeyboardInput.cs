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
	}
}

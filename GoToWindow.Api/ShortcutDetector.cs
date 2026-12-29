namespace GoToWindow.Api
{
	public enum ShortcutAction
	{
		/// <summary>Let the key reach Windows and the other applications.</summary>
		Pass,
		/// <summary>Hide the key from Windows and the other applications.</summary>
		Swallow,
		/// <summary>Hide the key, and open Go To Window.</summary>
		Trigger,
		/// <summary>Hide the key, then send the shortcut key that was held back, followed by this key.</summary>
		Replay
	}

	/// <summary>
	/// Decides what to do with each key. When the shortcut requires two presses, the first one is held back until we know whether
	/// a second one follows. Otherwise Win + Tab + Tab would also open the Windows Task View, which takes the focus back when it closes.
	/// </summary>
	public class ShortcutDetector
	{
		private const int VK_SHIFT = 0x10;
		private const int VK_LSHIFT = 0xA0;
		private const int VK_RSHIFT = 0xA1;

		private readonly KeyboardShortcut _shortcut;
		private readonly bool _holdBack;

		private int _presses;
		private bool _isKeyDown;
		private bool _swallowKeyUp;
		private bool _leaveToWindows;

		/// <summary>A key press is being held back.</summary>
		public bool IsPending { get; private set; }

		/// <summary>
		/// <see cref="Expire"/> must be called if nothing else happens: holding Alt after Alt + Tab shows the Windows switcher.
		/// There is no such need with Win, for which the key is only sent when Win is released.
		/// </summary>
		public bool IsExpirable => IsPending && _shortcut.ControlVirtualKeyCode == (int)ModifierVirtualKeys.LAlt;

		public ShortcutDetector(KeyboardShortcut shortcut)
		{
			_shortcut = shortcut;

			// Windows itself reacts to Win and Alt shortcuts. Others (e.g. Ctrl + C + C) belong to applications, and must not be delayed.
			_holdBack = shortcut.ControlVirtualKeyCode == (int)ModifierVirtualKeys.LWin
				|| shortcut.ControlVirtualKeyCode == (int)ModifierVirtualKeys.LAlt;
		}

		/// <param name="virtualKeyCode">The key that was pressed or released</param>
		/// <param name="isShortcutKeyDown">The shortcut key was pressed while its modifier was down</param>
		/// <param name="isDown">Whether the key was pressed or released</param>
		public ShortcutAction Process(int virtualKeyCode, bool isDown, bool isShortcutKeyDown)
		{
			if (isShortcutKeyDown)
				return ProcessShortcutKeyDown();

			if (!isDown)
				return ProcessKeyUp(virtualKeyCode);

			// Shift is used to go backwards
			if (IsShift(virtualKeyCode) && !IsModifier(virtualKeyCode))
				return ShortcutAction.Pass;

			if (IsModifier(virtualKeyCode))
				_leaveToWindows = false;

			// Alt + Tab + Right must stay in order. With Win, the other shortcut wins (and Win + L cannot be replayed).
			var replay = IsExpirable;
			_leaveToWindows |= replay;
			Reset();
			return replay ? ShortcutAction.Replay : ShortcutAction.Pass;
		}

		/// <summary>No second press came in time.</summary>
		/// <returns>Whether the key that was held back must be sent</returns>
		public bool Expire()
		{
			if (!IsPending)
				return false;

			_leaveToWindows = true;
			_swallowKeyUp = false;
			Reset();
			return true;
		}

		private ShortcutAction ProcessShortcutKeyDown()
		{
			var isRepeat = _isKeyDown;
			_isKeyDown = true;

			// The Windows switcher is open, let the user navigate in it
			if (_leaveToWindows)
				return ShortcutAction.Pass;

			// Holding the key is not pressing it twice
			if (isRepeat && _presses < _shortcut.ShortcutPressesBeforeOpen)
				return _holdBack ? ShortcutAction.Swallow : ShortcutAction.Pass;

			_presses++;

			if (_presses < _shortcut.ShortcutPressesBeforeOpen)
			{
				IsPending = _holdBack;
				_swallowKeyUp = _holdBack;
				return _holdBack ? ShortcutAction.Swallow : ShortcutAction.Pass;
			}

			IsPending = false;
			_swallowKeyUp = true;
			return ShortcutAction.Trigger;
		}

		private ShortcutAction ProcessKeyUp(int virtualKeyCode)
		{
			if (virtualKeyCode == _shortcut.VirtualKeyCode)
			{
				var swallow = _swallowKeyUp;
				_isKeyDown = false;
				_swallowKeyUp = false;
				return swallow ? ShortcutAction.Swallow : ShortcutAction.Pass;
			}

			if (!IsModifier(virtualKeyCode))
				return ShortcutAction.Pass;

			var wasPending = IsPending;
			_leaveToWindows = false;
			Reset();
			return wasPending ? ShortcutAction.Replay : ShortcutAction.Pass;
		}

		private void Reset()
		{
			_presses = 0;
			IsPending = false;
		}

		private bool IsModifier(int virtualKeyCode)
		{
			return virtualKeyCode == _shortcut.ControlVirtualKeyCode
				|| _shortcut.ControlVirtualKeyCode == VK_SHIFT && IsShift(virtualKeyCode);
		}

		private static bool IsShift(int virtualKeyCode)
		{
			return virtualKeyCode == VK_LSHIFT || virtualKeyCode == VK_RSHIFT;
		}
	}
}

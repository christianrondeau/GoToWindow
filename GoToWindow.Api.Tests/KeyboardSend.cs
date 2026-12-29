using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GoToWindow.Api.Tests
{
	[TestClass]
	public class KeyboardSendTests
	{
		[TestMethod]
		public void CanConvertNumberKeysToKeyCode()
		{
			Assert.AreEqual(0x30, KeyboardSend.GetNumber(0));
			Assert.AreEqual(0x39, KeyboardSend.GetNumber(9));
		}
	}
}

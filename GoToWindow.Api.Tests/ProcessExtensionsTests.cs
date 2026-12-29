using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GoToWindow.Api.Tests
{
	[TestClass]
	[TestCategory("Desktop")]
	public class ProcessExtensionsTests
	{
		[TestMethod]
		public void CanFindOutTheExecutableNameOfAProcess()
		{
			using (var app = new GivenAnApp("GoToWindow.CanFindOutTheExecutableNameOfAProcess"))
			{
				Assert.AreEqual(app.Process.GetExecutablePath(), app.Executable);
			}
		}
	}
}

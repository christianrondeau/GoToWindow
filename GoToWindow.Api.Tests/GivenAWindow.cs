using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace GoToWindow.Api.Tests
{
	public class GivenAnApp : IDisposable
	{
		public static string GetResourcePath(string filename)
		{
			var executablePath = Path.GetDirectoryName(typeof(WindowListFactoryTests).Assembly.Location);
			return executablePath != null ? Path.Combine(executablePath, filename) : null;
		}

		public IWindowEntry ExpectedWindow { get; }
		public Process Process { get; }
		public string Executable { get; }

		private readonly string _title;

		public GivenAnApp(string title)
		{
			_title = title;
			Executable = GetResourcePath("GoToWindow.FakeApp.exe");
			const string processName = "GoToWindow.FakeApp";

			Process = new Process
			{
				StartInfo = new ProcessStartInfo
				{
					FileName = Executable,
					Arguments = "\"" + title + "\""
				}
			};

			if (!Process.Start())
				throw new Exception("Could not start fake app");

			if (!SpinWait.SpinUntil(IsWindowReady, TimeSpan.FromSeconds(10)))
				throw new Exception("The fake app window did not show up");

			ExpectedWindow = new WindowEntry
			{
				Title = title,
				ProcessId = (uint)Process.Id,
				ProcessName = processName,
				HWnd = Process.MainWindowHandle
			};
		}

		private bool IsWindowReady()
		{
			Thread.Sleep(20);
			Process.Refresh();
			return Process.MainWindowHandle != IntPtr.Zero && Process.MainWindowTitle == _title;
		}

		public void Dispose()
		{
			if (!Process.HasExited)
				Process.Kill();

			Process.Dispose();
		}
	}
}

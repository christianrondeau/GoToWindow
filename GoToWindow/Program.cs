using System;
using System.Windows.Interop;
using System.Windows.Media;
using Velopack;

namespace GoToWindow
{
	public static class Program
	{
		/// <summary>
		/// True when launched for the first time after being installed or updated
		/// </summary>
		public static bool IsFirstRun { get; private set; }

		[STAThread]
		public static void Main(string[] args)
		{
			// Handles the install/update/uninstall hooks, in which case the process exits here
			VelopackApp.Build()
				.OnFirstRun(_ => IsFirstRun = true)
				.OnRestarted(_ => IsFirstRun = true)
				.Run();

			if (args.Length > 0 && args[0].StartsWith("--squirrel", StringComparison.Ordinal))
			{
				// Versions up to 0.7.4 used Squirrel, and will call its hooks when updating to a Velopack release
				if (!args[0].StartsWith("--squirrel-firstrun", StringComparison.Ordinal))
					return;

				IsFirstRun = true;
			}

			// Only a small window is drawn, which does not justify loading the graphics driver in memory
			RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

			var app = new App();
			app.InitializeComponent();
			app.Run();
		}
	}
}

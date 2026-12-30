using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace GoToWindow.Plugins.InstalledApps
{
	public class InstalledApp
	{
		private static readonly string[] DocumentExtensions = { ".chm", ".htm", ".html", ".ini", ".msi", ".pdf", ".rtf", ".txt", ".url" };

		private static readonly Regex Uninstaller = new Regex(@"^(uninstall|désinstaller)\b|\\unins[^\\]*\.exe$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

		public string Name { get; }

		/// <summary>
		/// Either an application id, a path or a url
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// The Start menu also contains uninstallers, documents and links to web sites
		/// </summary>
		public bool IsApplication =>
			!Uninstaller.IsMatch(Name)
			&& !Uninstaller.IsMatch(Id)
			&& !Id.StartsWith("http:", StringComparison.OrdinalIgnoreCase)
			&& !Id.StartsWith("https:", StringComparison.OrdinalIgnoreCase)
			&& !DocumentExtensions.Contains(Path.GetExtension(Id), StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// Kept once loaded, null until then
		/// </summary>
		public BitmapFrame Icon { get; set; }

		public InstalledApp(string name, string id)
		{
			Name = name;
			Id = id;
		}
	}
}

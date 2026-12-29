using System;
using System.Windows;
using Microsoft.Win32;

namespace GoToWindow.Themes
{
	/// <summary>
	/// Follows the Windows light or dark mode. Applied when opening a window, so nothing has to run in the background.
	/// </summary>
	public static class Theme
	{
		private const string PersonalizeKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

		// Light.xaml is loaded by App.xaml
		public static bool IsDark { get; private set; }

		public static void Apply()
		{
			var isDark = Registry.GetValue(PersonalizeKey, "AppsUseLightTheme", 1) is 0;
			if (isDark == IsDark)
				return;

			IsDark = isDark;
			Application.Current.Resources.MergedDictionaries[0] = Load($"/GoToWindow;component/Themes/{(isDark ? "Dark" : "Light")}.xaml");
		}

		/// <summary>
		/// Windows use <c>ThemeMode</c> instead, which is not available on menus
		/// </summary>
		public static void ApplyFluent(FrameworkElement element)
		{
			Apply();
			element.Resources.MergedDictionaries.Clear();
			element.Resources.MergedDictionaries.Add(Load($"/PresentationFramework.Fluent;component/Themes/Fluent.{(IsDark ? "Dark" : "Light")}.xaml"));
		}

		private static ResourceDictionary Load(string path)
		{
			return new ResourceDictionary { Source = new Uri(path, UriKind.Relative) };
		}
	}
}

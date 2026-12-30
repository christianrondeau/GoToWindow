using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using log4net;

namespace GoToWindow.Plugins.InstalledApps
{
	/// <summary>
	/// The Windows folder listing all applications of the Start menu, including the ones from the Microsoft Store
	/// </summary>
	public static class AppsFolder
	{
		private static readonly ILog Log = LogManager.GetLogger(typeof(AppsFolder).Assembly, "GoToWindow");

		public const int IconSize = 32;

		private const string Path = @"shell:AppsFolder";

		private static readonly Guid EnumItemsHandler = new Guid("94f60519-2850-4924-aa5a-d15e84868039");

		public static List<InstalledApp> Load()
		{
			var apps = new List<InstalledApp>();
			var folder = (IShellItem)CreateItem(Path, typeof(IShellItem).GUID);
			var items = (IEnumShellItems)folder.BindToHandler(IntPtr.Zero, EnumItemsHandler, typeof(IEnumShellItems).GUID);

			while (items.Next(1, out var item, out _) == 0)
			{
				try
				{
					apps.Add(new InstalledApp(
						GetDisplayName(item, DisplayName.Normal),
						GetDisplayName(item, DisplayName.ParentRelativeParsing)));
				}
				catch (Exception exc)
				{
					// It may have been uninstalled just now, this should not affect the others
					Log.Warn("Could not read an installed application", exc);
				}
				finally
				{
					Marshal.ReleaseComObject(item);
				}
			}

			return apps;
		}

		public static BitmapFrame LoadIcon(string id, int size)
		{
			var factory = (IShellItemImageFactory)CreateItem($@"{Path}\{id}", typeof(IShellItemImageFactory).GUID);

			var bitmap = factory.GetImage(new ImageSize { Width = size, Height = size }, ImageFlags.IconOnly);

			try
			{
				var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
				var frame = BitmapFrame.Create(source);
				frame.Freeze();
				return frame;
			}
			finally
			{
				DeleteObject(bitmap);
			}
		}

		public static void Launch(string id)
		{
			// Otherwise the application would also run as an administrator
			if (Environment.IsPrivilegedProcess)
				LaunchWithExplorer(id);
			else
				LaunchDirectly(id);
		}

		public static void LaunchWithExplorer(string id)
		{
			var explorer = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
			Process.Start(new ProcessStartInfo(explorer, $"\"{Path}\\{id}\""))?.Dispose();
		}

		private static void LaunchDirectly(string id)
		{
			SHParseDisplayName($@"{Path}\{id}", IntPtr.Zero, out var idList, 0, out _);

			try
			{
				var info = new ShellExecuteInfo
				{
					Size = Marshal.SizeOf<ShellExecuteInfo>(),
					Mask = ExecuteWithIdList,
					IdList = idList,
					Show = ShowNormal
				};

				if (!ShellExecuteEx(ref info))
					throw new System.ComponentModel.Win32Exception();
			}
			finally
			{
				Marshal.FreeCoTaskMem(idList);
			}
		}

		private static object CreateItem(string path, Guid type)
		{
			SHCreateItemFromParsingName(path, IntPtr.Zero, type, out var item);
			return item;
		}

		private static string GetDisplayName(IShellItem item, DisplayName type)
		{
			var name = item.GetDisplayName(type);

			try
			{
				return Marshal.PtrToStringUni(name);
			}
			finally
			{
				Marshal.FreeCoTaskMem(name);
			}
		}

		private const uint ExecuteWithIdList = 0x4;
		private const int ShowNormal = 1;

		private enum DisplayName : uint
		{
			Normal = 0,
			ParentRelativeParsing = 0x80018001
		}

		[Flags]
		private enum ImageFlags
		{
			IconOnly = 0x4
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct ImageSize
		{
			public int Width;
			public int Height;
		}

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct ShellExecuteInfo
		{
			public int Size;
			public uint Mask;
			public IntPtr HWnd;
			public string Verb;
			public string File;
			public string Parameters;
			public string Directory;
			public int Show;
			public IntPtr Instance;
			public IntPtr IdList;
			public string Class;
			public IntPtr ClassKey;
			public uint HotKey;
			public IntPtr Icon;
			public IntPtr Process;
		}

		[ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IShellItem
		{
			[return: MarshalAs(UnmanagedType.IUnknown)]
			object BindToHandler(IntPtr context, in Guid handler, in Guid type);
			IShellItem GetParent();
			IntPtr GetDisplayName(DisplayName type);
		}

		[ComImport, Guid("70629033-e363-4a28-a567-0db78006e6d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IEnumShellItems
		{
			[PreserveSig]
			int Next(uint count, out IShellItem item, out uint fetched);
		}

		[ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IShellItemImageFactory
		{
			IntPtr GetImage(ImageSize size, ImageFlags flags);
		}

		[DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
		private static extern void SHCreateItemFromParsingName(string path, IntPtr context, in Guid type, [MarshalAs(UnmanagedType.IUnknown)] out object item);

		[DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
		private static extern void SHParseDisplayName(string name, IntPtr context, out IntPtr idList, uint attributes, out uint attributesResult);

		[DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool ShellExecuteEx(ref ShellExecuteInfo info);

		[DllImport("gdi32.dll")]
		private static extern bool DeleteObject(IntPtr handle);
	}
}

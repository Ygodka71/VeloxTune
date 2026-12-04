using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace ModernPlayer.Services
{
    public static class FileAssociationService
    {
        [DllImport("shell32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private const uint SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNF_IDLIST = 0x0000;

        private static string? EnsureFileIconExtracted()
        {
            try
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VeloxTune");
                Directory.CreateDirectory(folder);
                string iconPath = Path.Combine(folder, "file_icon.ico");

                var resourceInfo = Application.GetResourceStream(new Uri("pack://application:,,,/file_icon.ico", UriKind.RelativeOrAbsolute));
                if (resourceInfo?.Stream == null)
                {
                    return File.Exists(iconPath) ? iconPath : null;
                }

                using var ms = new MemoryStream();
                resourceInfo.Stream.CopyTo(ms);
                byte[] bytes = ms.ToArray();

                if (!File.Exists(iconPath) || new FileInfo(iconPath).Length != bytes.Length)
                {
                    File.WriteAllBytes(iconPath, bytes);
                }

                return iconPath;
            }
            catch
            {
                return null;
            }
        }

        public static bool RegisterOpenWith()
        {
            try
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                {
                    return false;
                }

                string exeName = Path.GetFileName(exePath);
                string? fileIconPath = EnsureFileIconExtracted();
                bool iconUpdated = false;

                // Register under HKCU\Software\Classes\Applications\VeloxTune.exe
                using (var appKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\Applications\{exeName}"))
                {
                    if (appKey != null)
                    {
                        appKey.SetValue("FriendlyAppName", "VeloxTune");

                        if (!string.IsNullOrEmpty(fileIconPath))
                        {
                            using var defaultIconKey = appKey.CreateSubKey("DefaultIcon");
                            if (defaultIconKey != null)
                            {
                                string? existing = defaultIconKey.GetValue("") as string;
                                if (!string.Equals(existing, fileIconPath, StringComparison.OrdinalIgnoreCase))
                                {
                                    defaultIconKey.SetValue("", fileIconPath);
                                    iconUpdated = true;
                                }
                            }
                        }

                        using (var shellKey = appKey.CreateSubKey(@"shell\open\command"))
                        {
                            shellKey?.SetValue("", $"\"{exePath}\" \"%1\"");
                        }

                        using (var supportedTypesKey = appKey.CreateSubKey("SupportedTypes"))
                        {
                            if (supportedTypesKey != null)
                            {
                                foreach (var ext in PlaylistService.SupportedExtensions)
                                {
                                    supportedTypesKey.SetValue(ext, string.Empty);
                                }
                            }
                        }
                    }
                }

                if (iconUpdated)
                {
                    SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}

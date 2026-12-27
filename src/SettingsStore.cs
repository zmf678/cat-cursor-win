using System;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace CatCursorWin
{
    internal static class SettingsStore
    {
        private const string RunRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegName = "CatCursorWin";

        private static string GetSettingsPath()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CatCursorWin");
            return Path.Combine(dir, "settings.ini");
        }

        public static void Load(CatState state)
        {
            try
            {
                LoadProfile(state, GetSettingsPath());
            }
            catch { }
        }

        // Upgrade from either build. The main profile wins when both exist.
        // Never write back into the standalone Songbao preview's file.
        internal static void LoadProfile(CatState state, string path)
        {
            if (!File.Exists(path))
                path = Path.Combine(Path.GetDirectoryName(path), "settings-songbao.ini");
            if (File.Exists(path)) Parse(state, File.ReadAllLines(path));
            else state.Coat = CatCoat.Songbao3D;
        }

        internal static void Parse(CatState state, string[] lines)
        {
            foreach (string raw in lines)
            {
                int idx = raw.IndexOf('=');
                if (idx <= 0) continue;
                string key = raw.Substring(0, idx).Trim();
                string val = raw.Substring(idx + 1).Trim();
                if (key == "Coat")
                {
                    CatCoat coat;
                    state.Coat = Enum.TryParse(val, true, out coat) && Enum.IsDefined(typeof(CatCoat), coat)
                        ? coat : CatCoat.Black;
                }
                else if (key == "Mode")
                {
                    state.Mode = string.Equals(val, "Sticky", StringComparison.OrdinalIgnoreCase) ? FollowMode.Sticky : FollowMode.Companion;
                }
                else if (key == "Scale")
                {
                    float sc;
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out sc) && sc >= 0.5f && sc <= 2.0f)
                    {
                        state.Scale = sc;
                    }
                }
                else if (key == "Sound")
                {
                    state.SoundEnabled = !string.Equals(val, "0", StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        internal static string Serialize(CatState state)
        {
            return
                "Coat=" + state.Coat.ToString() + Environment.NewLine +
                "Mode=" + (state.Mode == FollowMode.Sticky ? "Sticky" : "Companion") + Environment.NewLine +
                "Scale=" + state.Scale.ToString("0.00", CultureInfo.InvariantCulture) + Environment.NewLine +
                "Sound=" + (state.SoundEnabled ? "1" : "0") + Environment.NewLine;
        }

        public static void Save(CatState state)
        {
            try
            {
                string path = GetSettingsPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, Serialize(state));
            }
            catch
            {
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppRegName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetAutoStart(bool enable, string exePath)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(AppRegName, "\"" + exePath + "\"");
                    }
                    else
                    {
                        if (key.GetValue(AppRegName) != null)
                        {
                            key.DeleteValue(AppRegName);
                        }
                    }
                }
            }
            catch
            {
            }
        }
    }
}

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
                string path = GetSettingsPath();
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path);
                foreach (string raw in lines)
                {
                    int idx = raw.IndexOf('=');
                    if (idx <= 0) continue;
                    string key = raw.Substring(0, idx).Trim();
                    string val = raw.Substring(idx + 1).Trim();
                    if (key == "Coat")
                    {
                        state.Coat = string.Equals(val, "Frog", StringComparison.OrdinalIgnoreCase) ? CatCoat.Frog :
                            string.Equals(val, "Doro", StringComparison.OrdinalIgnoreCase) ? CatCoat.Doro :
                            string.Equals(val, "Orange", StringComparison.OrdinalIgnoreCase) ? CatCoat.Orange : CatCoat.Black;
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
            catch
            {
            }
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
                string content =
                    "Coat=" + state.Coat.ToString() + Environment.NewLine +
                    "Mode=" + (state.Mode == FollowMode.Sticky ? "Sticky" : "Companion") + Environment.NewLine +
                    "Scale=" + state.Scale.ToString("0.00", CultureInfo.InvariantCulture) + Environment.NewLine +
                    "Sound=" + (state.SoundEnabled ? "1" : "0") + Environment.NewLine;
                File.WriteAllText(path, content);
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

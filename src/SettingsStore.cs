using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Naladchik
{
    public class AppSettings
    {
        public bool BoostPowerPlan = true;
        public bool BoostTrim = false;
        public bool Hotkey = true;
    }

    public static class SettingsStore
    {
        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string ExclusionsPath
        {
            get { return Path.Combine(BaseDir, "exclusions.txt"); }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(BaseDir, "settings.ini"); }
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (File.Exists(SettingsPath))
                {
                    foreach (string line in File.ReadAllLines(SettingsPath, Encoding.UTF8))
                    {
                        string l = line.Trim();
                        if (l.Length == 0 || l.StartsWith("#")) continue;
                        int eq = l.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = l.Substring(0, eq).Trim();
                        string val = l.Substring(eq + 1).Trim();
                        bool b = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase);
                        if (key.Equals("BoostPowerPlan", StringComparison.OrdinalIgnoreCase)) s.BoostPowerPlan = b;
                        else if (key.Equals("BoostTrim", StringComparison.OrdinalIgnoreCase)) s.BoostTrim = b;
                        else if (key.Equals("Hotkey", StringComparison.OrdinalIgnoreCase)) s.Hotkey = b;
                    }
                }
            }
            catch { }
            return s;
        }

        public static void Save(AppSettings s)
        {
            try
            {
                List<string> lines = new List<string>();
                lines.Add("# Naladchik settings");
                lines.Add("BoostPowerPlan=" + (s.BoostPowerPlan ? "1" : "0"));
                lines.Add("BoostTrim=" + (s.BoostTrim ? "1" : "0"));
                lines.Add("Hotkey=" + (s.Hotkey ? "1" : "0"));
                File.WriteAllLines(SettingsPath, lines.ToArray(), Encoding.UTF8);
            }
            catch { }
        }

        public static List<string> LoadExclusions()
        {
            List<string> list = new List<string>();
            try
            {
                if (File.Exists(ExclusionsPath))
                {
                    foreach (string line in File.ReadAllLines(ExclusionsPath, Encoding.UTF8))
                    {
                        string l = line.Trim();
                        if (l.Length == 0 || l.StartsWith("#")) continue;
                        list.Add(l);
                    }
                }
            }
            catch { }
            return list;
        }

        public static void SaveExclusions(IEnumerable<string> names)
        {
            try
            {
                List<string> lines = new List<string>();
                lines.Add("# Naladchik: процессы, которые НИКОГДА не приостанавливаются (по одному имени на строку)");
                foreach (string n in names)
                {
                    if (!string.IsNullOrWhiteSpace(n)) lines.Add(n.Trim());
                }
                File.WriteAllLines(ExclusionsPath, lines.ToArray(), Encoding.UTF8);
            }
            catch { }
        }
    }
}

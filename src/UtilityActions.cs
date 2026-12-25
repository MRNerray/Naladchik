using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace Naladchik
{
    public class TempCleanResult
    {
        public long FreedBytes;
        public int DeletedFiles;
        public int DeletedDirs;
    }

    public class BinInfo
    {
        public bool Ok;
        public long SizeBytes;
        public long Items;
    }

    public static class UtilityActions
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct SHQUERYRBINFO
        {
            public uint cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        private static void Collect(string dir, List<string> files, List<string> dirs)
        {
            try { files.AddRange(Directory.GetFiles(dir)); } catch { }
            try
            {
                foreach (string d in Directory.GetDirectories(dir))
                {
                    FileAttributes attr;
                    try { attr = File.GetAttributes(d); } catch { continue; }
                    if ((attr & FileAttributes.ReparsePoint) != 0) continue;
                    dirs.Add(d);
                    Collect(d, files, dirs);
                }
            }
            catch { }
        }

        public static long GetTempSize(out int files)
        {
            files = 0;
            long total = 0;
            try
            {
                string temp = Path.GetTempPath();
                if (!Directory.Exists(temp)) return 0;
                List<string> list = new List<string>();
                List<string> dirs = new List<string>();
                Collect(temp, list, dirs);
                foreach (string f in list)
                {
                    try { total += new FileInfo(f).Length; files++; } catch { }
                }
            }
            catch { }
            return total;
        }

        public static TempCleanResult CleanTemp()
        {
            TempCleanResult res = new TempCleanResult();
            string temp = Path.GetTempPath();
            if (!Directory.Exists(temp)) return res;
            List<string> files = new List<string>();
            List<string> dirs = new List<string>();
            Collect(temp, files, dirs);
            foreach (string f in files)
            {
                try
                {
                    long len = 0;
                    try { len = new FileInfo(f).Length; } catch { }
                    File.Delete(f);
                    res.FreedBytes += len;
                    res.DeletedFiles++;
                }
                catch { }
            }
            dirs.Sort(delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
            foreach (string d in dirs)
            {
                try
                {
                    if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0)
                    {
                        Directory.Delete(d, false);
                        res.DeletedDirs++;
                    }
                }
                catch { }
            }
            return res;
        }

        public static BinInfo GetRecycleBinInfo()
        {
            BinInfo info = new BinInfo();
            try
            {
                SHQUERYRBINFO q = new SHQUERYRBINFO();
                q.cbSize = (uint)Marshal.SizeOf(typeof(SHQUERYRBINFO));
                int hr = SHQueryRecycleBin(null, ref q);
                if (hr >= 0)
                {
                    info.Ok = true;
                    info.SizeBytes = q.i64Size;
                    info.Items = q.i64NumItems;
                }
            }
            catch { }
            return info;
        }

        public static bool EmptyRecycleBin(out string error)
        {
            error = "";
            try
            {
                int hr = SHEmptyRecycleBin(IntPtr.Zero, null, 7);
                if (hr >= 0) return true;
                error = "Не удалось очистить корзину (код 0x" + hr.ToString("X8") + ").";
                return false;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static bool FlushDns(out string error)
        {
            error = "";
            int code;
            ProcessRunner.Run("ipconfig.exe", "/flushdns", 8000, out code);
            if (code == 0) return true;
            error = "ipconfig завершился с кодом " + code + ".";
            return false;
        }

        public static string PingSummary()
        {
            string[] hosts = new string[] { "1.1.1.1", "8.8.8.8" };
            List<string> parts = new List<string>();
            bool anyReply = false;
            using (Ping ping = new Ping())
            {
                foreach (string host in hosts)
                {
                    long sum = 0;
                    int ok = 0;
                    int total = 3;
                    for (int i = 0; i < total; i++)
                    {
                        try
                        {
                            PingReply r = ping.Send(host, 1500);
                            if (r != null && r.Status == IPStatus.Success)
                            {
                                ok++;
                                sum += r.RoundtripTime;
                            }
                        }
                        catch { }
                    }
                    if (ok > 0) anyReply = true;
                    string res = ok > 0 ? (sum / ok) + " мс" : "нет ответа";
                    int loss = (int)Math.Round((total - ok) * 100.0 / total);
                    parts.Add(host + " — " + res + " (" + loss + "% потерь)");
                }
            }
            if (!anyReply) return "Нет ответа от 1.1.1.1 и 8.8.8.8 — проверьте подключение к сети.";
            return string.Join("  ·  ", parts.ToArray());
        }

        private static string ThumbCacheDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer"); }
        }

        private static List<string> ThumbCacheFiles()
        {
            List<string> files = new List<string>();
            try
            {
                if (!Directory.Exists(ThumbCacheDir)) return files;
                foreach (string f in Directory.GetFiles(ThumbCacheDir))
                {
                    string n = Path.GetFileName(f).ToLowerInvariant();
                    if (n.StartsWith("thumbcache_") || n.StartsWith("iconcache_")) files.Add(f);
                }
            }
            catch { }
            return files;
        }

        public static long GetThumbCacheSize(out int files)
        {
            List<string> list = ThumbCacheFiles();
            files = list.Count;
            long total = 0;
            foreach (string f in list)
            {
                try { total += new FileInfo(f).Length; } catch { }
            }
            return total;
        }

        public static TempCleanResult CleanThumbCache()
        {
            TempCleanResult res = new TempCleanResult();
            try
            {
                foreach (Process p in Process.GetProcessesByName("explorer"))
                {
                    try { p.Kill(); } catch { }
                    finally { p.Dispose(); }
                }
                System.Threading.Thread.Sleep(500);
                foreach (string f in ThumbCacheFiles())
                {
                    try
                    {
                        long len = 0;
                        try { len = new FileInfo(f).Length; } catch { }
                        File.Delete(f);
                        res.FreedBytes += len;
                        res.DeletedFiles++;
                    }
                    catch { }
                }
                System.Threading.Thread.Sleep(400);
                if (Process.GetProcessesByName("explorer").Length == 0)
                    try { Process.Start("explorer.exe"); } catch { }
            }
            catch { }
            return res;
        }

        private static string[] ShaderCacheDirs()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return new string[]
            {
                Path.Combine(local, "D3DSCache"),
                Path.Combine(local, @"NVIDIA\DXCache"),
                Path.Combine(local, @"NVIDIA\GLCache"),
                Path.Combine(local, @"AMD\DxCache")
            };
        }

        public static long GetShaderCacheSize(out int files)
        {
            files = 0;
            long total = 0;
            foreach (string dir in ShaderCacheDirs())
            {
                if (!Directory.Exists(dir)) continue;
                List<string> list = new List<string>();
                List<string> dirs = new List<string>();
                Collect(dir, list, dirs);
                foreach (string f in list)
                {
                    try { total += new FileInfo(f).Length; files++; } catch { }
                }
            }
            return total;
        }

        public static TempCleanResult CleanShaderCache()
        {
            TempCleanResult res = new TempCleanResult();
            foreach (string dir in ShaderCacheDirs())
            {
                if (!Directory.Exists(dir)) continue;
                List<string> files = new List<string>();
                List<string> dirs = new List<string>();
                Collect(dir, files, dirs);
                foreach (string f in files)
                {
                    try
                    {
                        long len = 0;
                        try { len = new FileInfo(f).Length; } catch { }
                        File.Delete(f);
                        res.FreedBytes += len;
                        res.DeletedFiles++;
                    }
                    catch { }
                }
            }
            return res;
        }

        private static void CollectApps(RegistryKey root, string[] paths, List<string> entries, HashSet<string> seen)
        {
            foreach (string path in paths)
            {
                try
                {
                    using (RegistryKey k = root.OpenSubKey(path, false))
                    {
                        if (k == null) continue;
                        foreach (string sub in k.GetSubKeyNames())
                        {
                            try
                            {
                                using (RegistryKey app = k.OpenSubKey(sub, false))
                                {
                                    if (app == null) continue;
                                    object dn = app.GetValue("DisplayName");
                                    if (dn == null) continue;
                                    string name = Convert.ToString(dn).Trim();
                                    if (name.Length == 0) continue;
                                    object sys = app.GetValue("SystemComponent");
                                    if (sys != null && Convert.ToInt32(sys) == 1) continue;
                                    if (app.GetValue("ParentKeyName") != null) continue;
                                    string ver = Convert.ToString(app.GetValue("DisplayVersion") ?? "");
                                    string pub = Convert.ToString(app.GetValue("Publisher") ?? "");
                                    string line = name;
                                    if (ver.Length > 0) line += " — " + ver;
                                    if (pub.Length > 0) line += " · " + pub;
                                    if (seen.Add(line)) entries.Add(line);
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }
        }

        public static string SaveInstalledAppsList()
        {
            List<string> entries = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CollectApps(Registry.LocalMachine, new string[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            }, entries, seen);
            CollectApps(Registry.CurrentUser, new string[]
            {
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall"
            }, entries, seen);
            entries.Sort(StringComparer.OrdinalIgnoreCase);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Установленные программы — " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            sb.AppendLine("Всего: " + entries.Count);
            sb.AppendLine();
            foreach (string e in entries) sb.AppendLine(e);
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string path = Path.Combine(desktop, "Установленные программы-" + DateTime.Now.ToString("yyyy-MM-dd") + ".txt");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            return path;
        }

        public static string CpuBenchmark()
        {
            int threads = Environment.ProcessorCount;
            long[] counts = new long[threads];
            Thread[] workers = new Thread[threads];
            for (int i = 0; i < threads; i++)
            {
                int idx = i;
                workers[i] = new Thread(delegate()
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    uint x = (uint)(idx * 7919 + 12345);
                    long n = 0;
                    while (sw.ElapsedMilliseconds < 800)
                    {
                        for (int k = 0; k < 4000; k++)
                        {
                            x = x * 1664525u + 1013904223u;
                        }
                        n += 4000;
                    }
                    counts[idx] = n + (x & 1);
                });
                workers[i].IsBackground = true;
                workers[i].Start();
            }
            foreach (Thread t in workers) t.Join();
            long total = 0;
            foreach (long c in counts) total += c;
            double mops = total / 0.8 / 1000000.0;
            return "Результат: " + mops.ToString("N0") + " млн оп/с · " + threads + " потоков";
        }

        public static string SaveReport()
        {
            HardwareData d = HardwareInfo.Collect();
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Наладчик — отчёт о системе");
            sb.AppendLine("Дата: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            sb.AppendLine("Компьютер: " + d.MachineName + " · пользователь " + d.UserName);
            sb.AppendLine();
            sb.AppendLine("ПРОЦЕССОР");
            sb.AppendLine("  Модель: " + d.CpuName);
            sb.AppendLine("  Ядра / потоки: " + d.CpuCores + " / " + d.CpuThreads);
            if (d.CpuMaxMhz > 0) sb.AppendLine("  Базовая частота: " + (d.CpuMaxMhz / 1000.0).ToString("0.00") + " ГГц");
            if (d.CpuSocket != "") sb.AppendLine("  Сокет: " + d.CpuSocket);
            if (d.CpuL3Kb > 0) sb.AppendLine("  Кэш L3: " + (d.CpuL3Kb / 1024) + " МБ");
            if (d.CpuVendor != "") sb.AppendLine("  Производитель: " + d.CpuVendor);
            sb.AppendLine();
            sb.AppendLine("ВИДЕОКАРТА");
            sb.AppendLine("  Модель: " + d.GpuNames);
            if (d.GpuMemoryText != "") sb.AppendLine("  Видеопамять: " + d.GpuMemoryText);
            if (d.GpuDriver != "") sb.AppendLine("  Драйвер: " + d.GpuDriver);
            sb.AppendLine();
            sb.AppendLine("ОПЕРАТИВНАЯ ПАМЯТЬ");
            sb.AppendLine("  Всего: " + Theme.FormatGb(d.RamTotalBytes));
            for (int i = 0; i < d.RamModules.Count; i++)
            {
                RamModule m = d.RamModules[i];
                string line = "  Модуль " + (i + 1) + ": " + m.Capacity;
                if (m.Speed != "") line += " · " + m.Speed;
                if (m.Maker != "") line += " · " + m.Maker;
                sb.AppendLine(line);
            }
            sb.AppendLine();
            sb.AppendLine("МАТЕРИНСКАЯ ПЛАТА И BIOS");
            sb.AppendLine("  Плата: " + (d.BoardManufacturer + " " + d.BoardProduct).Trim());
            sb.AppendLine("  BIOS: " + (d.BiosVersion + (d.BiosDate != "" ? " · " + d.BiosDate : "")).Trim());
            sb.AppendLine();
            sb.AppendLine("НАКОПИТЕЛИ");
            for (int i = 0; i < d.Disks.Count; i++)
            {
                DiskInfoItem dk = d.Disks[i];
                string line = "  Диск " + (i + 1) + ": " + dk.Model + " · " + dk.Size;
                if (dk.Type != "") line += " · " + dk.Type;
                if (dk.Bus != "") line += " " + dk.Bus;
                sb.AppendLine(line);
            }
            sb.AppendLine();
            sb.AppendLine("СЕТЬ");
            sb.AppendLine("  Адаптер: " + d.NetAdapter);
            sb.AppendLine("  IP-адрес: " + d.NetIp);
            sb.AppendLine("  MAC-адрес: " + d.NetMac);
            if (d.NetSpeed != "") sb.AppendLine("  Скорость: " + d.NetSpeed);
            sb.AppendLine();
            sb.AppendLine("ОПЕРАЦИОННАЯ СИСТЕМА");
            sb.AppendLine("  Система: " + d.OsCaption);
            sb.AppendLine("  Версия: " + d.OsVersion + " (сборка " + d.OsBuild + ")");
            sb.AppendLine("  Архитектура: " + d.OsArch);
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string path = Path.Combine(desktop, "Наладчик-отчёт-" + DateTime.Now.ToString("yyyy-MM-dd-HHmm") + ".txt");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            return path;
        }
    }
}

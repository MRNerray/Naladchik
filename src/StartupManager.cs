using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace Naladchik
{
    public class StartupItem
    {
        public string Name = "";
        public string Command = "";
        public string Source = "";
        public string Location = "";
        public bool Enabled;
    }

    public static class StartupManager
    {
        private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string BackupPath = @"Software\Naladchik\StartupBackup";

        private static string UserStartupDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.Startup); } }
        private static string CommonStartupDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup); } }
        private static string UserBackupDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Naladchik", "StartupBackup"); } }
        private static string CommonBackupDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Naladchik", "StartupBackup"); } }

        public static List<StartupItem> GetAll()
        {
            List<StartupItem> list = new List<StartupItem>();
            ReadRun(Registry.CurrentUser, "HKCU", "Реестр · пользователь", list);
            ReadRun(Registry.LocalMachine, "HKLM", "Реестр · система", list);
            ReadFolder(UserStartupDir, "UserFolder", "Папка автозагрузки", list);
            ReadFolder(CommonStartupDir, "CommonFolder", "Папка · все пользователи", list);
            ReadBackup(Registry.CurrentUser, "BackupHKCU", "Реестр · пользователь", list);
            ReadBackup(Registry.LocalMachine, "BackupHKLM", "Реестр · система", list);
            ReadBackupFolder(UserBackupDir, "BackupUserFolder", "Папка автозагрузки", list);
            ReadBackupFolder(CommonBackupDir, "BackupCommonFolder", "Папка · все пользователи", list);
            list.Sort(delegate(StartupItem a, StartupItem b)
            {
                if (a.Enabled != b.Enabled) return a.Enabled ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        private static void ReadRun(RegistryKey root, string loc, string source, List<StartupItem> list)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(RunPath, false))
                {
                    if (k == null) return;
                    foreach (string name in k.GetValueNames())
                    {
                        if (string.IsNullOrEmpty(name)) continue;
                        string cmd = "";
                        try
                        {
                            object v = k.GetValue(name);
                            cmd = v == null ? "" : Convert.ToString(v);
                        }
                        catch { }
                        StartupItem it = new StartupItem();
                        it.Name = name; it.Command = cmd; it.Source = source; it.Location = loc; it.Enabled = true;
                        list.Add(it);
                    }
                }
            }
            catch { }
        }

        private static void ReadBackup(RegistryKey root, string loc, string source, List<StartupItem> list)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(BackupPath, false))
                {
                    if (k == null) return;
                    foreach (string name in k.GetValueNames())
                    {
                        if (string.IsNullOrEmpty(name)) continue;
                        string cmd = "";
                        try
                        {
                            object v = k.GetValue(name);
                            cmd = v == null ? "" : Convert.ToString(v);
                        }
                        catch { }
                        StartupItem it = new StartupItem();
                        it.Name = name; it.Command = cmd; it.Source = source; it.Location = loc; it.Enabled = false;
                        list.Add(it);
                    }
                }
            }
            catch { }
        }

        private static void ReadFolder(string dir, string loc, string source, List<StartupItem> list)
        {
            try
            {
                if (!Directory.Exists(dir)) return;
                foreach (string file in Directory.GetFiles(dir))
                {
                    string name = Path.GetFileName(file);
                    if (name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    StartupItem it = new StartupItem();
                    it.Name = name; it.Command = file; it.Source = source; it.Location = loc; it.Enabled = true;
                    list.Add(it);
                }
            }
            catch { }
        }

        private static void ReadBackupFolder(string dir, string loc, string source, List<StartupItem> list)
        {
            ReadFolder(dir, loc, source, list);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].Location == loc) { list[i].Enabled = false; list[i].Source = source; }
            }
        }

        public static bool Disable(StartupItem item, out string error)
        {
            error = "";
            try
            {
                if (item.Location == "HKCU" || item.Location == "HKLM")
                {
                    RegistryKey root = item.Location == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine;
                    using (RegistryKey run = root.OpenSubKey(RunPath, true))
                    {
                        if (run == null) { error = "Ветка автозагрузки не найдена."; return false; }
                        object val = run.GetValue(item.Name);
                        if (val == null) { error = "Запись уже удалена или изменена."; return false; }
                        string cmd = Convert.ToString(val);
                        using (RegistryKey bk = root.CreateSubKey(BackupPath))
                        {
                            bk.SetValue(item.Name, cmd, cmd != null && cmd.Contains("%") ? RegistryValueKind.ExpandString : RegistryValueKind.String);
                        }
                        run.DeleteValue(item.Name);
                    }
                    return true;
                }
                if (item.Location == "UserFolder") return MoveFile(item.Command, UserBackupDir, out error);
                if (item.Location == "CommonFolder") return MoveFile(item.Command, CommonBackupDir, out error);
                error = "Запись уже отключена.";
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                error = "Недостаточно прав. Запустите «Наладчик» от имени администратора.";
                return false;
            }
            catch (System.Security.SecurityException)
            {
                error = "Недостаточно прав. Запустите «Наладчик» от имени администратора.";
                return false;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static bool Enable(StartupItem item, out string error)
        {
            error = "";
            try
            {
                if (item.Location == "BackupHKCU" || item.Location == "BackupHKLM")
                {
                    RegistryKey root = item.Location == "BackupHKCU" ? Registry.CurrentUser : Registry.LocalMachine;
                    using (RegistryKey bk = root.OpenSubKey(BackupPath, true))
                    {
                        if (bk == null) { error = "Резервная копия не найдена."; return false; }
                        object val = bk.GetValue(item.Name);
                        if (val == null) { error = "Запись не найдена в резервной копии."; return false; }
                        string cmd = Convert.ToString(val);
                        using (RegistryKey run = root.CreateSubKey(RunPath))
                        {
                            run.SetValue(item.Name, cmd, cmd != null && cmd.Contains("%") ? RegistryValueKind.ExpandString : RegistryValueKind.String);
                        }
                        bk.DeleteValue(item.Name);
                    }
                    return true;
                }
                if (item.Location == "BackupUserFolder") return MoveFile(item.Command, UserStartupDir, out error);
                if (item.Location == "BackupCommonFolder") return MoveFile(item.Command, CommonStartupDir, out error);
                error = "Запись уже включена.";
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                error = "Недостаточно прав. Запустите «Наладчик» от имени администратора.";
                return false;
            }
            catch (System.Security.SecurityException)
            {
                error = "Недостаточно прав. Запустите «Наладчик» от имени администратора.";
                return false;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        private static bool MoveFile(string sourceFile, string targetDir, out string error)
        {
            error = "";
            try
            {
                if (!File.Exists(sourceFile)) { error = "Файл не найден."; return false; }
                Directory.CreateDirectory(targetDir);
                string name = Path.GetFileName(sourceFile);
                string dest = Path.Combine(targetDir, name);
                int n = 2;
                while (File.Exists(dest))
                {
                    string baseName = Path.GetFileNameWithoutExtension(name);
                    string ext = Path.GetExtension(name);
                    dest = Path.Combine(targetDir, baseName + " (" + n + ")" + ext);
                    n++;
                }
                File.Move(sourceFile, dest);
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                error = "Недостаточно прав. Запустите «Наладчик» от имени администратора.";
                return false;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static bool Add(string exePath, out string error)
        {
            error = "";
            try
            {
                if (!File.Exists(exePath)) { error = "Файл не найден."; return false; }
                string name = Path.GetFileNameWithoutExtension(exePath);
                if (string.IsNullOrEmpty(name)) name = "Program";
                using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunPath))
                {
                    string unique = name;
                    int n = 2;
                    while (run.GetValue(unique) != null)
                    {
                        unique = name + " (" + n + ")";
                        n++;
                    }
                    run.SetValue(unique, "\"" + exePath + "\"", RegistryValueKind.String);
                }
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Naladchik
{
    public class SuspendedInfo
    {
        public int Pid;
        public string Name = "";
        public long StartTicks;
        public bool Boost;
    }

    public class ProcessManager
    {
        private static readonly HashSet<string> ProtectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "system", "registry", "memory compression", "idle", "smss", "csrss", "wininit", "winlogon",
            "services", "lsass", "lsaiso", "fontdrvhost", "dwm", "explorer", "sihost", "taskhostw", "taskhost",
            "ctfmon", "runtimebroker", "startmenuexperiencehost", "shellexperiencehost", "searchapp", "searchui",
            "searchindexer", "searchhost", "textinputhost", "applicationframehost", "conhost", "dllhost", "svchost",
            "spoolsv", "wuauclt", "msmpeng", "nissrv", "securityhealthservice", "securityhealthsystray", "smartscreen",
            "audiodg", "wudfhost", "dashost", "unsecapp", "wmiprvse", "msdtc", "sppsvc", "wlanext", "systemsettings",
            "lockapp", "useroobebroker", "gamebar", "gamebarftserver", "gamingservices", "gamingservicesnet",
            "taskmgr", "winver", "mmc", "regedit", "naladchik", "multitool",
            // антивирусы и средства защиты
            "avp", "avpui", "kaspersky", "ekrn", "egui", "avastui", "avastsvc", "avgsvc", "avgui", "avgcsrva",
            "drweb", "dwengine", "mbam", "mbamservice", "nortonsecurity", "bdagent", "bdservicehost", "eset",
            "ekrn", "ekrn", "sophos", "sophoshealth", "trafscout", "zav"
        };

        private readonly Dictionary<int, SuspendedInfo> suspended = new Dictionary<int, SuspendedInfo>();
        private readonly Dictionary<int, CpuSample> cpuSamples = new Dictionary<int, CpuSample>();
        private readonly string windowsDir;
        private DateTime lastSnapshot = DateTime.MinValue;
        private readonly int cores = Environment.ProcessorCount;
        private readonly int selfPid = Process.GetCurrentProcess().Id;
        public int CurrentSessionId;
        public HashSet<string> Exclusions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public bool IsBoostActive;

        private class CpuSample
        {
            public long StartTicks;
            public TimeSpan Cpu;
        }

        public ProcessManager()
        {
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            windowsDir = win.TrimEnd('\\') + "\\";
            CurrentSessionId = Process.GetCurrentProcess().SessionId;
        }

        public bool IsProtectedName(string name)
        {
            return ProtectedNames.Contains(name);
        }

        public bool IsSuspended(int pid)
        {
            return suspended.ContainsKey(pid);
        }

        public bool IsExcluded(string name)
        {
            return Exclusions.Contains(name);
        }

        public static long GetStartTicks(Process p)
        {
            try { return p.StartTime.Ticks; }
            catch { return 0; }
        }

        private bool IsProtectedByPath(Process p)
        {
            try
            {
                string path = p.MainModule.FileName;
                if (!string.IsNullOrEmpty(path) && path.StartsWith(windowsDir, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch
            {
                return true;
            }
            return false;
        }

        public bool IsProtectedProcess(Process p, string name)
        {
            if (IsProtectedName(name)) return true;
            try
            {
                if (p.SessionId == 0) return true;
            }
            catch
            {
                return true;
            }
            return IsProtectedByPath(p);
        }

        public bool Suspend(int pid, string name, long startTicks, bool boost)
        {
            if (IsProtectedName(name)) return false;
            if (Exclusions.Contains(name)) return false;
            lock (suspended)
            {
                if (suspended.ContainsKey(pid)) return false;
            }
            bool ok = Native.SuspendProcess(pid);
            if (!ok) return false;
            SuspendedInfo info = new SuspendedInfo();
            info.Pid = pid;
            info.Name = name;
            info.StartTicks = startTicks;
            info.Boost = boost;
            lock (suspended)
            {
                suspended[pid] = info;
            }
            return true;
        }

        public bool Resume(int pid, bool onlyBoost)
        {
            SuspendedInfo info;
            lock (suspended)
            {
                if (!suspended.TryGetValue(pid, out info)) return false;
                if (onlyBoost && !info.Boost) return false;
            }
            bool ok = Native.ResumeProcess(pid);
            lock (suspended)
            {
                suspended.Remove(pid);
            }
            return ok;
        }

        public void Forget(int pid)
        {
            lock (suspended)
            {
                suspended.Remove(pid);
            }
        }

        public int ResumeAll(bool onlyBoost)
        {
            List<int> pids = new List<int>();
            lock (suspended)
            {
                foreach (KeyValuePair<int, SuspendedInfo> kv in suspended)
                {
                    if (!onlyBoost || kv.Value.Boost) pids.Add(kv.Key);
                }
            }
            int count = 0;
            foreach (int pid in pids)
            {
                if (Resume(pid, onlyBoost)) count++;
            }
            return count;
        }

        public List<SuspendedInfo> GetSuspended(bool onlyBoost)
        {
            List<SuspendedInfo> list = new List<SuspendedInfo>();
            lock (suspended)
            {
                foreach (KeyValuePair<int, SuspendedInfo> kv in suspended)
                {
                    if (!onlyBoost || kv.Value.Boost) list.Add(kv.Value);
                }
            }
            list.Sort(delegate (SuspendedInfo a, SuspendedInfo b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        public List<CandidateRow> GetBoostCandidates()
        {
            List<CandidateRow> list = new List<CandidateRow>();
            Process[] all = Process.GetProcesses();
            foreach (Process p in all)
            {
                try
                {
                    if (p.Id == selfPid || p.Id <= 4) continue;
                    if (p.SessionId != CurrentSessionId) continue;
                    string name = p.ProcessName;
                    if (IsProtectedName(name)) continue;
                    if (Exclusions.Contains(name)) continue;
                    lock (suspended) { if (suspended.ContainsKey(p.Id)) continue; }
                    if (IsProtectedByPath(p)) continue;
                    long mem = 0;
                    try { mem = p.WorkingSet64; } catch { }
                    if (mem < 5L * 1024 * 1024) continue;
                    CandidateRow c = new CandidateRow();
                    c.Pid = p.Id;
                    c.Name = name;
                    c.MemoryMb = mem / 1048576.0;
                    c.StartTicks = GetStartTicks(p);
                    try { c.HasWindow = p.MainWindowHandle != IntPtr.Zero; } catch { c.HasWindow = false; }
                    list.Add(c);
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }
            list.Sort(delegate (CandidateRow a, CandidateRow b) { return b.MemoryMb.CompareTo(a.MemoryMb); });
            return list;
        }

        public List<ProcRow> GetSnapshot()
        {
            DateTime now = DateTime.UtcNow;
            double elapsed = lastSnapshot == DateTime.MinValue ? 0 : (now - lastSnapshot).TotalSeconds;
            Dictionary<int, CpuSample> newSamples = new Dictionary<int, CpuSample>();
            List<ProcRow> rows = new List<ProcRow>();
            Process[] all = Process.GetProcesses();
            foreach (Process p in all)
            {
                try
                {
                    ProcRow r = new ProcRow();
                    r.Pid = p.Id;
                    string name = "";
                    try { name = p.ProcessName; } catch { continue; }
                    r.Name = name;
                    try { r.MemoryMb = p.WorkingSet64 / 1048576.0; } catch { r.MemoryMb = 0; }
                    long st = GetStartTicks(p);
                    r.StartTicks = st;
                    bool gotCpu = false;
                    TimeSpan cpuTime = TimeSpan.Zero;
                    try { cpuTime = p.TotalProcessorTime; gotCpu = true; } catch { }
                    if (gotCpu)
                    {
                        CpuSample prev;
                        if (elapsed > 0.05 && cpuSamples.TryGetValue(p.Id, out prev) && prev.StartTicks == st)
                        {
                            double delta = (cpuTime - prev.Cpu).TotalSeconds;
                            double pct = delta / elapsed * 100.0 / cores;
                            if (pct < 0) pct = 0;
                            if (pct > 100) pct = 100;
                            r.Cpu = Math.Round(pct, 1);
                        }
                        CpuSample cs = new CpuSample();
                        cs.StartTicks = st;
                        cs.Cpu = cpuTime;
                        newSamples[p.Id] = cs;
                    }
                    bool isSusp;
                    SuspendedInfo si = null;
                    lock (suspended)
                    {
                        isSusp = suspended.TryGetValue(p.Id, out si);
                    }
                    r.IsSuspended = isSusp;
                    r.IsProtected = IsProtectedProcess(p, r.Name);
                    if (isSusp) r.Status = (si != null && si.Boost) ? "Пауза (турбо)" : "Приостановлен";
                    else if (r.IsProtected) r.Status = "Защищён";
                    else r.Status = "";
                    rows.Add(r);
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }
            cpuSamples.Clear();
            foreach (KeyValuePair<int, CpuSample> kv in newSamples) cpuSamples[kv.Key] = kv.Value;
            lastSnapshot = now;
            return rows;
        }

        public TrimResult TrimWorkingSets()
        {
            SystemMonitor mon = new SystemMonitor();
            MemoryInfo before = mon.GetMemory();
            int done = 0;
            Process[] all = Process.GetProcesses();
            foreach (Process p in all)
            {
                try
                {
                    if (p.Id == selfPid || p.Id <= 4) continue;
                    if (p.SessionId != CurrentSessionId) continue;
                    string name = p.ProcessName;
                    if (IsProtectedName(name)) continue;
                    if (Exclusions.Contains(name)) continue;
                    if (IsProtectedByPath(p)) continue;
                    if (Native.TrimProcessWorkingSet(p.Id)) done++;
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }
            System.Threading.Thread.Sleep(300);
            MemoryInfo after = mon.GetMemory();
            TrimResult res = new TrimResult();
            double freed = (after.Avail - before.Avail) / 1048576.0;
            if (freed < 0) freed = 0;
            res.FreedMb = freed;
            res.Processes = done;
            res.AvailAfterMb = after.Avail / 1048576.0;
            return res;
        }
    }

    public static class PowerPlanManager
    {
        public const string HighPerformanceGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        public const string UltimateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";

        public static PowerPlanInfo GetActivePlan()
        {
            int code;
            string outp = ProcessRunner.Run("powercfg.exe", "/getactivescheme", 3000, out code);
            if (string.IsNullOrEmpty(outp)) return null;
            Match m = Regex.Match(outp, @"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})");
            if (!m.Success) return null;
            PowerPlanInfo info = new PowerPlanInfo();
            info.Guid = m.Groups[1].Value.ToLowerInvariant();
            Match nm = Regex.Match(outp, @"\(([^()]+)\)");
            info.Name = nm.Success ? nm.Groups[1].Value.Trim() : "";
            return info;
        }

        public static bool SetActive(string guid)
        {
            int code;
            ProcessRunner.Run("powercfg.exe", "/setactive " + guid, 3000, out code);
            return code == 0;
        }

        public static bool IsHighPerformance(PowerPlanInfo plan)
        {
            if (plan == null) return false;
            string g = plan.Guid.ToLowerInvariant();
            if (g == HighPerformanceGuid || g == UltimateGuid) return true;
            string n = (plan.Name ?? "").ToLowerInvariant();
            if (n.IndexOf("максимальн", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (n.IndexOf("высокая произв", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (n.IndexOf("ultimate", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (n.IndexOf("high performance", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Naladchik
{
    public static class SelfTest
    {
        public static void Run()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Naladchik self-test " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("OS: " + Environment.OSVersion.VersionString + " 64bit=" + Environment.Is64BitOperatingSystem);
            sb.AppendLine("Admin: " + Ui.IsAdmin());

            try
            {
                HardwareData hw = HardwareInfo.Collect();
                sb.AppendLine("--- Hardware ---");
                sb.AppendLine("CPU: " + hw.CpuName + " | cores=" + hw.CpuCores + " threads=" + hw.CpuThreads + " maxMhz=" + hw.CpuMaxMhz + " socket=" + hw.CpuSocket + " l3kb=" + hw.CpuL3Kb + " vendor=" + hw.CpuVendor);
                sb.AppendLine("GPU: " + hw.GpuNames + " | vram=" + hw.GpuMemoryText + " | driver=" + hw.GpuDriver);
                sb.AppendLine("NVIDIA: smi=" + (hw.NvidiaSmiPath ?? "null") + " name=" + hw.NvidiaName + " vramMb=" + hw.NvidiaVramMb);
                sb.AppendLine("RAM total: " + hw.RamTotalBytes + " (" + Theme.FormatGb(hw.RamTotalBytes) + ") modules=" + hw.RamModules.Count);
                foreach (RamModule m in hw.RamModules)
                    sb.AppendLine("  RAM module: slot=" + m.Slot + " cap=" + m.Capacity + " speed=" + m.Speed + " maker=" + m.Maker);
                sb.AppendLine("Board: " + hw.BoardManufacturer + " | " + hw.BoardProduct);
                sb.AppendLine("BIOS: " + hw.BiosManufacturer + " | " + hw.BiosVersion + " | " + hw.BiosDate);
                sb.AppendLine("Disks: " + hw.Disks.Count);
                foreach (DiskInfoItem d in hw.Disks)
                    sb.AppendLine("  Disk: " + d.Model + " | " + d.Size + " | " + d.Type + " | " + d.Bus);
                sb.AppendLine("OS: " + hw.OsCaption + " | " + hw.OsVersion + " | build " + hw.OsBuild + " | " + hw.OsArch);
                sb.AppendLine("Net: " + hw.NetAdapter + " | IP " + hw.NetIp + " | MAC " + hw.NetMac + " | " + hw.NetSpeed);
                sb.AppendLine("Machine: " + hw.MachineName + " user=" + hw.UserName);
            }
            catch (Exception ex)
            {
                sb.AppendLine("HW ERROR: " + ex);
            }

            try
            {
                SystemMonitor mon = new SystemMonitor();
                mon.CpuPercent();
                Thread.Sleep(400);
                sb.AppendLine("--- Live ---");
                sb.AppendLine("CPU%: " + mon.CpuPercent().ToString("0.0"));
                MemoryInfo m = mon.GetMemory();
                sb.AppendLine("RAM: total=" + m.TotalGb.ToString("0.00") + "GB avail=" + m.AvailGb.ToString("0.00") + "GB used=" + m.UsedPercent.ToString("0.0") + "%");
                double? temp = HardwareInfo.TryGetCpuTemperature();
                sb.AppendLine("CPU temp: " + (temp.HasValue ? temp.Value.ToString("0.0") : "n/a"));
                GpuSample gs = HardwareInfo.QueryNvidiaSample();
                sb.AppendLine("GPU sample: ok=" + gs.Ok + " util=" + gs.Util + " mem=" + gs.MemUsedMb + "/" + gs.MemTotalMb + " temp=" + gs.Temp.ToString("0.0"));
            }
            catch (Exception ex)
            {
                sb.AppendLine("LIVE ERROR: " + ex);
            }

            try
            {
                sb.AppendLine("--- Power plan ---");
                PowerPlanInfo plan = PowerPlanManager.GetActivePlan();
                sb.AppendLine("Active: " + (plan != null ? plan.Guid + " | " + plan.Name : "null") + " | highPerf=" + PowerPlanManager.IsHighPerformance(plan));
            }
            catch (Exception ex)
            {
                sb.AppendLine("PLAN ERROR: " + ex);
            }

            try
            {
                sb.AppendLine("--- Suspend/Resume test ---");
                ProcessStartInfo psi = new ProcessStartInfo("ping.exe", "-n 30 127.0.0.1");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                Process p = Process.Start(psi);
                Thread.Sleep(500);
                IntPtr h = Native.OpenProcess(Native.PROCESS_SUSPEND_RESUME, false, p.Id);
                int r1 = -999;
                int r2 = -999;
                if (h != IntPtr.Zero)
                {
                    r1 = Native.NtSuspendProcess(h);
                    Thread.Sleep(200);
                    bool aliveWhileSuspended = !p.HasExited;
                    r2 = Native.NtResumeProcess(h);
                    Native.CloseHandle(h);
                    sb.AppendLine("handle=" + (h != IntPtr.Zero) + " suspendStatus=" + r1 + " resumeStatus=" + r2 + " aliveWhileSuspended=" + aliveWhileSuspended);
                }
                else
                {
                    sb.AppendLine("OpenProcess failed, lastError=" + System.Runtime.InteropServices.Marshal.GetLastWin32Error());
                }
                try { p.Kill(); } catch { }
                p.Dispose();
            }
            catch (Exception ex)
            {
                sb.AppendLine("SUSPEND ERROR: " + ex);
            }

            try
            {
                sb.AppendLine("--- ProcessManager ---");
                ProcessManager pm = new ProcessManager();
                List<CandidateRow> cands = pm.GetBoostCandidates();
                sb.AppendLine("Boost candidates: " + cands.Count);
                int shown = 0;
                foreach (CandidateRow c in cands)
                {
                    if (shown++ >= 12) break;
                    sb.AppendLine("  " + c.Name + " pid=" + c.Pid + " mem=" + c.MemoryMb.ToString("0") + "MB");
                }
                List<ProcRow> snap = pm.GetSnapshot();
                Thread.Sleep(300);
                List<ProcRow> snap2 = pm.GetSnapshot();
                double topCpu = 0;
                string topName = "";
                foreach (ProcRow r in snap2)
                {
                    if (r.Cpu > topCpu) { topCpu = r.Cpu; topName = r.Name; }
                }
                sb.AppendLine("Process count: " + snap2.Count + " | top CPU: " + topName + " " + topCpu.ToString("0.0") + "%");
            }
            catch (Exception ex)
            {
                sb.AppendLine("PM ERROR: " + ex);
            }

            try
            {
                sb.AppendLine("--- Tweaks ---");
                List<TweakDef> tweaks = TweakManager.GetTweaks();
                foreach (TweakDef t in tweaks)
                    sb.AppendLine("  " + t.Id + " = " + (t.GetState() ? "on" : "off"));
                TweakDef menu = null;
                foreach (TweakDef t in tweaks) if (t.Id == "menudelay") menu = t;
                if (menu != null)
                {
                    bool before = menu.GetState();
                    TweakApplyResult r1 = menu.Apply(!before);
                    bool mid = menu.GetState();
                    TweakApplyResult r2 = menu.Apply(!mid);
                    bool after = menu.GetState();
                    sb.AppendLine("roundtrip menudelay: before=" + before + " mid=" + mid + " after=" + after + " ok=" + (r1.Ok && r2.Ok && mid == !before && after == before));
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("TWEAK ERROR: " + ex);
            }

            try
            {
                sb.AppendLine("--- Startup ---");
                List<StartupItem> sitems = StartupManager.GetAll();
                sb.AppendLine("Startup items: " + sitems.Count);
                int shownS = 0;
                foreach (StartupItem si in sitems)
                {
                    if (shownS++ >= 8) break;
                    sb.AppendLine("  " + (si.Enabled ? "[on] " : "[off] ") + si.Name + " | " + si.Source);
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("STARTUP ERROR: " + ex);
            }

            try
            {
                sb.AppendLine("--- Utilities ---");
                int tf;
                long tsize = UtilityActions.GetTempSize(out tf);
                BinInfo bi = UtilityActions.GetRecycleBinInfo();
                sb.AppendLine("Temp: " + tf + " files, " + tsize + " bytes");
                sb.AppendLine("Recycle bin: ok=" + bi.Ok + " items=" + bi.Items + " size=" + bi.SizeBytes);
            }
            catch (Exception ex)
            {
                sb.AppendLine("UTIL ERROR: " + ex);
            }

            sb.AppendLine("DONE");
            try
            {
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest.txt"), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }
}

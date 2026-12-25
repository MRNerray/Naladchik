using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;

namespace Naladchik
{
    public static class HardwareInfo
    {
        public static string FindNvidiaSmi()
        {
            try
            {
                string sys = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
                if (File.Exists(sys)) return sys;
                string legacy = @"C:\Program Files\NVIDIA Corporation\NVSMI\nvidia-smi.exe";
                if (File.Exists(legacy)) return legacy;
                string pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (string dir in pathVar.Split(';'))
                {
                    if (string.IsNullOrWhiteSpace(dir)) continue;
                    try
                    {
                        string cand = Path.Combine(dir.Trim(), "nvidia-smi.exe");
                        if (File.Exists(cand)) return cand;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        public static string CleanName(string s)
        {
            if (s == null) return "";
            s = s.Replace("(R)", "").Replace("(TM)", "").Replace("(tm)", "");
            s = Regex.Replace(s, @"\s+", " ").Trim();
            return s;
        }

        public static string ShortCpuName(string full)
        {
            string s = CleanName(full);
            string[] cut = { "Intel Core ", "Intel ", "AMD ", "Core ", "Processor", "CPU", "12th Gen ", "13th Gen ", "14th Gen ", "11th Gen ", "10th Gen ", "9th Gen " };
            foreach (string c in cut)
                s = s.Replace(c, "");
            s = Regex.Replace(s, @"\s+", " ").Trim();
            return s;
        }

        public static string ShortGpuName(string full)
        {
            string s = CleanName(full);
            string[] cut = { "NVIDIA ", "GeForce ", "AMD ", "Radeon ", "Intel ", "Graphics" };
            foreach (string c in cut)
                s = s.Replace(c, "");
            s = Regex.Replace(s, @"\s+", " ").Trim();
            return s;
        }

        private static string Str(ManagementObject o, string prop)
        {
            try
            {
                object v = o[prop];
                if (v == null) return "";
                return Convert.ToString(v, CultureInfo.InvariantCulture).Trim();
            }
            catch { return ""; }
        }

        private static ulong ULong(ManagementObject o, string prop)
        {
            try
            {
                object v = o[prop];
                if (v == null) return 0;
                return Convert.ToUInt64(v, CultureInfo.InvariantCulture);
            }
            catch { return 0; }
        }

        private static int Int(ManagementObject o, string prop)
        {
            try
            {
                object v = o[prop];
                if (v == null) return 0;
                return Convert.ToInt32(v, CultureInfo.InvariantCulture);
            }
            catch { return 0; }
        }

        public static HardwareData Collect()
        {
            HardwareData d = new HardwareData();
            d.MachineName = Environment.MachineName;
            d.UserName = Environment.UserName;

            // --- CPU ---
            try
            {
                ManagementObjectSearcher s = new ManagementObjectSearcher(
                    "SELECT Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, SocketDesignation, L3CacheSize, Manufacturer FROM Win32_Processor");
                foreach (ManagementObject o in s.Get())
                {
                    d.CpuName = CleanName(Str(o, "Name"));
                    d.CpuCores = Int(o, "NumberOfCores");
                    d.CpuThreads = Int(o, "NumberOfLogicalProcessors");
                    d.CpuMaxMhz = Int(o, "MaxClockSpeed");
                    d.CpuSocket = Str(o, "SocketDesignation");
                    d.CpuL3Kb = Int(o, "L3CacheSize");
                    string vendor = Str(o, "Manufacturer");
                    if (vendor.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0) d.CpuVendor = "Intel";
                    else if (vendor.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0) d.CpuVendor = "AMD";
                    else d.CpuVendor = vendor;
                    break;
                }
            }
            catch { }

            // --- GPU (WMI) ---
            try
            {
                ManagementObjectSearcher s = new ManagementObjectSearcher(
                    "SELECT Name, AdapterRAM, DriverVersion FROM Win32_VideoController");
                List<string> names = new List<string>();
                List<string> allNames = new List<string>();
                ulong maxRam = 0;
                string driver = "";
                foreach (ManagementObject o in s.Get())
                {
                    string name = CleanName(Str(o, "Name"));
                    if (name.Length == 0) continue;
                    allNames.Add(name);
                    bool virtualGpu = name.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0
                        || name.IndexOf("Remote", StringComparison.OrdinalIgnoreCase) >= 0
                        || name.IndexOf("Basic Render", StringComparison.OrdinalIgnoreCase) >= 0
                        || name.IndexOf("Parsec", StringComparison.OrdinalIgnoreCase) >= 0
                        || name.IndexOf("Mirror", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (virtualGpu) continue;
                    names.Add(name);
                    ulong ram = ULong(o, "AdapterRAM");
                    if (ram > maxRam) maxRam = ram;
                    string drv = Str(o, "DriverVersion");
                    if (drv.Length > 0) driver = drv;
                }
                if (names.Count == 0) names = allNames;
                d.GpuNames = names.Count > 0 ? string.Join(" + ", names.ToArray()) : "н/д";
                d.GpuDriver = driver;
                if (maxRam > 0) d.GpuMemoryText = Theme.FormatGb(maxRam);
            }
            catch { }

            // --- NVIDIA ---
            d.NvidiaSmiPath = FindNvidiaSmi();
            if (d.NvidiaSmiPath != null)
            {
                int code;
                string outp = ProcessRunner.Run(d.NvidiaSmiPath,
                    "--query-gpu=name,memory.total,driver_version --format=csv,noheader,nounits", 3000, out code);
                if (!string.IsNullOrEmpty(outp) && code == 0)
                {
                    string line = outp.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0];
                    string[] parts = line.Split(',');
                    if (parts.Length >= 2)
                    {
                        d.HasNvidiaSmi = true;
                        d.NvidiaName = CleanName(parts[0]);
                        long mb;
                        if (long.TryParse(parts[1].Trim(), out mb)) d.NvidiaVramMb = mb;
                        if (parts.Length >= 3 && d.GpuDriver.Length == 0) d.GpuDriver = parts[2].Trim();
                        d.GpuMemoryText = (d.NvidiaVramMb / 1024.0).ToString("0.#", CultureInfo.InvariantCulture) + " ГБ";
                    }
                }
            }

            // --- RAM modules ---
            try
            {
                ManagementObjectSearcher s = new ManagementObjectSearcher(
                    "SELECT Capacity, Speed, ConfiguredClockSpeed, Manufacturer, PartNumber, DeviceLocator FROM Win32_PhysicalMemory");
                foreach (ManagementObject o in s.Get())
                {
                    RamModule m = new RamModule();
                    m.Slot = Str(o, "DeviceLocator");
                    ulong cap = ULong(o, "Capacity");
                    m.Capacity = Theme.FormatGb(cap);
                    int speed = Int(o, "ConfiguredClockSpeed");
                    if (speed <= 0) speed = Int(o, "Speed");
                    m.Speed = speed > 0 ? speed + " МГц" : "";
                    m.Maker = CleanName(Str(o, "Manufacturer"));
                    if (m.Maker == "Unknown" || m.Maker == "No DIMM"
                        || m.Maker.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) m.Maker = "";
                    d.RamModules.Add(m);
                }
            }
            catch { }

            // --- RAM total ---
            try
            {
                ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
                foreach (ManagementObject o in s.Get())
                {
                    d.RamTotalBytes = ULong(o, "TotalPhysicalMemory");
                    break;
                }
            }
            catch { }
            if (d.RamTotalBytes == 0)
            {
                try
                {
                    foreach (RamModule m in d.RamModules)
                    {
                        string only = m.Capacity.Replace(" ГБ", "");
                        double g;
                        if (double.TryParse(only, NumberStyles.Any, CultureInfo.InvariantCulture, out g))
                            d.RamTotalBytes += (ulong)(g * 1073741824.0);
                    }
                }
                catch { }
            }

            // --- Motherboard ---
            try
            {
                ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Manufacturer, Product FROM Win32_BaseBoard");
                foreach (ManagementObject o in s.Get())
                {
                    string bm = CleanName(Str(o, "Manufacturer"));
                    if (bm.IndexOf("Micro-Star", StringComparison.OrdinalIgnoreCase) >= 0) bm = "MSI";
                    else if (bm.IndexOf("ASUSTeK", StringComparison.OrdinalIgnoreCase) >= 0 || bm.IndexOf("ASUS", StringComparison.OrdinalIgnoreCase) >= 0) bm = "ASUS";
                    else if (bm.IndexOf("Gigabyte", StringComparison.OrdinalIgnoreCase) >= 0) bm = "Gigabyte";
                    else if (bm.IndexOf("ASRock", StringComparison.OrdinalIgnoreCase) >= 0) bm = "ASRock";
                    d.BoardManufacturer = bm;
                    d.BoardProduct = CleanName(Str(o, "Product"));
                    break;
                }
            }
            catch { }

            // --- BIOS ---
            try
            {
                ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS");
                foreach (ManagementObject o in s.Get())
                {
                    d.BiosManufacturer = CleanName(Str(o, "Manufacturer"));
                    d.BiosVersion = CleanName(Str(o, "SMBIOSBIOSVersion"));
                    string rel = Str(o, "ReleaseDate");
                    if (rel.Length >= 8)
                    {
                        try
                        {
                            DateTime dt = ManagementDateTimeConverter.ToDateTime(rel);
                            d.BiosDate = dt.ToString("dd.MM.yyyy");
                        }
                        catch { d.BiosDate = rel; }
                    }
                    break;
                }
            }
            catch { }

            // --- Disks ---
            Dictionary<string, string> physType = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                ManagementScope scope = new ManagementScope(@"root\Microsoft\Windows\Storage");
                scope.Connect();
                ObjectQuery q = new ObjectQuery("SELECT FriendlyName, MediaType, BusType FROM MSFT_PhysicalDisk");
                ManagementObjectSearcher s = new ManagementObjectSearcher(scope, q);
                foreach (ManagementObject o in s.Get())
                {
                    string fn = Str(o, "FriendlyName");
                    int mt = Int(o, "MediaType");
                    int bt = Int(o, "BusType");
                    string type = "";
                    if (mt == 4) type = "SSD";
                    else if (mt == 3) type = "HDD";
                    else if (mt == 5) type = "SCM";
                    string bus = "";
                    if (bt == 17) bus = "NVMe";
                    else if (bt == 11) bus = "SATA";
                    else if (bt == 10) bus = "USB";
                    else if (bt == 8) bus = "RAID";
                    physType[fn] = (type + "|" + bus).Trim('|');
                }
            }
            catch { }
            try
            {
                ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Model, Size, InterfaceType, MediaType FROM Win32_DiskDrive");
                foreach (ManagementObject o in s.Get())
                {
                    string model = CleanName(Str(o, "Model"));
                    if (model.Length == 0) continue;
                    if (model.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    ulong size = ULong(o, "Size");
                    string iface = Str(o, "InterfaceType");
                    string meta;
                    string type = "";
                    string bus = "";
                    if (physType.TryGetValue(model, out meta))
                    {
                        string[] parts = meta.Split('|');
                        if (parts.Length > 0) type = parts[0];
                        if (parts.Length > 1) bus = parts[1];
                    }
                    if (bus.Length == 0)
                    {
                        if (iface.IndexOf("USB", StringComparison.OrdinalIgnoreCase) >= 0) bus = "USB";
                        else if (iface.IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0) bus = "NVMe";
                        else if (iface.IndexOf("SATA", StringComparison.OrdinalIgnoreCase) >= 0) bus = "SATA";
                    }
                    DiskInfoItem item = new DiskInfoItem();
                    item.Model = model;
                    item.Size = Theme.FormatSize(size);
                    item.Type = type;
                    item.Bus = bus;
                    d.Disks.Add(item);
                }
            }
            catch { }

            // --- OS ---
            try
            {
                ManagementObjectSearcher s = new ManagementObjectSearcher(
                    "SELECT Caption, Version, BuildNumber, OSArchitecture FROM Win32_OperatingSystem");
                foreach (ManagementObject o in s.Get())
                {
                    string cap = CleanName(Str(o, "Caption"));
                    cap = cap.Replace("Майкрософт ", "").Replace("Microsoft ", "");
                    d.OsCaption = cap;
                    d.OsVersion = Str(o, "Version");
                    d.OsBuild = Str(o, "BuildNumber");
                    d.OsArch = Str(o, "OSArchitecture");
                    break;
                }
            }
            catch { }

            // --- Network (active physical interface) ---
            try
            {
                NetworkInterface best = null;
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    string ident = (ni.Name + " " + ni.Description).ToLowerInvariant();
                    if (ident.Contains("tailscale") || ident.Contains("vpn") || ident.Contains("virtual")
                        || ident.Contains("hyper-v") || ident.Contains("wsl") || ident.Contains("zerotier")
                        || ident.Contains("radmin") || ident.Contains("hamachi") || ident.Contains("tunnel")
                        || ident.Contains("tap-") || ident.Contains("teredo") || ident.Contains("loopback"))
                        continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    bool hasV4 = false;
                    foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("169.254.") || ip.StartsWith("127.")) continue;
                        hasV4 = true;
                        break;
                    }
                    if (!hasV4) continue;
                    if (props.GatewayAddresses.Count > 0) { best = ni; break; }
                    if (best == null) best = ni;
                }
                if (best != null)
                {
                    string ndesc = CleanName(best.Description);
                    ndesc = ndesc.Replace("160MHz", "").Replace("Wireless", "").Replace("  ", " ").Trim();
                    string adapter = best.Name;
                    if (ndesc.Length > 0 && !ndesc.Equals(best.Name, StringComparison.OrdinalIgnoreCase))
                        adapter = best.Name + " · " + ndesc;
                    if (adapter.Length > 46) adapter = adapter.Substring(0, 46) + "…";
                    d.NetAdapter = adapter;
                    foreach (UnicastIPAddressInformation ua in best.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            d.NetIp = ua.Address.ToString();
                            break;
                        }
                    }
                    byte[] mac = best.GetPhysicalAddress().GetAddressBytes();
                    if (mac != null && mac.Length > 0)
                    {
                        string[] hex = new string[mac.Length];
                        for (int i = 0; i < mac.Length; i++) hex[i] = mac[i].ToString("X2");
                        d.NetMac = string.Join(":", hex);
                    }
                    if (best.Speed > 0)
                        d.NetSpeed = (best.Speed / 1000000.0).ToString("0", CultureInfo.InvariantCulture) + " Мбит/с";
                }
            }
            catch { }

            return d;
        }

        public static GpuSample QueryNvidiaSample()
        {
            GpuSample s = new GpuSample();
            try
            {
                string exe = FindNvidiaSmi();
                if (exe == null) return s;
                int code;
                string outp = ProcessRunner.Run(exe,
                    "--query-gpu=utilization.gpu,memory.used,memory.total,temperature.gpu --format=csv,noheader,nounits", 1500, out code);
                if (string.IsNullOrEmpty(outp) || code != 0) return s;
                string line = outp.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0];
                string[] p = line.Split(',');
                if (p.Length < 4) return s;
                int util, used, total;
                double temp;
                if (!int.TryParse(p[0].Trim(), out util)) return s;
                int.TryParse(p[1].Trim(), out used);
                int.TryParse(p[2].Trim(), out total);
                double.TryParse(p[3].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out temp);
                s.Ok = true;
                s.Util = util;
                s.MemUsedMb = used;
                s.MemTotalMb = total;
                s.Temp = temp;
            }
            catch { }
            return s;
        }

        public static double? TryGetCpuTemperature()
        {
            try
            {
                ManagementScope scope = new ManagementScope(@"root\WMI");
                scope.Connect();
                ObjectQuery q = new ObjectQuery("SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
                ManagementObjectSearcher s = new ManagementObjectSearcher(scope, q);
                double best = -1;
                foreach (ManagementObject o in s.Get())
                {
                    try
                    {
                        int raw = Int(o, "CurrentTemperature");
                        if (raw <= 0) continue;
                        double c = raw / 10.0 - 273.15;
                        if (c >= 10 && c <= 115 && c > best) best = c;
                    }
                    catch { }
                }
                if (best > 0) return best;
            }
            catch { }
            return null;
        }
    }

    public static class ProcessRunner
    {
        public static string Run(string fileName, string arguments, int timeoutMs, out int exitCode)
        {
            exitCode = -1;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = fileName;
                psi.Arguments = arguments;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                try { psi.StandardOutputEncoding = System.Text.Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); } catch { }
                Process p = new Process();
                p.StartInfo = psi;
                p.Start();
                string output = p.StandardOutput.ReadToEnd();
                string err = p.StandardError.ReadToEnd();
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    return output;
                }
                exitCode = p.ExitCode;
                p.Dispose();
                return output;
            }
            catch
            {
                return null;
            }
        }
    }
}

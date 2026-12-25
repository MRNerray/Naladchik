using System;
using System.Collections.Generic;

namespace Naladchik
{
    public class HardwareData
    {
        public string CpuName = "н/д";
        public int CpuCores;
        public int CpuThreads;
        public int CpuMaxMhz;
        public string CpuSocket = "";
        public int CpuL3Kb;
        public string CpuVendor = "";
        public string GpuNames = "н/д";
        public string GpuMemoryText = "";
        public string GpuDriver = "";
        public bool HasNvidiaSmi;
        public string NvidiaName = "";
        public long NvidiaVramMb;
        public ulong RamTotalBytes;
        public List<RamModule> RamModules = new List<RamModule>();
        public string BoardManufacturer = "";
        public string BoardProduct = "";
        public string BiosManufacturer = "";
        public string BiosVersion = "";
        public string BiosDate = "";
        public List<DiskInfoItem> Disks = new List<DiskInfoItem>();
        public string OsCaption = "";
        public string OsVersion = "";
        public string OsBuild = "";
        public string OsArch = "";
        public string MachineName = "";
        public string UserName = "";
        public string NetAdapter = "";
        public string NetIp = "";
        public string NetMac = "";
        public string NetSpeed = "";
        public string NvidiaSmiPath = "";
    }

    public class RamModule
    {
        public string Slot = "";
        public string Capacity = "";
        public string Speed = "";
        public string Maker = "";
    }

    public class DiskInfoItem
    {
        public string Model = "";
        public string Size = "";
        public string Type = "";
        public string Bus = "";
    }

    public class ProcRow
    {
        public int Pid;
        public string Name = "";
        public double MemoryMb;
        public double Cpu;
        public string Status = "";
        public bool IsProtected;
        public long StartTicks;
        public bool IsSuspended;
    }

    public class CandidateRow
    {
        public int Pid;
        public string Name = "";
        public double MemoryMb;
        public long StartTicks;
        public bool HasWindow;
    }

    public class GpuSample
    {
        public bool Ok;
        public int Util;
        public int MemUsedMb;
        public int MemTotalMb;
        public double Temp;
    }

    public class MemoryInfo
    {
        public ulong Total;
        public ulong Avail;
        public double UsedPercent;
        public double TotalGb { get { return Total / 1073741824.0; } }
        public double AvailGb { get { return Avail / 1073741824.0; } }
        public double UsedGb { get { return (Total - Avail) / 1073741824.0; } }
    }

    public class TrimResult
    {
        public double FreedMb;
        public int Processes;
        public double AvailAfterMb;
    }

    public class PowerPlanInfo
    {
        public string Guid = "";
        public string Name = "";
    }
}

using System;

namespace Naladchik
{
    public class SystemMonitor
    {
        private ulong prevIdle;
        private ulong prevKernel;
        private ulong prevUser;
        private bool hasPrev;

        public double CpuPercent()
        {
            try
            {
                Native.FILETIME idle, kernel, user;
                if (!Native.GetSystemTimes(out idle, out kernel, out user))
                    return 0;
                ulong i = idle.ToUlong();
                ulong k = kernel.ToUlong();
                ulong u = user.ToUlong();
                if (!hasPrev)
                {
                    prevIdle = i; prevKernel = k; prevUser = u; hasPrev = true;
                    return 0;
                }
                ulong dIdle = i - prevIdle;
                ulong dKernel = k - prevKernel;
                ulong dUser = u - prevUser;
                prevIdle = i; prevKernel = k; prevUser = u;
                ulong total = dKernel + dUser;
                if (total == 0) return 0;
                double busy = (double)(total - dIdle) * 100.0 / total;
                if (busy < 0) busy = 0;
                if (busy > 100) busy = 100;
                return busy;
            }
            catch
            {
                return 0;
            }
        }

        public MemoryInfo GetMemory()
        {
            MemoryInfo info = new MemoryInfo();
            try
            {
                Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX();
                m.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
                if (Native.GlobalMemoryStatusEx(ref m))
                {
                    info.Total = m.ullTotalPhys;
                    info.Avail = m.ullAvailPhys;
                    if (info.Total > 0)
                        info.UsedPercent = (info.Total - info.Avail) * 100.0 / info.Total;
                }
            }
            catch { }
            return info;
        }
    }
}

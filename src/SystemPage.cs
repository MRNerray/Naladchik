using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Naladchik
{
    public class SystemPage : UserControl
    {
        private ProcessManager pm;
        private SystemMonitor monitor = new SystemMonitor();
        private Timer timer;
        private MetricCard[] metrics = new MetricCard[4];
        private List<InfoCard> infos = new List<InfoCard>();
        private Label compHeader;
        private HardwareData hw;
        private bool loading;
        private bool gpuBusy;
        private bool tempBusy;
        private int tick;
        private double? cpuTemp;
        private double gpuTemp = -1;
        private string cpuShort = "";
        private string gpuShort = "";
        private bool started;

        public SystemPage(ProcessManager pm)
        {
            this.pm = pm;
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            AutoScroll = true;
            DoubleBuffered = true;
            Font = Theme.F9;

            string[] titles = new string[] { "Процессор", "Память", "Видеокарта", "Температура" };
            Color[] colors = new Color[] { Theme.Accent, Theme.Purple, Theme.Orange, Theme.Pink };
            for (int i = 0; i < 4; i++)
            {
                MetricCard mc = new MetricCard();
                mc.SetTitle(titles[i]);
                mc.AccentColor = colors[i];
                mc.SetText("—", "загрузка...");
                Controls.Add(mc);
                metrics[i] = mc;
            }

            compHeader = new Label();
            compHeader.AutoSize = true;
            compHeader.Text = "Комплектующие";
            compHeader.Font = Theme.F13B;
            compHeader.ForeColor = Theme.Text;
            compHeader.BackColor = Theme.Bg;
            Controls.Add(compHeader);

            string[] infoTitles = new string[] { "Процессор", "Видеокарта", "Оперативная память", "Материнская плата и BIOS", "Накопители", "Сеть", "Операционная система" };
            Color[] infoColors = new Color[] { Theme.Accent, Theme.Orange, Theme.Purple, Theme.Green, Theme.Accent, Theme.Green, Theme.Purple };
            for (int i = 0; i < infoTitles.Length; i++)
            {
                InfoCard card = new InfoCard();
                List<InfoRow> rows = new List<InfoRow>();
                rows.Add(new InfoRow("Состояние", "Сбор данных…"));
                card.SetData(infoTitles[i], infoColors[i], rows);
                card.Width = 400;
                Controls.Add(card);
                infos.Add(card);
            }

            Resize += delegate { LayoutAll(); };

            timer = new Timer();
            timer.Interval = 1000;
            timer.Tick += OnTick;
        }

        public void OnShown()
        {
            if (!started)
            {
                started = true;
                LoadHardware();
            }
            timer.Start();
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(Handle); });
        }

        public void OnHidden()
        {
            if (timer != null) timer.Stop();
        }

        public void Shutdown()
        {
            if (timer != null) timer.Stop();
        }

        private void BeginInvokeSafe(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); } catch { }
        }

        private void LoadHardware()
        {
            if (loading) return;
            loading = true;
            Task.Run(delegate
            {
                HardwareData d = null;
                try { d = HardwareInfo.Collect(); } catch { }
                GpuSample gs = new GpuSample();
                try { gs = HardwareInfo.QueryNvidiaSample(); } catch { }
                double? temp = null;
                try { temp = HardwareInfo.TryGetCpuTemperature(); } catch { }
                BeginInvokeSafe(delegate
                {
                    loading = false;
                    ApplyHardware(d);
                    ApplyGpu(gs);
                    cpuTemp = temp;
                    UpdateTempCard();
                    LayoutAll();
                    BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(Handle); });
                });
            });
        }

        private static string OrDash(string s)
        {
            return string.IsNullOrEmpty(s) ? "н/д" : s;
        }

        private void ApplyHardware(HardwareData d)
        {
            if (d == null) return;
            hw = d;
            cpuShort = HardwareInfo.ShortCpuName(d.CpuName);
            gpuShort = d.HasNvidiaSmi ? HardwareInfo.ShortGpuName(d.NvidiaName) : HardwareInfo.ShortGpuName(d.GpuNames);

            metrics[0].SetText("0%", cpuShort + " · " + d.CpuCores + " яд. / " + d.CpuThreads + " пот.");
            metrics[1].SetText("0%", "Всего " + Theme.FormatGb(d.RamTotalBytes));
            if (d.HasNvidiaSmi)
                metrics[2].SetText("—", gpuShort);
            else
                metrics[2].SetText("н/д", gpuShort != "" ? gpuShort : "NVIDIA не найдена");

            // CPU
            List<InfoRow> cpuRows = new List<InfoRow>();
            cpuRows.Add(new InfoRow("Модель", OrDash(d.CpuName)));
            cpuRows.Add(new InfoRow("Ядра / потоки", d.CpuCores + " / " + d.CpuThreads));
            cpuRows.Add(new InfoRow("Базовая частота", d.CpuMaxMhz > 0 ? (d.CpuMaxMhz / 1000.0).ToString("0.00") + " ГГц" : "н/д"));
            cpuRows.Add(new InfoRow("Сокет", OrDash(d.CpuSocket)));
            cpuRows.Add(new InfoRow("Кэш L3", d.CpuL3Kb > 0 ? (d.CpuL3Kb / 1024) + " МБ" : "н/д"));
            cpuRows.Add(new InfoRow("Производитель", OrDash(d.CpuVendor)));
            infos[0].SetData("Процессор", Theme.Accent, cpuRows);

            // GPU
            List<InfoRow> gpuRows = new List<InfoRow>();
            gpuRows.Add(new InfoRow("Модель", OrDash(d.GpuNames)));
            gpuRows.Add(new InfoRow("Видеопамять", OrDash(d.GpuMemoryText)));
            gpuRows.Add(new InfoRow("Драйвер", OrDash(d.GpuDriver)));
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            gpuRows.Add(new InfoRow("Экран", scr.Width + " × " + scr.Height));
            infos[1].SetData("Видеокарта", Theme.Orange, gpuRows);

            // RAM
            List<InfoRow> ramRows = new List<InfoRow>();
            ramRows.Add(new InfoRow("Всего", Theme.FormatGb(d.RamTotalBytes)));
            if (d.RamModules.Count == 0)
            {
                ramRows.Add(new InfoRow("Модули", "нет данных"));
            }
            else
            {
                for (int i = 0; i < d.RamModules.Count; i++)
                {
                    RamModule m = d.RamModules[i];
                    string val = m.Capacity;
                    if (m.Speed != "") val += " · " + m.Speed;
                    if (m.Maker != "") val += " · " + m.Maker;
                    ramRows.Add(new InfoRow("Модуль " + (i + 1), val));
                }
            }
            infos[2].SetData("Оперативная память", Theme.Purple, ramRows);

            // Board / BIOS
            List<InfoRow> boardRows = new List<InfoRow>();
            string board = (d.BoardManufacturer + " " + d.BoardProduct).Trim();
            boardRows.Add(new InfoRow("Плата", OrDash(board)));
            string bios = d.BiosVersion;
            if (d.BiosDate != "") bios = (bios + " · " + d.BiosDate).Trim(' ', '·');
            boardRows.Add(new InfoRow("BIOS", OrDash(bios)));
            boardRows.Add(new InfoRow("Производитель BIOS", OrDash(d.BiosManufacturer)));
            infos[3].SetData("Материнская плата и BIOS", Theme.Green, boardRows);

            // Disks
            List<InfoRow> diskRows = new List<InfoRow>();
            if (d.Disks.Count == 0)
            {
                diskRows.Add(new InfoRow("Накопители", "не найдены"));
            }
            else
            {
                for (int i = 0; i < d.Disks.Count; i++)
                {
                    DiskInfoItem dk = d.Disks[i];
                    string val = dk.Model + " · " + dk.Size;
                    if (dk.Type != "") val += " · " + dk.Type;
                    if (dk.Bus != "") val += " " + dk.Bus;
                    diskRows.Add(new InfoRow("Диск " + (i + 1), val));
                }
            }
            infos[4].SetData("Накопители", Theme.Accent, diskRows);

            // Network
            List<InfoRow> netRows = new List<InfoRow>();
            netRows.Add(new InfoRow("Адаптер", OrDash(d.NetAdapter)));
            netRows.Add(new InfoRow("IP-адрес", OrDash(d.NetIp)));
            netRows.Add(new InfoRow("MAC-адрес", OrDash(d.NetMac)));
            netRows.Add(new InfoRow("Скорость", OrDash(d.NetSpeed)));
            infos[5].SetData("Сеть", Theme.Green, netRows);

            // OS
            List<InfoRow> osRows = new List<InfoRow>();
            osRows.Add(new InfoRow("Система", OrDash(d.OsCaption)));
            osRows.Add(new InfoRow("Версия", (d.OsVersion + " (сборка " + d.OsBuild + ")").Trim()));
            osRows.Add(new InfoRow("Архитектура", OrDash(d.OsArch)));
            osRows.Add(new InfoRow("Компьютер", OrDash(d.MachineName)));
            osRows.Add(new InfoRow("Пользователь", OrDash(d.UserName)));
            infos[6].SetData("Операционная система", Theme.Purple, osRows);

            LayoutAll();
        }

        private void ApplyGpu(GpuSample s)
        {
            if (s.Ok)
            {
                gpuTemp = s.Temp;
                metrics[2].Push(s.Util);
                string sub = gpuShort + " · " + s.Temp.ToString("0") + "°C";
                metrics[2].SetText(s.Util + "%", sub);
                UpdateTempCard();
            }
            else if (hw != null && !hw.HasNvidiaSmi)
            {
                metrics[2].SetText("н/д", gpuShort != "" ? gpuShort : "NVIDIA не найдена");
            }
        }

        private void UpdateTempCard()
        {
            bool hasCpu = cpuTemp.HasValue;
            bool hasGpuT = gpuTemp >= 0;
            if (hasCpu || hasGpuT)
            {
                double main = hasCpu ? cpuTemp.Value : gpuTemp;
                string sub = "";
                if (hasCpu) sub += "CPU " + cpuTemp.Value.ToString("0") + "°C";
                if (hasGpuT)
                {
                    if (sub != "") sub += "  ·  ";
                    sub += "GPU " + gpuTemp.ToString("0") + "°C";
                }
                metrics[3].Push((float)main);
                metrics[3].SetText(main.ToString("0") + "°C", sub);
            }
            else
            {
                metrics[3].SetText("н/д", "Датчики недоступны");
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!Visible) return;
            tick++;

            double cpu = monitor.CpuPercent();
            metrics[0].Push((float)cpu);
            string cpuSub = cpuShort != "" ? cpuShort + " · " + (hw != null ? hw.CpuCores + " яд. / " + hw.CpuThreads + " пот." : "") : "загрузка...";
            metrics[0].SetText(cpu.ToString("0") + "%", cpuSub);

            MemoryInfo mem = monitor.GetMemory();
            metrics[1].Push((float)mem.UsedPercent);
            metrics[1].SetText(mem.UsedPercent.ToString("0") + "%", mem.UsedGb.ToString("0.0") + " / " + mem.TotalGb.ToString("0.0") + " ГБ");

            if (hw != null && hw.HasNvidiaSmi && tick % 2 == 0 && !gpuBusy)
            {
                gpuBusy = true;
                Task.Run(delegate
                {
                    GpuSample s = new GpuSample();
                    try { s = HardwareInfo.QueryNvidiaSample(); } catch { }
                    BeginInvokeSafe(delegate
                    {
                        gpuBusy = false;
                        ApplyGpu(s);
                    });
                });
            }

            if (hw != null && tick % 5 == 0 && !tempBusy)
            {
                tempBusy = true;
                Task.Run(delegate
                {
                    double? t = null;
                    try { t = HardwareInfo.TryGetCpuTemperature(); } catch { }
                    BeginInvokeSafe(delegate
                    {
                        tempBusy = false;
                        cpuTemp = t;
                        UpdateTempCard();
                    });
                });
            }
        }

        private void LayoutAll()
        {
            int W = ClientSize.Width;
            if (W < 200) return;
            int left = 24;
            int top = 6;
            int gap = 14;
            int avail = W - left * 2;

            int cols = avail >= 760 ? 4 : 2;
            int rows = cols == 4 ? 1 : 2;
            int cw = (avail - gap * (cols - 1)) / cols;
            int ch = 148;
            if (cw < 120) return;

            for (int i = 0; i < 4; i++)
            {
                int col = i % cols;
                int row = i / cols;
                metrics[i].Bounds = new Rectangle(left + col * (cw + gap), top + row * (ch + gap), cw, ch);
            }
            int metricsBottom = top + rows * ch + (rows - 1) * gap;

            compHeader.Location = new Point(left + 2, metricsBottom + 22);
            int y = metricsBottom + 22 + compHeader.Height + 12;

            int infoCols = avail >= 840 ? 2 : 1;
            int iw = (avail - gap * (infoCols - 1)) / infoCols;
            if (iw < 200) iw = avail;
            int dy = y;
            for (int rowStart = 0; rowStart < infos.Count; rowStart += infoCols)
            {
                int rowH = 0;
                for (int c = 0; c < infoCols; c++)
                {
                    int idx = rowStart + c;
                    if (idx >= infos.Count) break;
                    InfoCard card = infos[idx];
                    card.Bounds = new Rectangle(left + c * (iw + gap), dy, iw, card.Height);
                    if (card.Height > rowH) rowH = card.Height;
                }
                dy += rowH + gap;
            }

            AutoScrollMinSize = new Size(0, dy + 24);
        }
    }
}

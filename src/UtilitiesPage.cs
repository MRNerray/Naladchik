using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Naladchik
{
    public class UtilitiesPage : UserControl
    {
        private Label hintLabel;
        private Label secClean;
        private Label secNet;
        private Label secReport;
        private Label secTools;
        private ActionRow tempRow;
        private ActionRow binRow;
        private ActionRow thumbRow;
        private ActionRow shadersRow;
        private ActionRow dnsRow;
        private ActionRow pingRow;
        private ActionRow reportRow;
        private ActionRow appsRow;
        private ActionRow benchRow;
        private Panel toolsPanel;
        private List<AccentButton> toolButtons = new List<AccentButton>();
        private bool busyTemp;
        private bool busyBin;
        private bool busyPing;
        private bool busyReport;
        private bool busyThumb;
        private bool busyShaders;
        private bool busyApps;
        private bool busyBench;

        private static readonly string[] ToolNames = new string[]
        {
            "Диспетчер задач", "Диспетчер устройств", "Службы", "Электропитание",
            "Конфигурация системы", "Просмотр событий", "Редактор реестра", "Панель управления",
            "Обновления Windows", "Брандмауэр", "Сведения о системе", "DirectX",
            "Установленные программы", "Сетевые подключения", "Управление компьютером", "Перезапустить Проводник"
        };

        private static readonly string[] ToolTargets = new string[]
        {
            "taskmgr.exe", "devmgmt.msc", "services.msc", "powercfg.cpl",
            "msconfig.exe", "eventvwr.msc", "regedit.exe", "control.exe",
            "ms-settings:windowsupdate", "wf.msc", "msinfo32.exe", "dxdiag.exe",
            "appwiz.cpl", "ncpa.cpl", "compmgmt.msc", "!explorer"
        };

        public UtilitiesPage()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            AutoScroll = true;
            DoubleBuffered = true;
            Font = Theme.F9;

            hintLabel = new Label();
            hintLabel.AutoSize = false;
            hintLabel.Font = Theme.F9;
            hintLabel.ForeColor = Theme.Muted;
            hintLabel.BackColor = Theme.Bg;
            hintLabel.AutoEllipsis = true;
            hintLabel.Text = "Очистка временных файлов и корзины необратима и выполняется после подтверждения.";
            Controls.Add(hintLabel);

            secClean = MakeSection("Очистка");
            tempRow = new ActionRow("Временные файлы", "Сейчас: вычисляется…", "Очистить", 120);
            tempRow.Button.Click += delegate { OnCleanTemp(); };
            binRow = new ActionRow("Корзина", "Сейчас: вычисляется…", "Очистить", 120);
            binRow.Button.Click += delegate { OnCleanBin(); };
            thumbRow = new ActionRow("Кэш миниатюр и значков", "Сейчас: вычисляется…", "Очистить", 120);
            thumbRow.Button.Click += delegate { OnCleanThumbs(); };
            shadersRow = new ActionRow("Кэш шейдеров (DirectX / NVIDIA)", "Сейчас: вычисляется…", "Очистить", 120);
            shadersRow.Button.Click += delegate { OnCleanShaders(); };
            dnsRow = new ActionRow("DNS-кэш", "Сбросить кэш DNS-имён (ipconfig /flushdns).", "Сбросить", 120);
            dnsRow.Button.Click += delegate { OnFlushDns(); };

            secNet = MakeSection("Сеть");
            pingRow = new ActionRow("Проверка задержки", "Пинг 1.1.1.1 и 8.8.8.8 — средняя задержка и потери.", "Проверить", 120);
            pingRow.Button.Click += delegate { OnPing(); };

            secReport = MakeSection("Отчёт");
            reportRow = new ActionRow("Отчёт о системе", "Сохранить характеристики ПК и комплектующих в текстовый файл на рабочий стол.", "Сохранить", 130);
            reportRow.Button.Click += delegate { OnReport(); };
            appsRow = new ActionRow("Список программ", "Сохранить перечень установленных программ в текстовый файл на рабочий стол.", "Сохранить", 130);
            appsRow.Button.Click += delegate { OnSaveApps(); };
            benchRow = new ActionRow("Тест процессора", "Короткий тест скорости процессора на всех потоках (~1 секунда).", "Запустить", 120);
            benchRow.Button.Click += delegate { OnBenchmark(); };

            Controls.Add(tempRow);
            Controls.Add(binRow);
            Controls.Add(thumbRow);
            Controls.Add(shadersRow);
            Controls.Add(dnsRow);
            Controls.Add(pingRow);
            Controls.Add(reportRow);
            Controls.Add(appsRow);
            Controls.Add(benchRow);

            secTools = MakeSection("Системные утилиты");

            toolsPanel = new Panel();
            toolsPanel.BackColor = Theme.Bg;
            for (int i = 0; i < ToolNames.Length; i++)
            {
                AccentButton b = new AccentButton();
                b.Text = ToolNames[i];
                b.Height = 38;
                b.BackColor = Theme.Bg;
                b.SetColors(Theme.CardAlt, Color.FromArgb(42, 42, 42), Theme.Text, Theme.Bg);
                b.Tag = ToolTargets[i];
                b.Click += OnToolClick;
                toolsPanel.Controls.Add(b);
                toolButtons.Add(b);
            }
            Controls.Add(toolsPanel);

            Resize += delegate { LayoutAll(); };
        }

        private Label MakeSection(string text)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = text;
            l.Font = Theme.F13B;
            l.ForeColor = Theme.Text;
            l.BackColor = Theme.Bg;
            Controls.Add(l);
            return l;
        }

        private void BeginInvokeSafe(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); } catch { }
        }

        public void OnShown()
        {
            UpdateStorageInfo();
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(Handle); });
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("0.0") + " ГБ";
            if (bytes >= 1048576L) return (bytes / 1048576.0).ToString("0") + " МБ";
            if (bytes >= 1024L) return (bytes / 1024.0).ToString("0") + " КБ";
            return bytes + " Б";
        }

        private void UpdateStorageInfo()
        {
            Task.Run(delegate
            {
                int files = 0;
                long tempBytes = 0;
                try { tempBytes = UtilityActions.GetTempSize(out files); } catch { }
                BinInfo bin = new BinInfo();
                try { bin = UtilityActions.GetRecycleBinInfo(); } catch { }
                int thumbFiles = 0;
                long thumbBytes = 0;
                try { thumbBytes = UtilityActions.GetThumbCacheSize(out thumbFiles); } catch { }
                int shaderFiles = 0;
                long shaderBytes = 0;
                try { shaderBytes = UtilityActions.GetShaderCacheSize(out shaderFiles); } catch { }
                BeginInvokeSafe(delegate
                {
                    tempRow.SetDescription(tempBytes > 0
                        ? "Сейчас: " + FormatBytes(tempBytes) + " · файлов: " + files
                        : "Папка временных файлов пуста.");
                    if (bin.Ok)
                    {
                        binRow.SetDescription(bin.Items > 0
                            ? "Сейчас: " + FormatBytes(bin.SizeBytes) + " · объектов: " + bin.Items
                            : "Корзина пуста.");
                    }
                    else
                    {
                        binRow.SetDescription("Очистить корзину текущего пользователя.");
                    }
                    thumbRow.SetDescription(thumbBytes > 0
                        ? "Сейчас: " + FormatBytes(thumbBytes) + " · файлов: " + thumbFiles + ". Очистка перезапустит Проводник."
                        : "Кэш пуст. Очистка перезапустит Проводник.");
                    shadersRow.SetDescription(shaderBytes > 0
                        ? "Сейчас: " + FormatBytes(shaderBytes) + " · файлов: " + shaderFiles + ". Кэш пересоздастся автоматически."
                        : "Кэш шейдеров пуст.");
                });
            });
        }

        private void OnCleanTemp()
        {
            if (busyTemp) return;
            DialogResult dr = MessageBox.Show(this,
                "Очистить временные файлы? Будут удалены файлы из папки TEMP текущего пользователя. Файлы, занятые программами, останутся.",
                "Очистка временных файлов", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            busyTemp = true;
            tempRow.Button.Enabled = false;
            tempRow.Button.Text = "Очистка…";
            Task.Run(delegate
            {
                TempCleanResult res = null;
                try { res = UtilityActions.CleanTemp(); } catch { }
                BeginInvokeSafe(delegate
                {
                    busyTemp = false;
                    tempRow.Button.Enabled = true;
                    tempRow.Button.Text = "Очистить";
                    if (res != null)
                    {
                        MessageBox.Show(this,
                            "Удалено файлов: " + res.DeletedFiles + "\nОсвобождено: " + FormatBytes(res.FreedBytes),
                            "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show(this, "Не удалось выполнить очистку.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    UpdateStorageInfo();
                });
            });
        }

        private void OnCleanBin()
        {
            if (busyBin) return;
            DialogResult dr = MessageBox.Show(this,
                "Очистить корзину? Файлы в корзине будут удалены безвозвратно.",
                "Очистка корзины", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            busyBin = true;
            binRow.Button.Enabled = false;
            binRow.Button.Text = "Очистка…";
            Task.Run(delegate
            {
                string err = "";
                bool ok = false;
                try { ok = UtilityActions.EmptyRecycleBin(out err); } catch (Exception ex) { err = ex.Message; }
                BeginInvokeSafe(delegate
                {
                    busyBin = false;
                    binRow.Button.Enabled = true;
                    binRow.Button.Text = "Очистить";
                    if (ok) MessageBox.Show(this, "Корзина очищена.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    else MessageBox.Show(this, err, "Не удалось очистить корзину", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    UpdateStorageInfo();
                });
            });
        }

        private void OnCleanThumbs()
        {
            if (busyThumb) return;
            DialogResult dr = MessageBox.Show(this,
                "Очистить кэш миниатюр и значков? Проводник будет перезапущен, открытые окна папок закроются.",
                "Кэш миниатюр", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            busyThumb = true;
            thumbRow.Button.Enabled = false;
            thumbRow.Button.Text = "Очистка…";
            Task.Run(delegate
            {
                TempCleanResult res = null;
                try { res = UtilityActions.CleanThumbCache(); } catch { }
                BeginInvokeSafe(delegate
                {
                    busyThumb = false;
                    thumbRow.Button.Enabled = true;
                    thumbRow.Button.Text = "Очистить";
                    if (res != null)
                        MessageBox.Show(this, "Удалено файлов: " + res.DeletedFiles + "\nОсвобождено: " + FormatBytes(res.FreedBytes),
                            "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    else
                        MessageBox.Show(this, "Не удалось выполнить очистку.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    UpdateStorageInfo();
                });
            });
        }

        private void OnCleanShaders()
        {
            if (busyShaders) return;
            DialogResult dr = MessageBox.Show(this,
                "Очистить кэш шейдеров? Он нужен для игр и будет создан заново при следующем запуске.",
                "Кэш шейдеров", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            busyShaders = true;
            shadersRow.Button.Enabled = false;
            shadersRow.Button.Text = "Очистка…";
            Task.Run(delegate
            {
                TempCleanResult res = null;
                try { res = UtilityActions.CleanShaderCache(); } catch { }
                BeginInvokeSafe(delegate
                {
                    busyShaders = false;
                    shadersRow.Button.Enabled = true;
                    shadersRow.Button.Text = "Очистить";
                    if (res != null)
                        MessageBox.Show(this, "Удалено файлов: " + res.DeletedFiles + "\nОсвобождено: " + FormatBytes(res.FreedBytes),
                            "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    else
                        MessageBox.Show(this, "Не удалось выполнить очистку.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    UpdateStorageInfo();
                });
            });
        }

        private void OnSaveApps()
        {
            if (busyApps) return;
            busyApps = true;
            appsRow.Button.Enabled = false;
            appsRow.Button.Text = "Сохранение…";
            Task.Run(delegate
            {
                string path = "";
                string err = "";
                try { path = UtilityActions.SaveInstalledAppsList(); } catch (Exception ex) { err = ex.Message; }
                BeginInvokeSafe(delegate
                {
                    busyApps = false;
                    appsRow.Button.Enabled = true;
                    appsRow.Button.Text = "Сохранить";
                    if (err.Length == 0 && path.Length > 0)
                        MessageBox.Show(this, "Список сохранён:\n" + path, "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    else
                        MessageBox.Show(this, err.Length > 0 ? err : "Не удалось сохранить список.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                });
            });
        }

        private void OnBenchmark()
        {
            if (busyBench) return;
            busyBench = true;
            benchRow.Button.Enabled = false;
            benchRow.Button.Text = "Выполняется…";
            benchRow.SetDescription("Тест процессора на всех потоках…");
            Task.Run(delegate
            {
                string result = "";
                try { result = UtilityActions.CpuBenchmark(); } catch (Exception ex) { result = "Ошибка: " + ex.Message; }
                BeginInvokeSafe(delegate
                {
                    busyBench = false;
                    benchRow.Button.Enabled = true;
                    benchRow.Button.Text = "Запустить";
                    benchRow.SetDescription(result);
                });
            });
        }

        private void OnFlushDns()
        {
            string err = "";
            bool ok = false;
            try { ok = UtilityActions.FlushDns(out err); } catch (Exception ex) { err = ex.Message; }
            dnsRow.SetDescription(ok ? "Готово: DNS-кэш сброшен." : "Ошибка: " + err);
        }

        private void OnPing()
        {
            if (busyPing) return;
            busyPing = true;
            pingRow.Button.Enabled = false;
            pingRow.Button.Text = "Проверка…";
            pingRow.SetDescription("Идёт проверка задержки…");
            Task.Run(delegate
            {
                string result = "";
                try { result = UtilityActions.PingSummary(); } catch (Exception ex) { result = "Ошибка: " + ex.Message; }
                BeginInvokeSafe(delegate
                {
                    busyPing = false;
                    pingRow.Button.Enabled = true;
                    pingRow.Button.Text = "Проверить";
                    pingRow.SetDescription(result);
                });
            });
        }

        private void OnReport()
        {
            if (busyReport) return;
            busyReport = true;
            reportRow.Button.Enabled = false;
            reportRow.Button.Text = "Сохранение…";
            Task.Run(delegate
            {
                string path = "";
                string err = "";
                try { path = UtilityActions.SaveReport(); } catch (Exception ex) { err = ex.Message; }
                BeginInvokeSafe(delegate
                {
                    busyReport = false;
                    reportRow.Button.Enabled = true;
                    reportRow.Button.Text = "Сохранить";
                    if (err.Length == 0 && path.Length > 0)
                        MessageBox.Show(this, "Отчёт сохранён:\n" + path, "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    else
                        MessageBox.Show(this, err.Length > 0 ? err : "Не удалось сохранить отчёт.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                });
            });
        }

        private void OnToolClick(object sender, EventArgs e)
        {
            AccentButton b = sender as AccentButton;
            if (b == null) return;
            string target = b.Tag as string;
            if (string.IsNullOrEmpty(target)) return;
            if (target == "!explorer") { RestartExplorer(); return; }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = target;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось открыть: " + ex.Message, "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RestartExplorer()
        {
            DialogResult dr = MessageBox.Show(this,
                "Перезапустить Проводник? Открытые окна папок закроются. Это также применит твики меню и расширений файлов.",
                "Перезапуск Проводника", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dr != DialogResult.Yes) return;
            Cursor = Cursors.WaitCursor;
            try
            {
                foreach (Process p in Process.GetProcessesByName("explorer"))
                {
                    try { p.Kill(); } catch { }
                    finally { p.Dispose(); }
                }
                System.Threading.Thread.Sleep(1500);
                if (Process.GetProcessesByName("explorer").Length == 0)
                    Process.Start("explorer.exe");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось перезапустить Проводник: " + ex.Message, "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            Cursor = Cursors.Default;
        }

        private int LayoutSection(Label l, int left, int y)
        {
            l.Location = new Point(left, y);
            return y + l.Height + 6;
        }

        private void LayoutAll()
        {
            int w = ClientSize.Width;
            if (w < 300) return;
            int left = 24;
            int contentW = w - left * 2;
            int y = 6;
            hintLabel.SetBounds(left, y, contentW, 20);
            y += 24;

            y = LayoutSection(secClean, left, y);
            tempRow.SetBounds(left, y, contentW, 64); y += 64;
            binRow.SetBounds(left, y, contentW, 64); y += 64;
            thumbRow.SetBounds(left, y, contentW, 64); y += 64;
            shadersRow.SetBounds(left, y, contentW, 64); y += 64;
            dnsRow.SetBounds(left, y, contentW, 64); y += 64;
            y += 14;

            y = LayoutSection(secNet, left, y);
            pingRow.SetBounds(left, y, contentW, 64); y += 64;
            y += 14;

            y = LayoutSection(secReport, left, y);
            reportRow.SetBounds(left, y, contentW, 64); y += 64;
            appsRow.SetBounds(left, y, contentW, 64); y += 64;
            benchRow.SetBounds(left, y, contentW, 64); y += 64;
            y += 14;

            y = LayoutSection(secTools, left, y);
            int cols = contentW >= 760 ? 4 : 3;
            int gap = 10;
            int bw = (contentW - gap * (cols - 1)) / cols;
            int rows = (toolButtons.Count + cols - 1) / cols;
            int bh = 38;
            for (int i = 0; i < toolButtons.Count; i++)
            {
                int c = i % cols;
                int r = i / cols;
                toolButtons[i].SetBounds(c * (bw + gap), r * (bh + gap), bw, bh);
            }
            int toolsH = rows * bh + (rows - 1) * gap;
            toolsPanel.SetBounds(left, y, contentW, toolsH);
            y += toolsH + 10;
            AutoScrollMinSize = new Size(0, y + 20);
        }
    }
}

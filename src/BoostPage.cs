using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Naladchik
{
    public class BoostPage : UserControl
    {
        private ProcessManager pm;
        private AppSettings settings;

        private Card topCard;
        private BoostButton boostBtn;
        private Label statusTitle;
        private Label statusSub;
        private Label statsLabel;
        private Label descLabel;

        private Panel optionsPanel;
        private ToggleSwitch powerToggle;
        private ToggleSwitch trimToggle;
        private AccentButton trimBtn;
        private Label trimResult;

        private Panel candHeader;
        private Label candTitle;
        private AccentButton refreshBtn;
        private AccentButton selectAllBtn;
        private AccentButton clearAllBtn;

        private DataGridView grid;

        private bool active;
        private bool trimBusy;
        private int pausedCount;
        private string savedPlanGuid = "";
        private bool planChanged;
        private string currentPlanName = "";
        private List<CandidateRow> candidates;
        private bool firstShow = true;

        public event EventHandler BoostStateChanged;

        public bool IsActive
        {
            get { return active; }
        }

        public BoostPage(ProcessManager pm, AppSettings settings)
        {
            this.pm = pm;
            this.settings = settings;
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            Padding = new Padding(24, 4, 24, 18);
            DoubleBuffered = true;
            Font = Theme.F9;

            // ----- Top card -----
            topCard = new Card();
            topCard.Dock = DockStyle.Top;
            topCard.Height = 232;
            topCard.Radius = 2;
            topCard.FillColor = Theme.Card;
            topCard.BackColor = Theme.Bg;

            boostBtn = new BoostButton();
            boostBtn.BackColor = Theme.Card;
            boostBtn.Location = new Point(30, 22);
            boostBtn.Size = new Size(188, 188);
            boostBtn.Click += delegate { ToggleBoost(); };
            topCard.Controls.Add(boostBtn);

            statusTitle = new Label();
            statusTitle.AutoSize = true;
            statusTitle.Font = Theme.F24B;
            statusTitle.ForeColor = Theme.Text;
            statusTitle.BackColor = Theme.Card;
            statusTitle.Text = "Турбо-режим выключен";
            statusTitle.Location = new Point(250, 30);
            topCard.Controls.Add(statusTitle);

            statusSub = new Label();
            statusSub.Font = Theme.F10;
            statusSub.ForeColor = Theme.Muted;
            statusSub.BackColor = Theme.Card;
            statusSub.Text = "Приостановите лишние фоновые процессы и освободите ресурсы перед игрой или работой.";
            statusSub.Location = new Point(252, 84);
            statusSub.Size = new Size(560, 24);
            topCard.Controls.Add(statusSub);

            statsLabel = new Label();
            statsLabel.Font = Theme.F95;
            statsLabel.ForeColor = Theme.Text;
            statsLabel.BackColor = Theme.Card;
            statsLabel.Text = "План питания: —";
            statsLabel.Location = new Point(252, 116);
            statsLabel.Size = new Size(560, 24);
            topCard.Controls.Add(statsLabel);

            descLabel = new Label();
            descLabel.Font = Theme.F9;
            descLabel.ForeColor = Theme.Muted;
            descLabel.BackColor = Theme.Card;
            descLabel.Text = "Приостановка обратима: при выключении турбо-режима процессы продолжат работу. Системные и критичные процессы не затрагиваются.";
            descLabel.Location = new Point(252, 152);
            descLabel.Size = new Size(560, 56);
            topCard.Controls.Add(descLabel);

            topCard.Resize += delegate { LayoutTopCard(); };

            // ----- Options -----
            optionsPanel = new Panel();
            optionsPanel.Dock = DockStyle.Top;
            optionsPanel.Height = 84;
            optionsPanel.BackColor = Theme.Bg;

            powerToggle = new ToggleSwitch();
            powerToggle.BackColor = Theme.Bg;
            powerToggle.LabelText = "Переключать план питания на «Максимальная производительность»";
            powerToggle.Location = new Point(4, 8);
            powerToggle.Checked = settings.BoostPowerPlan;
            powerToggle.CheckedChanged += delegate
            {
                settings.BoostPowerPlan = powerToggle.Checked;
                SettingsStore.Save(settings);
            };
            optionsPanel.Controls.Add(powerToggle);

            trimToggle = new ToggleSwitch();
            trimToggle.BackColor = Theme.Bg;
            trimToggle.LabelText = "Очищать ОЗУ при включении турбо-режима";
            trimToggle.Location = new Point(4, 44);
            trimToggle.Checked = settings.BoostTrim;
            trimToggle.CheckedChanged += delegate
            {
                settings.BoostTrim = trimToggle.Checked;
                SettingsStore.Save(settings);
            };
            optionsPanel.Controls.Add(trimToggle);

            trimBtn = CreateButton("Очистить ОЗУ", 136, Theme.CardAlt, Color.FromArgb(42, 42, 42), Theme.Text, Theme.Bg);
            trimBtn.Height = 30;
            trimBtn.Location = new Point(320, 42);
            trimBtn.Click += delegate { StartTrim(); };
            optionsPanel.Controls.Add(trimBtn);

            trimResult = new Label();
            trimResult.AutoSize = true;
            trimResult.Font = Theme.F9;
            trimResult.ForeColor = Theme.Muted;
            trimResult.BackColor = Theme.Bg;
            trimResult.Text = "";
            trimResult.Location = new Point(470, 49);
            optionsPanel.Controls.Add(trimResult);

            optionsPanel.Resize += delegate { LayoutOptions(); };

            // ----- Candidates header -----
            candHeader = new Panel();
            candHeader.Dock = DockStyle.Top;
            candHeader.Height = 40;
            candHeader.BackColor = Theme.Bg;

            candTitle = new Label();
            candTitle.AutoSize = true;
            candTitle.Font = Theme.F13B;
            candTitle.ForeColor = Theme.Text;
            candTitle.BackColor = Theme.Bg;
            candTitle.Text = "Фоновые процессы для паузы";
            candTitle.Location = new Point(2, 6);
            candHeader.Controls.Add(candTitle);

            refreshBtn = CreateButton("Обновить список", 150, Theme.CardAlt, Color.FromArgb(42, 42, 42), Theme.Text, Theme.Bg);
            refreshBtn.Height = 30;
            refreshBtn.Location = new Point(300, 2);
            refreshBtn.Click += delegate { RefreshCandidates(); };
            candHeader.Controls.Add(refreshBtn);

            clearAllBtn = CreateButton("Снять все", 104, Theme.CardAlt, Color.FromArgb(42, 42, 42), Theme.Text, Theme.Bg);
            clearAllBtn.Height = 30;
            clearAllBtn.Click += delegate
            {
                if (active) return;
                foreach (DataGridViewRow row in grid.Rows) row.Cells[0].Value = false;
            };
            candHeader.Controls.Add(clearAllBtn);

            selectAllBtn = CreateButton("Отметить все", 120, Theme.CardAlt, Color.FromArgb(42, 42, 42), Theme.Text, Theme.Bg);
            selectAllBtn.Height = 30;
            selectAllBtn.Click += delegate
            {
                if (active) return;
                foreach (DataGridViewRow row in grid.Rows) row.Cells[0].Value = true;
            };
            candHeader.Controls.Add(selectAllBtn);

            candHeader.Resize += delegate
            {
                int right = candHeader.Width - 4;
                refreshBtn.Location = new Point(right - refreshBtn.Width, 2);
                clearAllBtn.Location = new Point(refreshBtn.Left - clearAllBtn.Width - 6, 2);
                selectAllBtn.Location = new Point(clearAllBtn.Left - selectAllBtn.Width - 6, 2);
            };

            // ----- Grid -----
            grid = Ui.MakeGrid();
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = false;

            DataGridViewCheckBoxColumn colCheck = new DataGridViewCheckBoxColumn();
            colCheck.HeaderText = "";
            colCheck.Name = "colCheck";
            colCheck.Width = 42;
            colCheck.ReadOnly = false;
            colCheck.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colName = new DataGridViewTextBoxColumn();
            colName.HeaderText = "Процесс";
            colName.Name = "colName";
            colName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colName.MinimumWidth = 160;
            colName.ReadOnly = true;
            colName.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colPid = new DataGridViewTextBoxColumn();
            colPid.HeaderText = "PID";
            colPid.Name = "colPid";
            colPid.Width = 80;
            colPid.ReadOnly = true;
            colPid.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colMem = new DataGridViewTextBoxColumn();
            colMem.HeaderText = "Память, МБ";
            colMem.Name = "colMem";
            colMem.Width = 120;
            colMem.ReadOnly = true;
            colMem.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colMem.SortMode = DataGridViewColumnSortMode.NotSortable;

            grid.Columns.AddRange(new DataGridViewColumn[] { colCheck, colName, colPid, colMem });
            grid.EditMode = DataGridViewEditMode.EditProgrammatically;
            grid.CellPainting += OnGridCellPainting;
            grid.CellClick += OnGridCellClick;

            Controls.Add(grid);
            Controls.Add(candHeader);
            Controls.Add(optionsPanel);
            Controls.Add(topCard);
        }

        private void OnGridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0 || e.Graphics == null) return;
            e.PaintBackground(e.ClipBounds, true);

            bool chk = false;
            try { chk = e.Value != null && Convert.ToBoolean(e.Value); } catch { }
            bool editable = !grid.ReadOnly && grid.Enabled;

            int size = 15;
            int x = e.CellBounds.X + (e.CellBounds.Width - size) / 2;
            int y = e.CellBounds.Y + (e.CellBounds.Height - size) / 2;
            Rectangle box = new Rectangle(x, y, size, size);

            Graphics g = e.Graphics;
            System.Drawing.Drawing2D.SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if (chk)
            {
                Color fill = editable ? Theme.Accent : Theme.Blend(Theme.Accent, Theme.Card, 0.5);
                Theme.FillRoundRect(g, box, 1, fill);
                using (Pen p = new Pen(Theme.Bg, 1.9f))
                {
                    p.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                    p.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    p.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(x + 3f, y + 8f),
                        new PointF(x + 6.3f, y + 11.3f),
                        new PointF(x + 12f, y + 4.6f)
                    });
                }
            }
            else
            {
                using (SolidBrush b = new SolidBrush(Theme.Bg))
                    g.FillRectangle(b, box);
                using (Pen p = new Pen(editable ? Theme.Muted : Theme.Border, 1f))
                    g.DrawRectangle(p, box.X, box.Y, box.Width - 1, box.Height - 1);
            }
            g.SmoothingMode = old;
            e.Handled = true;
        }

        private void OnGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0) return;
            if (active || grid.ReadOnly) return;
            DataGridViewRow row = grid.Rows[e.RowIndex];
            bool chk = row.Cells[0].Value != null && Convert.ToBoolean(row.Cells[0].Value);
            row.Cells[0].Value = !chk;
        }

        private static AccentButton CreateButton(string text, int width, Color fill, Color hover, Color fore, Color surface)
        {
            AccentButton b = new AccentButton();
            b.Text = text;
            b.Width = width;
            b.Height = 34;
            b.SetColors(fill, hover, fore, surface);
            return b;
        }

        private void LayoutTopCard()
        {
            int w = topCard.Width;
            if (w < 100) return;
            int textW = w - 280;
            if (textW < 200) textW = 200;
            statusSub.Width = textW;
            statsLabel.Width = textW;
            descLabel.Width = textW;
            // статус может быть длинным — переносим при необходимости
            statusTitle.MaximumSize = new Size(textW, 0);
        }

        private void LayoutOptions()
        {
            trimBtn.Location = new Point(trimToggle.Right + 16, 41);
            trimResult.Location = new Point(trimBtn.Right + 12, 49);
        }

        private void BeginInvokeSafe(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); } catch { }
        }

        private void UpdateCurrentPlan()
        {
            PowerPlanInfo p = null;
            try { p = PowerPlanManager.GetActivePlan(); } catch { }
            if (p != null && p.Name != "") currentPlanName = p.Name;
            else if (p != null) currentPlanName = p.Guid;
            else currentPlanName = "неизвестно";
        }

        public void OnShown()
        {
            UpdateCurrentPlan();
            if (!active && firstShow)
            {
                firstShow = false;
                RefreshCandidates();
            }
            UpdateUi();
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(Handle); });
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(grid.Handle); });
        }

        private void RefreshCandidates()
        {
            if (active) return;
            List<CandidateRow> list = new List<CandidateRow>();
            try { list = pm.GetBoostCandidates(); } catch { }
            candidates = list;
            grid.ReadOnly = false;
            grid.Rows.Clear();
            int withWindow = 0;
            foreach (CandidateRow c in list)
            {
                bool check = !c.HasWindow;
                if (c.HasWindow) withWindow++;
                int idx = grid.Rows.Add(check, c.Name, c.Pid, c.MemoryMb.ToString("N0"));
                grid.Rows[idx].Tag = c;
                if (c.HasWindow) grid.Rows[idx].Cells[1].Style.ForeColor = Theme.Muted;
            }
            grid.ReadOnly = false;
            candTitle.Text = list.Count > 0
                ? "Фоновые процессы для паузы (" + list.Count + ")"
                : "Фоновые процессы для паузы (0) — ничего не найдено";
            descLabel.Text = withWindow > 0
                ? "Приостановка обратима: при выключении турбо-режима процессы продолжат работу. Системные процессы не затрагиваются. Процессы с открытыми окнами (серые) по умолчанию не отмечены."
                : "Приостановка обратима: при выключении турбо-режима процессы продолжат работу. Системные и критичные процессы не затрагиваются.";
        }

        public void ToggleBoost()
        {
            if (active) DisableBoost();
            else EnableBoost();
        }

        private void EnableBoost()
        {
            if (active) return;
            List<CandidateRow> selected = new List<CandidateRow>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                object v = row.Cells[0].Value;
                bool chk = v != null && Convert.ToBoolean(v);
                CandidateRow c = row.Tag as CandidateRow;
                if (chk && c != null) selected.Add(c);
            }
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Отметьте хотя бы один процесс в списке (или нажмите «Обновить список»).", "Турбо-режим", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Cursor = Cursors.WaitCursor;
            int ok = 0;
            foreach (CandidateRow c in selected)
            {
                if (pm.Suspend(c.Pid, c.Name, c.StartTicks, true)) ok++;
            }

            planChanged = false;
            if (settings.BoostPowerPlan)
            {
                PowerPlanInfo cur = null;
                try { cur = PowerPlanManager.GetActivePlan(); } catch { }
                savedPlanGuid = cur != null ? cur.Guid : "";
                if (cur != null && !PowerPlanManager.IsHighPerformance(cur))
                {
                    bool set = false;
                    try
                    {
                        set = PowerPlanManager.SetActive(PowerPlanManager.UltimateGuid);
                        if (!set) set = PowerPlanManager.SetActive(PowerPlanManager.HighPerformanceGuid);
                    }
                    catch { }
                    planChanged = set;
                }
            }

            if (ok == 0 && !planChanged)
            {
                pm.ResumeAll(true);
                Cursor = Cursors.Default;
                UpdateCurrentPlan();
                UpdateUi();
                MessageBox.Show(this, "Не удалось приостановить выбранные процессы. Запустите «Наладчик» от имени администратора.", "Турбо-режим", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            active = true;
            pausedCount = ok;
            pm.IsBoostActive = true;
            UpdateCurrentPlan();
            UpdateUi();
            RefreshActiveList();
            Cursor = Cursors.Default;
            RaiseBoostChanged();

            if (settings.BoostTrim) StartTrim();
        }

        private void DisableBoost()
        {
            if (!active) return;
            Cursor = Cursors.WaitCursor;
            try { pm.ResumeAll(true); } catch { }
            if (planChanged && savedPlanGuid != "")
            {
                try { PowerPlanManager.SetActive(savedPlanGuid); } catch { }
            }
            planChanged = false;
            savedPlanGuid = "";
            active = false;
            pausedCount = 0;
            pm.IsBoostActive = false;
            UpdateCurrentPlan();
            UpdateUi();
            RefreshCandidates();
            Cursor = Cursors.Default;
            RaiseBoostChanged();
        }

        public void ToggleBoostFromHotkey()
        {
            BeginInvokeSafe(delegate
            {
                if (!active)
                {
                    if (candidates == null || grid.Rows.Count == 0) RefreshCandidates();
                    ToggleBoost();
                }
                else
                {
                    DisableBoost();
                }
            });
        }

        private void RefreshActiveList()
        {
            if (!active) return;
            List<SuspendedInfo> list = pm.GetSuspended(true);
            grid.ReadOnly = true;
            grid.Rows.Clear();
            foreach (SuspendedInfo info in list)
            {
                double mem = 0;
                try
                {
                    Process p = Process.GetProcessById(info.Pid);
                    mem = p.WorkingSet64 / 1048576.0;
                    p.Dispose();
                }
                catch { }
                int idx = grid.Rows.Add(true, info.Name, info.Pid, mem.ToString("N0"));
                grid.Rows[idx].Tag = null;
            }
            grid.ReadOnly = true;
        }

        private void UpdateUi()
        {
            if (boostBtn == null) return;
            boostBtn.Active = active;

            statusTitle.Text = active ? "Турбо-режим включён" : "Турбо-режим выключен";
            statusTitle.ForeColor = active ? Theme.Accent : Theme.Text;
            statusSub.Text = active
                ? "Фоновые процессы приостановлены — ресурсы отданы игре или работе."
                : "Приостановите лишние фоновые процессы и освободите ресурсы перед игрой или работой.";
            if (active)
            {
                string plan = planChanged ? "Максимальная производительность" : currentPlanName;
                statsLabel.Text = "На паузе: " + pausedCount + " проц.   ·   План питания: " + plan;
            }
            else
            {
                statsLabel.Text = "План питания: " + currentPlanName;
            }

            powerToggle.Enabled = !active;
            trimToggle.Enabled = !active;
            refreshBtn.Enabled = !active;
            selectAllBtn.Enabled = !active;
            clearAllBtn.Enabled = !active;
            grid.ReadOnly = active;
            trimBtn.Enabled = !trimBusy && !active;
            if (!active)
            {
                if (candidates != null)
                {
                    candTitle.Text = candidates.Count > 0
                        ? "Фоновые процессы для паузы (" + candidates.Count + ")"
                        : "Фоновые процессы для паузы (0) — ничего не найдено";
                }
            }
            else
            {
                candTitle.Text = "Приостановленные процессы (" + pausedCount + ")";
            }
        }

        private void StartTrim()
        {
            if (trimBusy) return;
            trimBusy = true;
            trimBtn.Enabled = false;
            trimResult.Text = "Очистка ОЗУ…";
            Task.Run(delegate
            {
                TrimResult r = null;
                try { r = pm.TrimWorkingSets(); } catch { }
                BeginInvokeSafe(delegate
                {
                    trimBusy = false;
                    trimBtn.Enabled = !active;
                    if (r != null)
                        trimResult.Text = string.Format("Освобождено {0:0} МБ · свободно {1:0.0} ГБ", r.FreedMb, r.AvailAfterMb / 1024.0);
                    else
                        trimResult.Text = "Не удалось выполнить очистку";
                });
            });
        }

        private void RaiseBoostChanged()
        {
            if (BoostStateChanged != null) BoostStateChanged(this, EventArgs.Empty);
        }

        public void Shutdown()
        {
            if (active)
            {
                try
                {
                    pm.ResumeAll(true);
                    if (planChanged && savedPlanGuid != "")
                        PowerPlanManager.SetActive(savedPlanGuid);
                }
                catch { }
                active = false;
                planChanged = false;
                pm.IsBoostActive = false;
            }
        }
    }
}

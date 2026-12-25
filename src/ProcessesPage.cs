using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Naladchik
{
    public class ProcessesPage : UserControl
    {
        private ProcessManager pm;
        private Panel toolbar;
        private Card searchHost;
        private PlaceholderTextBox searchBox;
        private AccentButton sortBtn;
        private AccentButton suspendBtn;
        private AccentButton resumeBtn;
        private AccentButton killBtn;
        private DataGridView grid;
        private Timer timer;
        private List<ProcRow> snapshot = new List<ProcRow>();
        private bool busy;
        private bool pending;
        private int sortMode;
        private bool started;

        public ProcessesPage(ProcessManager pm)
        {
            this.pm = pm;
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            Padding = new Padding(24, 4, 24, 18);
            DoubleBuffered = true;
            Font = Theme.F9;

            toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 50;
            toolbar.BackColor = Theme.Bg;

            searchHost = new Card();
            searchHost.Radius = 2;
            searchHost.FillColor = Theme.Card;
            searchHost.Size = new Size(230, 34);
            searchHost.Location = new Point(0, 8);
            toolbar.Controls.Add(searchHost);

            searchBox = new PlaceholderTextBox();
            searchBox.Placeholder = "Поиск по имени или PID";
            searchBox.Location = new Point(12, 8);
            searchBox.Width = 206;
            searchBox.TextChanged += delegate { RebuildGrid(); };
            searchHost.Controls.Add(searchBox);

            Color btnHover = Color.FromArgb(42, 42, 42);
            sortBtn = CreateButton("Сортировка: память", 174, Theme.CardAlt, btnHover, Theme.Text, Theme.Bg);
            sortBtn.Location = new Point(242, 8);
            sortBtn.Click += delegate
            {
                sortMode = (sortMode + 1) % 3;
                UpdateSortText();
                RebuildGrid();
            };
            toolbar.Controls.Add(sortBtn);

            suspendBtn = CreateButton("Приостановить", 126, Theme.CardAlt, btnHover, Theme.Text, Theme.Bg);
            suspendBtn.Click += delegate { OnSuspendClick(); };
            toolbar.Controls.Add(suspendBtn);

            resumeBtn = CreateButton("Возобновить", 112, Theme.CardAlt, btnHover, Theme.Text, Theme.Bg);
            resumeBtn.Click += delegate { OnResumeClick(); };
            toolbar.Controls.Add(resumeBtn);

            killBtn = CreateButton("Завершить", 94, Theme.CardAlt, Color.FromArgb(46, 30, 30), Theme.Red, Theme.Bg);
            killBtn.BorderColor = Color.FromArgb(96, 52, 52);
            killBtn.Click += delegate { OnKillClick(); };
            toolbar.Controls.Add(killBtn);

            toolbar.Resize += delegate { LayoutToolbar(); };

            grid = Ui.MakeGrid();
            grid.Dock = DockStyle.Fill;

            DataGridViewTextBoxColumn colName = new DataGridViewTextBoxColumn();
            colName.HeaderText = "Процесс";
            colName.Name = "colName";
            colName.Width = 250;
            colName.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colPid = new DataGridViewTextBoxColumn();
            colPid.HeaderText = "PID";
            colPid.Name = "colPid";
            colPid.Width = 80;
            colPid.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colMem = new DataGridViewTextBoxColumn();
            colMem.HeaderText = "Память, МБ";
            colMem.Name = "colMem";
            colMem.Width = 110;
            colMem.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colMem.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colCpu = new DataGridViewTextBoxColumn();
            colCpu.HeaderText = "CPU, %";
            colCpu.Name = "colCpu";
            colCpu.Width = 80;
            colCpu.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colCpu.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colStatus = new DataGridViewTextBoxColumn();
            colStatus.HeaderText = "Статус";
            colStatus.Name = "colStatus";
            colStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colStatus.MinimumWidth = 140;
            colStatus.SortMode = DataGridViewColumnSortMode.NotSortable;

            grid.Columns.AddRange(new DataGridViewColumn[] { colName, colPid, colMem, colCpu, colStatus });

            Controls.Add(grid);
            Controls.Add(toolbar);

            timer = new Timer();
            timer.Interval = 2000;
            timer.Tick += delegate { RequestRefresh(); };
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

        private void LayoutToolbar()
        {
            int right = toolbar.Width - 4;
            killBtn.Location = new Point(right - killBtn.Width, 8);
            resumeBtn.Location = new Point(killBtn.Left - resumeBtn.Width - 8, 8);
            suspendBtn.Location = new Point(resumeBtn.Left - suspendBtn.Width - 8, 8);
        }

        private void UpdateSortText()
        {
            if (sortMode == 0) sortBtn.Text = "Сортировка: память";
            else if (sortMode == 1) sortBtn.Text = "Сортировка: CPU";
            else sortBtn.Text = "Сортировка: имя";
        }

        public void OnShown()
        {
            if (!started) started = true;
            RequestRefresh();
            timer.Start();
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(Handle); });
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(grid.Handle); });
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

        private void RequestRefresh()
        {
            if (busy)
            {
                pending = true;
                return;
            }
            busy = true;
            Task.Run(delegate
            {
                List<ProcRow> rows = null;
                try { rows = pm.GetSnapshot(); } catch { }
                BeginInvokeSafe(delegate
                {
                    busy = false;
                    if (rows != null) snapshot = rows;
                    RebuildGrid();
                    if (pending)
                    {
                        pending = false;
                        RequestRefresh();
                    }
                });
            });
        }

        private int GetSelectedPid()
        {
            if (grid.SelectedRows.Count > 0)
            {
                ProcRow r = grid.SelectedRows[0].Tag as ProcRow;
                if (r != null) return r.Pid;
            }
            return 0;
        }

        private ProcRow GetSelectedRow()
        {
            if (grid.SelectedRows.Count > 0)
                return grid.SelectedRows[0].Tag as ProcRow;
            return null;
        }

        private void RebuildGrid()
        {
            if (IsDisposed) return;
            int selPid = GetSelectedPid();
            int firstRow = -1;
            try { firstRow = grid.FirstDisplayedScrollingRowIndex; } catch { }

            string filter = searchBox.RealText.Trim();
            List<ProcRow> list = new List<ProcRow>();
            foreach (ProcRow r in snapshot)
            {
                if (filter.Length > 0)
                {
                    bool ok = r.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                        || r.Pid.ToString().IndexOf(filter, StringComparison.Ordinal) >= 0;
                    if (!ok) continue;
                }
                list.Add(r);
            }

            list.Sort(delegate (ProcRow a, ProcRow b)
            {
                if (sortMode == 1)
                {
                    int c = b.Cpu.CompareTo(a.Cpu);
                    if (c != 0) return c;
                    return b.MemoryMb.CompareTo(a.MemoryMb);
                }
                if (sortMode == 2)
                {
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                }
                return b.MemoryMb.CompareTo(a.MemoryMb);
            });

            grid.SuspendLayout();
            grid.Rows.Clear();
            foreach (ProcRow r in list)
            {
                string status = r.Status;
                if (status == "Приостановлен" || status == "Пауза (турбо)") { }
                int idx = grid.Rows.Add(r.Name, r.Pid, r.MemoryMb.ToString("N0"), r.Cpu.ToString("0.0"), status);
                DataGridViewRow row = grid.Rows[idx];
                row.Tag = r;
                if (r.IsSuspended)
                    row.Cells[4].Style.ForeColor = Theme.Accent;
                else if (r.IsProtected)
                    row.Cells[4].Style.ForeColor = Theme.Muted;
            }
            grid.ResumeLayout();

            if (selPid != 0)
            {
                foreach (DataGridViewRow row in grid.Rows)
                {
                    ProcRow r = row.Tag as ProcRow;
                    if (r != null && r.Pid == selPid)
                    {
                        row.Selected = true;
                        break;
                    }
                }
            }
            if (firstRow >= 0 && firstRow < grid.Rows.Count)
            {
                try { grid.FirstDisplayedScrollingRowIndex = firstRow; } catch { }
            }
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(grid.Handle); });
        }

        private void OnSuspendClick()
        {
            ProcRow r = GetSelectedRow();
            if (r == null)
            {
                MessageBox.Show(this, "Выберите процесс в списке.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (r.IsProtected)
            {
                MessageBox.Show(this, "Процесс «" + r.Name + "» защищён: это системный или критичный процесс, его нельзя приостанавливать.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (r.IsSuspended)
            {
                MessageBox.Show(this, "Процесс уже приостановлен.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            bool ok = pm.Suspend(r.Pid, r.Name, r.StartTicks, false);
            if (ok)
            {
                r.IsSuspended = true;
                r.Status = "Приостановлен";
                RebuildGrid();
            }
            else
            {
                MessageBox.Show(this, "Не удалось приостановить процесс. Возможно, он запущен от имени администратора — перезапустите «Наладчик» с правами администратора.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnResumeClick()
        {
            ProcRow r = GetSelectedRow();
            if (r == null)
            {
                MessageBox.Show(this, "Выберите процесс в списке.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!r.IsSuspended)
            {
                MessageBox.Show(this, "Процесс не был приостановлен из «Наладчика».", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            bool ok = pm.Resume(r.Pid, false);
            r.IsSuspended = false;
            r.Status = r.IsProtected ? "Защищён" : "";
            RebuildGrid();
            if (!ok)
            {
                MessageBox.Show(this, "Не удалось возобновить процесс (возможно, он уже завершён).", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnKillClick()
        {
            ProcRow r = GetSelectedRow();
            if (r == null)
            {
                MessageBox.Show(this, "Выберите процесс в списке.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (r.IsProtected)
            {
                MessageBox.Show(this, "Процесс «" + r.Name + "» защищён: завершение системных и критичных процессов запрещено.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult dr = MessageBox.Show(this,
                "Завершить процесс «" + r.Name + "» (PID " + r.Pid + ")?\n\nНесохранённые данные процесса будут потеряны.",
                "Наладчик", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            try
            {
                Process p = Process.GetProcessById(r.Pid);
                p.Kill();
                p.Dispose();
                pm.Forget(r.Pid);
                snapshot.Remove(r);
                RebuildGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось завершить процесс: " + ex.Message, "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}

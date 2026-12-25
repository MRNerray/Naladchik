using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Naladchik
{
    public class StartupPage : UserControl
    {
        private Panel toolbar;
        private Label hintLabel;
        private AccentButton addBtn;
        private AccentButton disableBtn;
        private AccentButton enableBtn;
        private AccentButton refreshBtn;
        private DataGridView grid;
        private List<StartupItem> items = new List<StartupItem>();

        public StartupPage()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            Padding = new Padding(24, 4, 24, 18);
            DoubleBuffered = true;
            Font = Theme.F9;

            toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 50;
            toolbar.BackColor = Theme.Bg;

            hintLabel = new Label();
            hintLabel.AutoSize = true;
            hintLabel.Font = Theme.F9;
            hintLabel.ForeColor = Theme.Muted;
            hintLabel.BackColor = Theme.Bg;
            hintLabel.Text = "Программы, запускаемые при входе в Windows";
            hintLabel.Location = new Point(2, 16);
            toolbar.Controls.Add(hintLabel);

            Color btnHover = Color.FromArgb(42, 42, 42);
            refreshBtn = MakeButton("Обновить", 100, btnHover);
            refreshBtn.Click += delegate { Reload(); };
            toolbar.Controls.Add(refreshBtn);

            enableBtn = MakeButton("Включить", 100, btnHover);
            enableBtn.Click += delegate { EnableSelected(); };
            toolbar.Controls.Add(enableBtn);

            disableBtn = MakeButton("Отключить", 110, btnHover);
            disableBtn.Click += delegate { DisableSelected(); };
            toolbar.Controls.Add(disableBtn);

            addBtn = MakeButton("Добавить…", 110, btnHover);
            addBtn.Click += delegate { AddProgram(); };
            toolbar.Controls.Add(addBtn);

            toolbar.Resize += delegate { LayoutToolbar(); };

            grid = Ui.MakeGrid();
            grid.Dock = DockStyle.Fill;

            DataGridViewTextBoxColumn colName = new DataGridViewTextBoxColumn();
            colName.HeaderText = "Программа";
            colName.Name = "colName";
            colName.Width = 230;
            colName.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colCmd = new DataGridViewTextBoxColumn();
            colCmd.HeaderText = "Команда";
            colCmd.Name = "colCmd";
            colCmd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colCmd.MinimumWidth = 200;
            colCmd.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colSrc = new DataGridViewTextBoxColumn();
            colSrc.HeaderText = "Источник";
            colSrc.Name = "colSrc";
            colSrc.Width = 190;
            colSrc.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewTextBoxColumn colState = new DataGridViewTextBoxColumn();
            colState.HeaderText = "Состояние";
            colState.Name = "colState";
            colState.Width = 110;
            colState.SortMode = DataGridViewColumnSortMode.NotSortable;

            grid.Columns.AddRange(new DataGridViewColumn[] { colName, colCmd, colSrc, colState });

            Controls.Add(grid);
            Controls.Add(toolbar);
        }

        private static AccentButton MakeButton(string text, int width, Color hover)
        {
            AccentButton b = new AccentButton();
            b.Text = text;
            b.Width = width;
            b.Height = 34;
            b.SetColors(Theme.CardAlt, hover, Theme.Text, Theme.Bg);
            return b;
        }

        private void LayoutToolbar()
        {
            int right = toolbar.Width - 4;
            refreshBtn.Location = new Point(right - refreshBtn.Width, 8);
            enableBtn.Location = new Point(refreshBtn.Left - enableBtn.Width - 8, 8);
            disableBtn.Location = new Point(enableBtn.Left - disableBtn.Width - 8, 8);
            addBtn.Location = new Point(disableBtn.Left - addBtn.Width - 8, 8);
        }

        private void BeginInvokeSafe(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); } catch { }
        }

        public void OnShown()
        {
            Reload();
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(Handle); });
        }

        private StartupItem GetSelected()
        {
            if (grid.SelectedRows.Count > 0)
                return grid.SelectedRows[0].Tag as StartupItem;
            return null;
        }

        private void Reload()
        {
            StartupItem cur = GetSelected();
            string selKey = cur != null ? cur.Location + "|" + cur.Name : "";
            List<StartupItem> list = new List<StartupItem>();
            try { list = StartupManager.GetAll(); } catch { }
            items = list;
            grid.Rows.Clear();
            foreach (StartupItem it in list)
            {
                int idx = grid.Rows.Add(it.Name, it.Command, it.Source, it.Enabled ? "Включено" : "Отключено");
                DataGridViewRow row = grid.Rows[idx];
                row.Tag = it;
                if (!it.Enabled)
                {
                    row.Cells[0].Style.ForeColor = Theme.Muted;
                    row.Cells[1].Style.ForeColor = Theme.Muted;
                    row.Cells[3].Style.ForeColor = Theme.Muted;
                }
            }
            if (selKey != "")
            {
                foreach (DataGridViewRow row in grid.Rows)
                {
                    StartupItem it = row.Tag as StartupItem;
                    if (it != null && (it.Location + "|" + it.Name) == selKey)
                    {
                        row.Selected = true;
                        break;
                    }
                }
            }
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(grid.Handle); });
        }

        private void DisableSelected()
        {
            StartupItem it = GetSelected();
            if (it == null)
            {
                MessageBox.Show(this, "Выберите запись в списке.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!it.Enabled)
            {
                MessageBox.Show(this, "Эта запись уже отключена.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string err;
            if (!StartupManager.Disable(it, out err))
            {
                MessageBox.Show(this, err, "Не удалось отключить", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Reload();
        }

        private void EnableSelected()
        {
            StartupItem it = GetSelected();
            if (it == null)
            {
                MessageBox.Show(this, "Выберите запись в списке.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (it.Enabled)
            {
                MessageBox.Show(this, "Эта запись уже включена.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string err;
            if (!StartupManager.Enable(it, out err))
            {
                MessageBox.Show(this, err, "Не удалось включить", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Reload();
        }

        private void AddProgram()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Выберите программу для добавления в автозагрузку";
                dlg.Filter = "Программы (*.exe)|*.exe|Все файлы (*.*)|*.*";
                dlg.CheckFileExists = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string err;
                if (!StartupManager.Add(dlg.FileName, out err))
                {
                    MessageBox.Show(this, err, "Не удалось добавить", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Reload();
            }
        }
    }
}

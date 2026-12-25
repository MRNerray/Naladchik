using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Naladchik
{
    public class SettingsPage : UserControl
    {
        private MainForm main;
        private ProcessManager pm;
        private AppSettings settings;

        private Label descLabel;
        private Card exclHost;
        private TextBox exclBox;
        private AccentButton saveBtn;
        private Label saveState;

        private ToggleSwitch hotkeyToggle;
        private Label hotkeyHint;

        private Label adminLabel;
        private AccentButton restartBtn;

        private Label aboutLabel;
        private bool shownOnce;

        public SettingsPage(MainForm main, ProcessManager pm, AppSettings settings)
        {
            this.main = main;
            this.pm = pm;
            this.settings = settings;
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            AutoScroll = true;
            DoubleBuffered = true;
            Font = Theme.F9;

            // --- Exclusions ---
            Label exclTitle = MakeTitle("Исключения турбо-режима", 4);
            Controls.Add(exclTitle);

            descLabel = new Label();
            descLabel.AutoSize = true;
            descLabel.Font = Theme.F9;
            descLabel.ForeColor = Theme.Muted;
            descLabel.BackColor = Theme.Bg;
            descLabel.Text = "Процессы с этими именами никогда не приостанавливаются и не затрагиваются очисткой ОЗУ. По одному имени на строку, регистр не важен.";
            descLabel.Location = new Point(0, 36);
            descLabel.MaximumSize = new Size(800, 0);
            Controls.Add(descLabel);

            exclHost = new Card();
            exclHost.Radius = 2;
            exclHost.FillColor = Theme.Card;
            exclHost.BackColor = Theme.Bg;
            exclHost.Location = new Point(0, 76);
            exclHost.Size = new Size(800, 190);
            Controls.Add(exclHost);

            exclBox = new TextBox();
            exclBox.Multiline = true;
            exclBox.BorderStyle = BorderStyle.None;
            exclBox.BackColor = Theme.Card;
            exclBox.ForeColor = Theme.Text;
            exclBox.Font = Theme.F9;
            exclBox.ScrollBars = ScrollBars.Vertical;
            exclBox.AcceptsReturn = true;
            exclBox.Location = new Point(12, 10);
            exclBox.Size = new Size(776, 170);
            exclBox.TextChanged += delegate { if (shownOnce) { saveState.Text = ""; } };
            exclHost.Controls.Add(exclBox);

            saveBtn = CreateButton("Сохранить исключения", 210, Theme.Accent, Theme.AccentDark, Theme.Bg, Theme.Bg);
            saveBtn.BorderColor = Theme.Accent;
            saveBtn.Location = new Point(0, 278);
            saveBtn.Click += delegate { SaveExclusions(); };
            Controls.Add(saveBtn);

            saveState = new Label();
            saveState.AutoSize = true;
            saveState.Font = Theme.F9B;
            saveState.ForeColor = Theme.Green;
            saveState.BackColor = Theme.Bg;
            saveState.Text = "";
            saveState.Location = new Point(204, 287);
            Controls.Add(saveState);

            // --- Hotkey ---
            Label hkTitle = MakeTitle("Горячая клавиша", 334);
            Controls.Add(hkTitle);

            hotkeyToggle = new ToggleSwitch();
            hotkeyToggle.BackColor = Theme.Bg;
            hotkeyToggle.LabelText = "Ctrl + Alt + T — включать и выключать турбо-режим";
            hotkeyToggle.Location = new Point(2, 368);
            hotkeyToggle.Checked = settings.Hotkey;
            hotkeyToggle.CheckedChanged += delegate
            {
                settings.Hotkey = hotkeyToggle.Checked;
                SettingsStore.Save(settings);
                main.UpdateHotkey();
                UpdateHotkeyHint();
            };
            Controls.Add(hotkeyToggle);

            hotkeyHint = new Label();
            hotkeyHint.AutoSize = true;
            hotkeyHint.Font = Theme.F85;
            hotkeyHint.ForeColor = Theme.Muted;
            hotkeyHint.BackColor = Theme.Bg;
            hotkeyHint.Text = "";
            hotkeyHint.Location = new Point(2, 402);
            Controls.Add(hotkeyHint);

            // --- Admin ---
            Label admTitle = MakeTitle("Права администратора", 444);
            Controls.Add(admTitle);

            adminLabel = new Label();
            adminLabel.AutoSize = true;
            adminLabel.Font = Theme.F9;
            adminLabel.ForeColor = Theme.Muted;
            adminLabel.BackColor = Theme.Bg;
            adminLabel.Text = "";
            adminLabel.Location = new Point(0, 478);
            adminLabel.MaximumSize = new Size(800, 0);
            Controls.Add(adminLabel);

            restartBtn = CreateButton("Перезапустить от имени администратора", 320, Theme.CardAlt, Color.FromArgb(42, 42, 42), Theme.Text, Theme.Bg);
            restartBtn.Location = new Point(0, 530);
            restartBtn.Click += delegate { RestartAsAdmin(); };
            Controls.Add(restartBtn);

            // --- About ---
            Label abTitle = MakeTitle("О программе", 584);
            Controls.Add(abTitle);

            aboutLabel = new Label();
            aboutLabel.AutoSize = true;
            aboutLabel.Font = Theme.F9;
            aboutLabel.ForeColor = Theme.Muted;
            aboutLabel.BackColor = Theme.Bg;
            aboutLabel.Text = "Наладчик 1.0 — помощник по компьютеру: настраивает и улучшает систему.\n" +
                "• Система: комплектующие, живой мониторинг процессора, памяти, видеокарты и температуры.\n" +
                "• Процессы: приостановка, возобновление, завершение; турбо-режим — пауза фоновых процессов (Ctrl + Alt + T).\n" +
                "• Твики Windows: игры (Game Mode, Game DVR, HAGS, Power Throttling, квант времени, SysMain), Проводник, панель задач, тёмная тема, питание, конфиденциальность.\n" +
                "• Автозагрузка: отключение, включение и добавление программ.\n" +
                "• Утилиты: очистка временных файлов, корзины, кэша миниатюр и шейдеров, DNS, пинг, тест процессора, отчёты, быстрый запуск.\n\n" +
                "Все твики обратимы: выключите переключатель, чтобы вернуть исходное значение.";
            aboutLabel.Location = new Point(0, 618);
            aboutLabel.MaximumSize = new Size(800, 0);
            Controls.Add(aboutLabel);

            Resize += delegate { LayoutAll(); };
        }

        private Label MakeTitle(string text, int y)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = text;
            l.Font = Theme.F13B;
            l.ForeColor = Theme.Text;
            l.BackColor = Theme.Bg;
            l.Location = new Point(0, y);
            return l;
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

        private void LayoutAll()
        {
            int w = ClientSize.Width;
            if (w < 300) return;
            int contentW = w - 48;
            descLabel.MaximumSize = new Size(contentW, 0);
            exclHost.Location = new Point(24, 76);
            exclHost.Width = contentW;
            exclBox.Size = new Size(exclHost.Width - 24, exclHost.Height - 20);
            saveBtn.Location = new Point(24, 278);
            saveState.Location = new Point(24 + saveBtn.Width + 14, 287);
            hotkeyToggle.Location = new Point(26, 368);
            hotkeyHint.Location = new Point(26, 402);
            adminLabel.Location = new Point(24, 478);
            adminLabel.MaximumSize = new Size(contentW, 0);
            restartBtn.Location = new Point(24, 530);
            aboutLabel.Location = new Point(24, 618);
            aboutLabel.MaximumSize = new Size(contentW, 0);
            AutoScrollMinSize = new Size(0, aboutLabel.Location.Y + aboutLabel.Height + 30);
        }

        public void OnShown()
        {
            shownOnce = true;
            List<string> ex = new List<string>();
            try { ex = SettingsStore.LoadExclusions(); } catch { }
            exclBox.Text = string.Join("\r\n", ex.ToArray());
            hotkeyToggle.Checked = settings.Hotkey;
            UpdateHotkeyHint();
            bool admin = Ui.IsAdmin();
            adminLabel.Text = admin
                ? "Программа запущена с правами администратора: доступны все процессы и датчики температуры."
                : "Обычные права: процессы, запущенные от имени администратора, и часть датчиков могут быть недоступны. Для полного доступа перезапустите программу от имени администратора.";
            restartBtn.Enabled = !admin;
            restartBtn.Text = admin ? "Уже запущено от администратора" : "Перезапустить от имени администратора";
            saveState.Text = "";
            LayoutAll();
            try
            {
                BeginInvoke(new Action(delegate
                {
                    Ui.ApplyDarkTheme(Handle);
                    Ui.ApplyDarkTheme(exclBox.Handle);
                }));
            }
            catch { }
        }

        private void UpdateHotkeyHint()
        {
            if (settings.Hotkey)
                hotkeyHint.Text = "Горячая клавиша работает, пока запущен «Наладчик». Если сочетание занято другой программой, оно не сработает.";
            else
                hotkeyHint.Text = "Горячая клавиша выключена.";
        }

        private void SaveExclusions()
        {
            List<string> names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = exclBox.Text.Replace("\r", "").Split('\n');
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (seen.Add(line)) names.Add(line);
            }
            pm.Exclusions = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
            SettingsStore.SaveExclusions(names);
            exclBox.Text = string.Join("\r\n", names.ToArray());
            saveState.Text = "Сохранено";
            saveState.ForeColor = Theme.Green;
        }

        private void RestartAsAdmin()
        {
            if (Ui.IsAdmin()) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                Application.Exit();
            }
            catch
            {
                MessageBox.Show(this, "Запуск от имени администратора отменён.", "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}

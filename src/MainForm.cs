using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Naladchik
{
    public class MainForm : Form
    {
        private const int HOTKEY_ID = 1;

        private ProcessManager pm;
        private AppSettings settings;
        private SystemPage systemPage;
        private ProcessesPage processesPage;
        private BoostPage boostPage;
        private TweaksPage tweaksPage;
        private StartupPage startupPage;
        private UtilitiesPage utilitiesPage;
        private SettingsPage settingsPage;
        private UserControl[] pages;
        private NavButton[] navs;
        private Panel sidebar;
        private Panel header;
        private Panel contentHost;
        private Label titleLabel;
        private Pill adminPill;
        private Label sideBoostLabel;
        private Label sideVersionLabel;
        private string[] pageTitles = new string[] { "Система", "Процессы", "Турбо-режим", "Твики", "Автозагрузка", "Утилиты", "Настройки" };
        private bool hotkeyRegistered;
        private int currentPage = -1;

        public MainForm(string startPage)
        {
            settings = SettingsStore.Load();
            pm = new ProcessManager();
            List<string> ex = SettingsStore.LoadExclusions();
            pm.Exclusions = new HashSet<string>(ex, StringComparer.OrdinalIgnoreCase);

            Text = "Наладчик — помощник по компьютеру";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.F9;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = Math.Min(1220, Math.Max(1060, wa.Width - 40));
            int h = Math.Min(800, Math.Max(680, wa.Height - 50));
            if (wa.Width < w) w = wa.Width;
            if (wa.Height < h) h = wa.Height;
            MinimumSize = new Size(Math.Min(1060, wa.Width), Math.Min(660, wa.Height));
            ClientSize = new Size(w - 16, h - 39);

            BuildUi();

            int idx = 0;
            if (!string.IsNullOrEmpty(startPage))
            {
                string sp = startPage.ToLowerInvariant();
                if (sp == "processes") idx = 1;
                else if (sp == "boost") idx = 2;
                else if (sp == "tweaks") idx = 3;
                else if (sp == "startup") idx = 4;
                else if (sp == "utilities") idx = 5;
                else if (sp == "settings") idx = 6;
            }
            ShowPage(idx);
        }

        private void BuildUi()
        {
            // ----- Sidebar -----
            sidebar = new Panel();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 230;
            sidebar.BackColor = Theme.Sidebar;
            sidebar.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen p = new Pen(Theme.Border, 1f))
                    pe.Graphics.DrawLine(p, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
            };
            Controls.Add(sidebar);

            LogoControl logo = new LogoControl();
            logo.Location = new Point(0, 0);
            sidebar.Controls.Add(logo);

            string[] navText = new string[] { "Система", "Процессы", "Турбо-режим", "Твики", "Автозагрузка", "Утилиты", "Настройки" };
            NavIcon[] navIcon = new NavIcon[] { NavIcon.System, NavIcon.Processes, NavIcon.Boost, NavIcon.Tweaks, NavIcon.Startup, NavIcon.Tools, NavIcon.Settings };
            navs = new NavButton[navText.Length];
            for (int i = 0; i < navText.Length; i++)
            {
                NavButton nb = new NavButton();
                nb.Text = navText[i];
                nb.Icon = navIcon[i];
                nb.Location = new Point(10, 92 + i * 46);
                nb.Size = new Size(210, 42);
                nb.Tag = i;
                nb.Click += NavClick;
                sidebar.Controls.Add(nb);
                navs[i] = nb;
            }

            sideBoostLabel = new Label();
            sideBoostLabel.AutoSize = true;
            sideBoostLabel.BackColor = Theme.Sidebar;
            sideBoostLabel.ForeColor = Theme.Muted;
            sideBoostLabel.Font = Theme.F9;
            sideBoostLabel.Text = "Турбо-режим: выключен";
            sidebar.Controls.Add(sideBoostLabel);

            sideVersionLabel = new Label();
            sideVersionLabel.AutoSize = true;
            sideVersionLabel.BackColor = Theme.Sidebar;
            sideVersionLabel.ForeColor = Color.FromArgb(92, 106, 130);
            sideVersionLabel.Font = Theme.F85;
            sideVersionLabel.Text = "Наладчик 1.0";
            sidebar.Controls.Add(sideVersionLabel);

            sideBoostLabel.BringToFront();
            sideVersionLabel.BringToFront();
            sidebar.Resize += delegate { LayoutChrome(); };

            // ----- Right area -----
            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Theme.Bg;
            Controls.Add(right);
            right.BringToFront();
            right.Resize += delegate { LayoutChrome(); };

            header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 68;
            header.BackColor = Theme.Bg;
            header.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen p = new Pen(Theme.Border, 1f))
                    pe.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1);
            };
            right.Controls.Add(header);

            titleLabel = new Label();
            titleLabel.AutoSize = true;
            titleLabel.Font = Theme.F20B;
            titleLabel.ForeColor = Theme.Text;
            titleLabel.BackColor = Theme.Bg;
            titleLabel.Location = new Point(24, 15);
            header.Controls.Add(titleLabel);

            adminPill = new Pill();
            adminPill.Size = new Size(168, 28);
            header.Controls.Add(adminPill);
            adminPill.BringToFront();
            header.Resize += delegate { LayoutChrome(); };
            if (Ui.IsAdmin()) adminPill.SetPill("Администратор", Theme.Accent, Theme.Bg);
            else adminPill.SetPill("Обычные права", Theme.Muted, Theme.Bg);

            contentHost = new Panel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.BackColor = Theme.Bg;
            right.Controls.Add(contentHost);
            contentHost.BringToFront();

            // ----- Pages -----
            systemPage = new SystemPage(pm);
            processesPage = new ProcessesPage(pm);
            boostPage = new BoostPage(pm, settings);
            tweaksPage = new TweaksPage();
            startupPage = new StartupPage();
            utilitiesPage = new UtilitiesPage();
            settingsPage = new SettingsPage(this, pm, settings);
            boostPage.BoostStateChanged += delegate { UpdateSideStatus(); };

            pages = new UserControl[] { systemPage, processesPage, boostPage, tweaksPage, startupPage, utilitiesPage, settingsPage };
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Dock = DockStyle.Fill;
                pages[i].Visible = false;
                contentHost.Controls.Add(pages[i]);
            }
        }

        private void NavClick(object sender, EventArgs e)
        {
            Control c = sender as Control;
            if (c == null) return;
            ShowPage((int)c.Tag);
        }

        private void LayoutChrome()
        {
            if (header == null || adminPill == null || sidebar == null) return;
            if (header.Width > 300)
                adminPill.Location = new Point(header.Width - adminPill.Width - 22, 20);
            if (sidebar.Height > 200)
            {
                sideBoostLabel.Location = new Point(20, sidebar.Height - 54);
                sideVersionLabel.Location = new Point(20, sidebar.Height - 30);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LayoutChrome();
            Ui.ApplyDarkTheme(Handle);
            try
            {
                BeginInvoke(new Action(delegate
                {
                    Ui.ApplyDarkTheme(Handle);
                }));
            }
            catch { }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChrome();
        }

        public void ShowPage(int idx)
        {
            if (idx < 0 || idx >= pages.Length) return;
            if (currentPage == idx) return;

            if (currentPage == 0) systemPage.OnHidden();
            else if (currentPage == 1) processesPage.OnHidden();

            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Visible = (i == idx);
                navs[i].Active = (i == idx);
            }
            titleLabel.Text = pageTitles[idx];
            currentPage = idx;

            if (idx == 0) systemPage.OnShown();
            else if (idx == 1) processesPage.OnShown();
            else if (idx == 2) boostPage.OnShown();
            else if (idx == 3) tweaksPage.OnShown();
            else if (idx == 4) startupPage.OnShown();
            else if (idx == 5) utilitiesPage.OnShown();
            else if (idx == 6) settingsPage.OnShown();

            if (IsHandleCreated)
            {
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        Ui.ApplyDarkTheme(Handle);
                    }));
                }
                catch { }
            }
        }

        private void UpdateSideStatus()
        {
            bool active = boostPage != null && boostPage.IsActive;
            sideBoostLabel.Text = active ? "Турбо-режим: включён" : "Турбо-режим: выключен";
            sideBoostLabel.ForeColor = active ? Theme.Accent : Theme.Muted;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int v = 1;
                Native.DwmSetWindowAttribute(Handle, 20, ref v, 4);
                Native.DwmSetWindowAttribute(Handle, 19, ref v, 4);
            }
            catch { }
            Ui.ApplyDarkTheme(Handle);
            RegisterHotkey(settings.Hotkey);
        }

        public void UpdateHotkey()
        {
            RegisterHotkey(settings.Hotkey);
        }

        private void RegisterHotkey(bool enable)
        {
            try
            {
                if (hotkeyRegistered)
                {
                    Native.UnregisterHotKey(Handle, HOTKEY_ID);
                    hotkeyRegistered = false;
                }
                if (enable && IsHandleCreated)
                {
                    uint mods = Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT;
                    hotkeyRegistered = Native.RegisterHotKey(Handle, HOTKEY_ID, mods, (uint)Keys.T);
                }
            }
            catch { hotkeyRegistered = false; }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                if (boostPage != null) boostPage.ToggleBoostFromHotkey();
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                if (systemPage != null) systemPage.Shutdown();
                if (processesPage != null) processesPage.Shutdown();
                if (boostPage != null) boostPage.Shutdown();
                SettingsStore.Save(settings);
                if (hotkeyRegistered) Native.UnregisterHotKey(Handle, HOTKEY_ID);
            }
            catch { }
            base.OnFormClosing(e);
        }
    }
}

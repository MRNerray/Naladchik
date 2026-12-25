using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Naladchik
{
    public class TweaksPage : UserControl
    {
        private class TweakSection
        {
            public Label Label;
            public List<TweakRow> Rows = new List<TweakRow>();
        }

        private Label hintLabel;
        private Label statusLabel;
        private List<TweakSection> sections = new List<TweakSection>();
        private List<TweakDef> defs;
        private List<TweakRow> rows = new List<TweakRow>();
        private bool loading;

        public TweaksPage()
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
            hintLabel.Text = "Переключатели применяются сразу. Любое изменение можно отменить, выключив переключатель обратно.";
            Controls.Add(hintLabel);

            statusLabel = new Label();
            statusLabel.AutoSize = true;
            statusLabel.Font = Theme.F9B;
            statusLabel.ForeColor = Theme.Accent;
            statusLabel.BackColor = Theme.Bg;
            statusLabel.Text = "";
            Controls.Add(statusLabel);

            defs = TweakManager.GetTweaks();
            TweakSection cur = null;
            foreach (TweakDef def in defs)
            {
                if (cur == null || cur.Label.Text != def.Category)
                {
                    cur = new TweakSection();
                    Label l = new Label();
                    l.AutoSize = true;
                    l.Text = def.Category;
                    l.Font = Theme.F13B;
                    l.ForeColor = Theme.Text;
                    l.BackColor = Theme.Bg;
                    Controls.Add(l);
                    cur.Label = l;
                    sections.Add(cur);
                }
                TweakDef captured = def;
                TweakRow row = new TweakRow(def.Title, def.Description);
                row.Toggle.CheckedChanged += delegate { OnToggled(captured, row); };
                Controls.Add(row);
                rows.Add(row);
                cur.Rows.Add(row);
            }

            Resize += delegate { LayoutAll(); };
        }

        private void BeginInvokeSafe(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); } catch { }
        }

        public void OnShown()
        {
            ReloadStates();
            statusLabel.Text = "";
            LayoutAll();
            BeginInvokeSafe(delegate { Ui.ApplyDarkTheme(Handle); });
        }

        private void ReloadStates()
        {
            loading = true;
            for (int i = 0; i < defs.Count; i++)
            {
                bool st = false;
                try { st = defs[i].GetState(); } catch { }
                rows[i].Toggle.Checked = st;
            }
            loading = false;
        }

        private void OnToggled(TweakDef def, TweakRow row)
        {
            if (loading) return;
            bool desired = row.Toggle.Checked;
            TweakApplyResult res;
            try { res = def.Apply(desired); }
            catch (Exception ex) { res = new TweakApplyResult(); res.Ok = false; res.Error = ex.Message; }
            if (res == null) { res = new TweakApplyResult(); res.Ok = false; res.Error = "Неизвестная ошибка."; }
            if (!res.Ok)
            {
                loading = true;
                row.Toggle.Checked = !desired;
                loading = false;
                MessageBox.Show(this, res.Error, "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            statusLabel.Text = (desired ? "Применено: " : "Отменено: ") + def.Title;
            statusLabel.ForeColor = Theme.Accent;
        }

        private void LayoutAll()
        {
            int w = ClientSize.Width;
            if (w < 300) return;
            int left = 24;
            int contentW = w - left * 2;
            hintLabel.SetBounds(left, 6, contentW, 20);
            statusLabel.Location = new Point(left, 27);
            int y = 52;
            foreach (TweakSection sec in sections)
            {
                sec.Label.Location = new Point(left, y);
                y += sec.Label.Height + 6;
                foreach (TweakRow row in sec.Rows)
                {
                    row.SetBounds(left, y, contentW, 68);
                    y += 68;
                }
                y += 12;
            }
            AutoScrollMinSize = new Size(0, y + 18);
        }
    }
}

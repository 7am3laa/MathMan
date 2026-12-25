using System;
using System.Drawing;
using System.Windows.Forms;

namespace MathMan
{
    /// <summary>
    /// الألوان والخطوط المشتركة لكل الشاشات الجديدة، عشان كلها تطلع بنفس شكل الـ MainForm.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color Navy = Color.FromArgb(21, 48, 76);
        public static readonly Color NavyLight = Color.FromArgb(33, 62, 96);
        public static readonly Color Gold = Color.FromArgb(203, 171, 73);
        public static readonly Color PageBack = Color.FromArgb(242, 244, 248);
        public static readonly Color Muted = Color.FromArgb(110, 120, 135);
        public static readonly Color Danger = Color.FromArgb(198, 40, 40);
        public static readonly Color Ok = Color.FromArgb(46, 125, 50);
        public static readonly Color Line = Color.FromArgb(219, 224, 231);

        public static void Apply(Form form, string title)
        {
            form.Text = title;
            form.RightToLeft = RightToLeft.Yes;
            form.BackColor = PageBack;
            form.Font = new Font("Segoe UI", 10F);
            form.StartPosition = FormStartPosition.CenterParent;
        }

        public static Panel Header(string title, string subtitle)
        {
            Panel header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.White, Padding = new Padding(20, 10, 20, 10) };

            Label lblTitle = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 40,
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = Navy,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblSub = new Label
            {
                Text = subtitle,
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Muted,
                TextAlign = ContentAlignment.MiddleLeft
            };

            header.Controls.Add(lblSub);
            header.Controls.Add(lblTitle);
            return header;
        }

        public static Button Button(string text, bool primary)
        {
            Button b = new Button
            {
                Text = text,
                Height = 38,
                Width = TextRenderer.MeasureText(text, new Font("Segoe UI", 10F, FontStyle.Bold)).Width + 44,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Navy : Color.White,
                ForeColor = primary ? Color.White : Navy,
                Cursor = Cursors.Hand,
                Margin = new Padding(6, 0, 0, 0)
            };
            b.FlatAppearance.BorderColor = primary ? Navy : Line;
            b.FlatAppearance.BorderSize = 1;
            return b;
        }

        public static Label Text(string text, float size, FontStyle style, Color color)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", size, style),
                ForeColor = color,
                AutoSize = true,
                Margin = new Padding(0, 0, 14, 0)
            };
        }

        public static DataGridView Grid()
        {
            DataGridView g = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RightToLeft = RightToLeft.Yes,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                GridColor = Line,
                ColumnHeadersHeight = 40
            };
            g.RowTemplate.Height = 34;
            g.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.DefaultCellStyle.SelectionBackColor = NavyLight;
            g.DefaultCellStyle.SelectionForeColor = Color.White;
            g.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);
            return g;
        }

        public static string Money(decimal value)
        {
            return value.ToString("N2") + " ج";
        }
    }
}

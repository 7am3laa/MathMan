using MathMan.Classes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace MathMan
{
    public partial class MainForm : Form
    {
        // ===== الألوان (غيّرها من هنا) =====
        private static readonly Color Navy = Color.FromArgb(21, 48, 76);
        private static readonly Color NavyLight = Color.FromArgb(33, 62, 96);
        private static readonly Color Gold = Color.FromArgb(203, 171, 73);
        private static readonly Color PageBack = Color.FromArgb(242, 244, 248);
        private static readonly Color Muted = Color.FromArgb(110, 120, 135);

        // لو رؤية الهلال في بلدك مختلفة عن تقويم أم القرى غيّرها إلى 1 أو -1
        private const int HijriOffsetDays = 0;

        private static readonly string[] HijriMonths =
        {
            "محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة",
            "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة"
        };

        // نسخة واحدة فقط من كل شاشة
        private readonly Dictionary<Type, Form> openForms = new Dictionary<Type, Form>();

        private StatCard studentsCard;
        private StatCard clockCard;
        private Label statusLabel;
        private Timer clockTimer;
        private PaymentStatsPanel paymentStats;

        public MainForm()
        {
            InitializeComponent();
            BuildUi();

            Load += MainForm_Load;
            FormClosing += MainForm_FormClosing;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            UpdateClock();
            clockTimer.Start();
            RefreshStats();
        }

        // ===================== اللوجيك =====================

        private void OpenForm<T>() where T : Form, new()
        {
            Form form;
            if (openForms.TryGetValue(typeof(T), out form) && !form.IsDisposed)
            {
                if (form.WindowState == FormWindowState.Minimized)
                    form.WindowState = FormWindowState.Normal;
                form.Activate();
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                form = new T();
                form.FormClosed += (s, e) =>
                {
                    openForms.Remove(typeof(T));
                    // تحديث العداد تلقائياً بعد إغلاق أي شاشة
                    if (!IsDisposed && !Disposing) RefreshStats();
                };
                openForms[typeof(T)] = form;
                form.Show(this);
            }
            catch (Exception ex)
            {
                openForms.Remove(typeof(T));
                ShowError("تعذر فتح الشاشة.", ex);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void RefreshStats()
        {
            try
            {
                studentsCard.Value = DataConn.GetStudentsCount().ToString();
                SetStatus("آخر تحديث: " + " الجمعــة 25-12-2026" + " ••• " + "v0.0.2", Muted);
            }
            catch (Exception ex)
            {
                // البرنامج يفضل شغال حتى لو قاعدة البيانات واقعة
                studentsCard.Value = "—";
                SetStatus("تعذر الاتصال بقاعدة البيانات (F6 لإعادة المحاولة): " + ex.Message, Color.Firebrick);
            }

            RefreshPaymentStats();
        }

        /// <summary>أرقام الشهر الحالي من جدول الاشتراكات.</summary>
        private void RefreshPaymentStats()
        {
            if (paymentStats == null) return;

            try
            {
                int year = DateTime.Today.Year;
                int month = DateTime.Today.Month;

                decimal[] totals = SubsDb.Totals(year, month);
                int debtors = SubsDb.Query(year, month, 0, null, true).Count;

                paymentStats.Set(SubsDb.MonthLabel(month) + " " + year, totals[0], totals[1], totals[2], debtors);
            }
            catch
            {
                paymentStats.Clear();
            }
        }



        private void SetStatus(string text, Color color)
        {
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }

        private void UpdateClock()
        {
            DateTime now = DateTime.Now;
            CultureInfo arabic = new CultureInfo("ar-EG");
            arabic.DateTimeFormat.Calendar = new GregorianCalendar();
            clockCard.Value = now.ToString("hh:mm:ss tt", arabic);
            // الميلادي يمين والهجري شمال في نفس الصف
            clockCard.Caption = now.ToString("dddd d MMMM yyyy", arabic) + " م";
            clockCard.LeftCaption = ToHijri(now);
        }

        private static string ToHijri(DateTime date)
        {
            UmAlQuraCalendar hijri = new UmAlQuraCalendar();
            DateTime d = date.AddDays(HijriOffsetDays);
            return hijri.GetDayOfMonth(d) + " " + HijriMonths[hijri.GetMonth(d) - 1] + " " +
                hijri.GetYear(d) + " هـ";
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.F1: OpenForm<FrmAddStudents>(); return true;
                case Keys.F2: OpenForm<FrmGetAttend>(); return true;
                case Keys.F3: OpenForm<FrmAddGroups>(); return true;
                case Keys.F4: OpenForm<FrmFAttend>(); return true;
                case Keys.F5: OpenForm<FrmSubscriptions>(); return true;
                case Keys.F6: RefreshStats(); return true;
                default: return base.ProcessCmdKey(ref msg, keyData);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason != CloseReason.UserClosing) return;

            DialogResult result = MessageBox.Show(this, "هل تريد الخروج من البرنامج؟", "تأكيد الخروج",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);

            e.Cancel = result != DialogResult.Yes;
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(this, message + Environment.NewLine + ex.Message, "خطأ",
                MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        // ===================== الواجهة =====================

        private void BuildUi()
        {
            SuspendLayout();

            // الترتيب مهم: آخر عنصر يضاف هو أول من يأخذ مكانه
            Controls.Add(BuildContent());
            Controls.Add(BuildStatusBar());
            Controls.Add(BuildHeader());
            Controls.Add(BuildNavSidebar());
            Controls.Add(BuildBrandSidebar());

            clockTimer = new Timer
            {
                Interval = 200
            };

            clockTimer.Tick += (s, e) => UpdateClock();

            ResumeLayout(true);
        }

        // ===== البار الشمال: اللوجو وبيانات المستر (اللي كان على اليمين) =====
        private Control BuildBrandSidebar()
        {
            Panel sidebar = new Panel { Dock = DockStyle.Left, Width = 260, BackColor = Navy, Padding = new Padding(20) };

            PictureBox logo = new PictureBox
            {
                Dock = DockStyle.Top,
                Height = 160,
                Image = Properties.Resources.ic_launcher,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            BrandTitle brand = new BrandTitle { Dock = DockStyle.Top, Height = 96 };
            Label subject = MakeLabel("معلم الرياضيات", 12F, FontStyle.Bold, Color.White, 34);

            // حقوق التصميم أسفل القائمة
            CreditBox copyright = new CreditBox { Dock = DockStyle.Bottom, Height = 108 };

            // Top: آخر عنصر يضاف يظهر في الأعلى
            // الأرقام تحت "معلم الرياضيات" مباشرة
            sidebar.Controls.Add(new PhoneRow("01023582115") { Dock = DockStyle.Top, Height = 48 });
            sidebar.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10 });
            sidebar.Controls.Add(new PhoneRow("01145484042") { Dock = DockStyle.Top, Height = 48 });
            sidebar.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            sidebar.Controls.Add(subject);
            sidebar.Controls.Add(brand);
            sidebar.Controls.Add(logo);
            sidebar.Controls.Add(copyright);
            return sidebar;
        }

        // ===== البار اليمين: أزرار التنقل للصفحات =====
        private Control BuildNavSidebar()
        {
            Panel sidebar = new Panel { Dock = DockStyle.Right, Width = 250, BackColor = Navy, Padding = new Padding(10, 14, 10, 14) };

            Label caption = MakeLabel("الصفحـــات", 11F, FontStyle.Bold, Gold, 36);
            caption.TextAlign = ContentAlignment.MiddleCenter;

            // الترتيب مهم: آخر عنصر يضاف يظهر في الأعلى
            sidebar.Controls.Add(MakeNavItem<FrmParentMessages>("متابعة ولي الامر", "F5", Properties.Resources.User_Groups));
            sidebar.Controls.Add(MakeNavItem<FrmSubscriptions>("المدفوعات", "F5", Properties.Resources.User_Groups));
            sidebar.Controls.Add(MakeNavItem<FrmFAttend>("متابعة الغياب", "F4", Properties.Resources.User_Groups));
            sidebar.Controls.Add(MakeNavItem<FrmAddGroups>("المجاميع", "F3", Properties.Resources.User_Groups));
            sidebar.Controls.Add(MakeNavItem<FrmGetAttend>("الغياب", "F2", Properties.Resources.User_Groups));
            sidebar.Controls.Add(MakeNavItem<FrmAddStudents>("بيانات الطلاب", "F1", Properties.Resources.Students));
            sidebar.Controls.Add(caption);

            return sidebar;
        }

        private SidebarNavItem MakeNavItem<T>(string title, string shortcut, Image icon) where T : Form, new()
        {
            SidebarNavItem item = new SidebarNavItem
            {
                Title = title,
                Shortcut = shortcut,
                Icon = icon,
                Dock = DockStyle.Top,
                Height = 58
            };
            item.Click += (s, e) => OpenForm<T>();
            return item;
        }

        private Control BuildHeader()
        {
            Panel header = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Color.White, Padding = new Padding(24, 8, 24, 8) };

            Label title = MakeLabel("لوحة التحكم", 20F, FontStyle.Bold, Navy, 44);
            title.TextAlign = ContentAlignment.MiddleLeft; // مع RightToLeft تظهر على اليمين
            Label slogan = MakeLabel(" • شرح مبسط  •  متابعة دورية  •  حل مستمر", 11F, FontStyle.Regular, Muted, 28);
            slogan.TextAlign = ContentAlignment.MiddleLeft;

            //Button button = new Button
            //{
            //    Image = Properties.Resources.c,
            //    Font = new Font("Segoe UI", 9F, FontStyle.Regular),
            //    BackColor = Gold,
            //    ForeColor = Color.White,
            //    FlatStyle = FlatStyle.Flat,

            //    Dock = DockStyle.Left
            //};
            header.Controls.Add(slogan);
            header.Controls.Add(title);
            //header.Controls.Add(button);
            return header;
        }

        private Control BuildStatusBar()
        {
            statusLabel = MakeLabel("", 9F, FontStyle.Regular, Muted, 30);
            statusLabel.Dock = DockStyle.Bottom;
            statusLabel.BackColor = Color.White;
            statusLabel.AutoEllipsis = true;
            return statusLabel;
        }

        private Control BuildContent()
        {
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                ColumnCount = 2,
                RowCount = 3,
                RightToLeft = RightToLeft.Yes
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));

            studentsCard = new StatCard { Caption = "عدد الطلاب", Value = "..." };
            clockCard = new StatCard();
            AddToGrid(grid, studentsCard, 0, 0);
            AddToGrid(grid, clockCard, 1, 0);

            HeroBanner banner = new HeroBanner();
            AddToGrid(grid, banner, 0, 1);
            grid.SetColumnSpan(banner, 2);

            paymentStats = new PaymentStatsPanel();
            AddToGrid(grid, paymentStats, 0, 2);
            grid.SetColumnSpan(paymentStats, 2);

            return grid;
        }

        private static void AddToGrid(TableLayoutPanel grid, Control control, int column, int row)
        {
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(8);
            grid.Controls.Add(control, column, row);
        }

        private NavCard MakeNav<T>(string title, string subtitle, string shortcut, Image icon) where T : Form, new()
        {
            NavCard card = new NavCard { Title = title, Subtitle = subtitle, Shortcut = shortcut, Icon = icon };
            card.Click += (s, e) => OpenForm<T>();
            return card;
        }

        private static Label MakeLabel(string text, float size, FontStyle style, Color color, int height)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", size, style),
                ForeColor = color,
                Dock = DockStyle.Top,
                Height = height,
                TextAlign = ContentAlignment.MiddleCenter
            };
        }

        // ===================== عناصر مخصصة =====================

        private class CardBase : Control
        {
            protected const TextFormatFlags TextFlags = TextFormatFlags.RightToLeft | TextFormatFlags.Right |
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;

            public CardBase()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected void PaintBack(Graphics g, Color fill, Color border)
            {
                g.Clear(Parent.BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                const int d = 24;
                using (GraphicsPath path = new GraphicsPath())
                using (SolidBrush brush = new SolidBrush(fill))
                using (Pen pen = new Pen(border, 2))
                {
                    path.AddArc(r.X, r.Y, d, d, 180, 90);
                    path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                    path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();
                    g.FillPath(brush, path);
                    g.DrawPath(pen, path);
                }
            }
        }

        private class StatCard : CardBase
        {
            private static readonly Font ValueFont = new Font("Segoe UI", 24F, FontStyle.Bold);
            private static readonly Font CaptionFont = new Font("Segoe UI", 11F);
            private static readonly Font SmallCaptionFont = new Font("Segoe UI", 8.5F);
            private string caption = "";
            private string value = "";
            private string leftCaption = "";

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public string LeftCaption
            {
                get { return leftCaption; }
                set { if (leftCaption != value) { leftCaption = value; Invalidate(); } }
            }

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public string Caption
            {
                get { return caption; }
                set { if (caption != value) { caption = value; Invalidate(); } }
            }

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public string Value
            {
                get { return value; }
                set { if (this.value != value) { this.value = value; Invalidate(); } }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                PaintBack(e.Graphics, Navy, Navy);
                Rectangle row = new Rectangle(16, 8, Width - 32, 28);
                // لو الكارت ضيق نصغّر الخط علشان التاريخين ميدخلوش في بعض
                int needed = TextRenderer.MeasureText(e.Graphics, caption, CaptionFont).Width +
                    TextRenderer.MeasureText(e.Graphics, leftCaption, CaptionFont).Width + 20;
                Font font = needed > row.Width ? SmallCaptionFont : CaptionFont;

                // caption على اليمين و leftCaption على الشمال
                TextRenderer.DrawText(e.Graphics, caption, font, row, Color.Gainsboro, TextFlags);
                if (leftCaption.Length > 0)
                    TextRenderer.DrawText(e.Graphics, leftCaption, font, row, Color.Gainsboro,
                        TextFormatFlags.RightToLeft | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(e.Graphics, value, ValueFont,
                    new Rectangle(16, 36, Width - 32, Height - 44), Gold, TextFlags);
            }
        }

        // اسم "الفارس" بخط كبير وتحته فاصل ذهبي
        private class BrandTitle : CardBase
        {
            private static readonly Font NameFont = new Font("Segoe UI", 30F, FontStyle.Bold);

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Parent.BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                TextRenderer.DrawText(g, "الفــارس", NameFont, new Rectangle(0, 0, Width, Height - 18), Gold,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);

                int x = Width / 2, y = Height - 10;
                using (Pen pen = new Pen(Gold, 2))
                using (SolidBrush brush = new SolidBrush(Gold))
                {
                    g.DrawLine(pen, x - 70, y, x - 14, y);
                    g.DrawLine(pen, x + 14, y, x + 70, y);
                    g.FillPolygon(brush, new[]
                    {
                        new Point(x, y - 6), new Point(x + 6, y), new Point(x, y + 6), new Point(x - 6, y)
                    });
                }
            }
        }

        // رقم تليفون داخل إطار دائري مع أيقونة الموبايل
        private class PhoneRow : CardBase
        {
            private static readonly Font IconFont = new Font("Segoe MDL2 Assets", 13F);
            private static readonly Font NumberFont = new Font("Segoe UI", 13F, FontStyle.Bold);
            private readonly string number;

            public PhoneRow(string number)
            {
                this.number = number;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                PaintBack(e.Graphics, NavyLight, NavyLight);

                int size = Height - 14;
                Rectangle circle = new Rectangle(8, 7, size, size);
                using (SolidBrush brush = new SolidBrush(Gold))
                    e.Graphics.FillEllipse(brush, circle);

                TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
                TextRenderer.DrawText(e.Graphics, "\uE717", IconFont, circle, Navy, center);
                TextRenderer.DrawText(e.Graphics, number, NumberFont,
                    new Rectangle(circle.Right, 0, Width - circle.Right - 8, Height), Color.White, center);
            }
        }

        // توقيع المصمم أسفل القائمة
        private class CreditBox : CardBase
        {
            private static readonly Font SmallFont = new Font("Segoe UI", 8.5F);
            private static readonly Font NameFont = new Font("Segoe UI", 13F, FontStyle.Bold);

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                PaintBack(g, NavyLight, Gold);

                TextFormatFlags center = TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft;

                TextRenderer.DrawText(g, "</>  تصميم وبرمجة", SmallFont,
                    new Rectangle(0, 8, Width, 20), Color.Gainsboro,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, "محمد علاء", NameFont, new Rectangle(0, 30, Width, 30), Gold, center);

                using (Pen pen = new Pen(Color.FromArgb(90, Gold)))
                    g.DrawLine(pen, 40, 65, Width - 40, 65);

                TextRenderer.DrawText(g, "01102260440", SmallFont,
                    new Rectangle(0, 68, Width, 18), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, "© 2026 جميع الحقوق محفوظة", SmallFont,
                    new Rectangle(0, 85, Width, 18), Color.Silver, center);
            }
        }

        // زر تنقل جوه البار اليمين
        private class SidebarNavItem : CardBase
        {
            private static readonly Font TitleFont = new Font("Segoe UI", 12F, FontStyle.Bold);
            private static readonly Font KeyFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            private bool hover;

            public string Title;
            public string Shortcut;
            public Image Icon;

            public SidebarNavItem()
            {
                SetStyle(ControlStyles.Selectable, true);
                TabStop = true;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    OnClick(EventArgs.Empty);
                    e.Handled = true;
                }
                base.OnKeyDown(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                bool active = hover || Focused;

                PaintBack(g, active ? NavyLight : Navy, active ? Gold : Navy);

                // شريط ذهبي على حرف البار لما يكون مفعّل
                if (active)
                {
                    using (SolidBrush bar = new SolidBrush(Gold))
                        g.FillRectangle(bar, Width - 5, 10, 3, Height - 20);
                }

                int iconSize = 34;
                Rectangle iconBox = new Rectangle(Width - iconSize - 14, (Height - iconSize) / 2, iconSize, iconSize);
                using (SolidBrush circle = new SolidBrush(Gold))
                    g.FillEllipse(circle, Rectangle.Inflate(iconBox, 3, 3));
                if (Icon != null)
                    g.DrawImage(Icon, iconBox);

                int textLeft = 44;
                int textWidth = iconBox.Left - textLeft - 12;

                TextRenderer.DrawText(g, Title, TitleFont,
                    new Rectangle(textLeft, 0, textWidth, Height), active ? Color.White : Color.Gainsboro, TextFlags);
                TextRenderer.DrawText(g, Shortcut, KeyFont,
                    new Rectangle(10, 0, 30, Height), active ? Gold : Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        // البانر الكبير في نص الشاشة: "الفارس في الرياضيات"
        private class HeroBanner : CardBase
        {
            private Font mainFont;
            private int fontForWidth = -1;

            protected override void Dispose(bool disposing)
            {
                if (disposing && mainFont != null)
                {
                    mainFont.Dispose();
                    mainFont = null;
                }
                base.Dispose(disposing);
            }

            private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.Right | TextFormatFlags.NoPrefix;

            private static Size Measure(Graphics g, string text, Font font)
            {
                return TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, int.MaxValue), Flags);
            }

            // بيصغّر الخط لوحده لو الشاشة ضيقة
            private Font GetMainFont(Graphics g)
            {
                int available = Width - 80;
                if (mainFont != null && fontForWidth == available) return mainFont;

                if (mainFont != null)
                {
                    mainFont.Dispose();
                    mainFont = null;
                }
                fontForWidth = available;

                for (float size = 40F; size >= 18F; size -= 3F)
                {
                    Font test = new Font("Segoe UI", size, FontStyle.Bold);
                    if (Measure(g, "الفارس في الرياضيات", test).Width <= available)
                    {
                        mainFont = test;
                        return mainFont;
                    }
                    test.Dispose();
                }

                mainFont = new Font("Segoe UI", 18F, FontStyle.Bold);
                return mainFont;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                PaintBack(g, Color.White, Color.FromArgb(226, 230, 236));
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Font font = GetMainFont(g);

                const string first = "الفارس";
                const string second = " في الرياضيات";

                Size s1 = Measure(g, first, font);
                Size s2 = Measure(g, second, font);
                int total = s1.Width + s2.Width;

                int rightEdge = Width / 2 + total / 2;
                int y = Height / 2 - s1.Height / 2 - 12;

                TextRenderer.DrawText(g, first, font,
                    new Rectangle(rightEdge - s1.Width, y, s1.Width, s1.Height), Gold, Flags);
                TextRenderer.DrawText(g, second, font,
                    new Rectangle(rightEdge - total, y, s2.Width, s2.Height), Navy, Flags);

                // فاصل ذهبي بمعين في النص
                int lineY = y + s1.Height + 28;
                int cx = Width / 2;
                using (Pen pen = new Pen(Gold, 2))
                using (SolidBrush brush = new SolidBrush(Gold))
                {
                    g.DrawLine(pen, cx - 120, lineY, cx - 18, lineY);
                    g.DrawLine(pen, cx + 18, lineY, cx + 120, lineY);
                    g.FillPolygon(brush, new[]
                    {
                        new Point(cx, lineY - 7),
                        new Point(cx + 7, lineY),
                        new Point(cx, lineY + 7),
                        new Point(cx - 7, lineY)
                    });
                }
            }
        }

        // ===== إحصائيات الدفع تحت البانر =====
        private class PaymentStatsPanel : CardBase
        {
            private static readonly Font TitleFont = new Font("Segoe UI", 12F, FontStyle.Bold);
            private static readonly Font LabelFont = new Font("Segoe UI", 9F);
            private static readonly Font ValueFont = new Font("Segoe UI", 19F, FontStyle.Bold);
            private static readonly Font SmallFont = new Font("Segoe UI", 9F);
            private static readonly Color Danger = Color.FromArgb(198, 40, 40);
            private static readonly Color Ok = Color.FromArgb(46, 125, 50);

            private string monthLabel = "";
            private decimal expected, collected, remaining;
            private int debtors;
            private bool hasData;

            public void Set(string month, decimal expected, decimal collected, decimal remaining, int debtors)
            {
                monthLabel = month;
                this.expected = expected;
                this.collected = collected;
                this.remaining = remaining;
                this.debtors = debtors;
                hasData = true;
                Invalidate();
            }

            public void Clear()
            {
                hasData = false;
                monthLabel = "";
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                PaintBack(g, Color.White, Color.FromArgb(226, 230, 236));
                g.SmoothingMode = SmoothingMode.AntiAlias;

                if (!hasData)
                {
                    TextRenderer.DrawText(g, "إحصائيات الدفع — قاعدة البيانات مش متظبطة",
                        SmallFont, new Rectangle(16, 0, Width - 32, Height), Muted, TextFlags);
                    return;
                }

                TextRenderer.DrawText(g, "تحصيل شهر " + monthLabel, TitleFont,
                    new Rectangle(16, 12, Width - 32, 26), Navy, TextFlags);

                string debtorsText = debtors > 0 ? "متأخرات: " + debtors + " طالب" : "مفيش متأخرات";
                TextRenderer.DrawText(g, debtorsText, SmallFont,
                    new Rectangle(16, 14, Width - 32, 22), debtors > 0 ? Danger : Ok,
                    TextFormatFlags.RightToLeft | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                int third = (Width - 32) / 3;
                int top = 46;
                int blockHeight = 50;

                DrawBlock(g, "المحصّل", collected, Ok, Width - 16 - third + 4, top, third - 8, blockHeight);
                DrawBlock(g, "المتوقع", expected, Navy, Width - 16 - 2 * third + 4, top, third - 8, blockHeight);
                DrawBlock(g, "المتبقي", remaining, Danger, Width - 16 - 3 * third + 4, top, third - 8, blockHeight);

                double rate = expected > 0 ? (double)(collected / expected) : 0;
                if (rate < 0) rate = 0;
                if (rate > 1) rate = 1;

                int barTop = top + blockHeight + 14;
                Rectangle bar = new Rectangle(160, barTop, Width - 176, 14);

                TextRenderer.DrawText(g, "نسبة التحصيل " + (rate * 100).ToString("0") + "%", SmallFont,
                    new Rectangle(16, barTop - 3, 136, 20), Muted,
                    TextFormatFlags.RightToLeft | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                using (GraphicsPath background = RoundRect(bar, 7))
                using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(234, 238, 243)))
                {
                    g.FillPath(backgroundBrush, background);
                }

                int fillWidth = (int)Math.Round(bar.Width * rate);
                if (fillWidth >= 14)
                {
                    Rectangle filled = new Rectangle(bar.Right - fillWidth, bar.Y, fillWidth, bar.Height);
                    using (GraphicsPath path = RoundRect(filled, 7))
                    using (SolidBrush brush = new SolidBrush(Gold))
                    {
                        g.FillPath(brush, path);
                    }
                }
            }

            private void DrawBlock(Graphics g, string label, decimal value, Color color, int x, int y, int width, int height)
            {
                TextRenderer.DrawText(g, label, LabelFont, new Rectangle(x, y, width, 18), Muted, TextFlags);
                TextRenderer.DrawText(g, value.ToString("N0") + " ج", ValueFont,
                    new Rectangle(x, y + 18, width, height - 18), color, TextFlags);
            }

            private static GraphicsPath RoundRect(Rectangle r, int radius)
            {
                GraphicsPath path = new GraphicsPath();
                int d = radius * 2;
                if (r.Width < d || r.Height < d)
                {
                    path.AddRectangle(r);
                    return path;
                }
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                return path;
            }
        }

        private class NavCard : CardBase
        {
            private static readonly Font TitleFont = new Font("Segoe UI", 16F, FontStyle.Bold);
            private static readonly Font SmallFont = new Font("Segoe UI", 10F);
            private bool hover;

            public string Title, Subtitle, Shortcut;
            public Image Icon;

            public NavCard()
            {
                SetStyle(ControlStyles.Selectable, true);
                TabStop = true;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    OnClick(EventArgs.Empty);
                    e.Handled = true;
                }
                base.OnKeyDown(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                bool active = hover || Focused;
                PaintBack(e.Graphics, active ? NavyLight : Color.White, active ? Gold : Color.Gainsboro);

                int iconSize = Math.Min(48, Height - 24);
                Rectangle iconBox = new Rectangle(Width - iconSize - 20, (Height - iconSize) / 2, iconSize, iconSize);
                using (SolidBrush circle = new SolidBrush(Navy))
                    e.Graphics.FillEllipse(circle, Rectangle.Inflate(iconBox, 6, 6));
                if (Icon != null)
                    e.Graphics.DrawImage(Icon, Rectangle.Inflate(iconBox, -6, -6));

                int textWidth = iconBox.Left - 30;
                TextRenderer.DrawText(e.Graphics, Title, TitleFont,
                    new Rectangle(14, Height / 2 - 30, textWidth, 34), active ? Color.White : Navy, TextFlags);
                TextRenderer.DrawText(e.Graphics, Subtitle, SmallFont,
                    new Rectangle(14, Height / 2 + 6, textWidth, 24), active ? Color.Gainsboro : Muted, TextFlags);
                TextRenderer.DrawText(e.Graphics, Shortcut, SmallFont, new Point(14, 10), active ? Gold : Muted);
            }
        }
    }
}

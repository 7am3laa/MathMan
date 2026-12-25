using MathMan.Classes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace MathMan
{
    public sealed class StudentCardInfo
    {
        public string StudentName = "";
        public string StudentCode = "";
        public string Grade = "";
    }

    /// <summary>
    /// طباعة كارت الطالب بالكيو ار كود، بنفس هوية البرنامج.
    /// مقاس الكارت 86 × 54 مم، وبيتطبع 10 كروت في ورقة A4.
    /// </summary>
    public static class StudentCardPrinter
    {
        // المساحة المنطقية اللي التصميم مرسوم عليها
        private const float W = 1011f;
        private const float H = 638f;

        private static readonly Color Navy = Color.FromArgb(21, 48, 76);
        private static readonly Color NavyDark = Color.FromArgb(15, 36, 58);
        private static readonly Color Gold = Color.FromArgb(203, 171, 73);
        private static readonly Color Soft = Color.FromArgb(185, 197, 210);

        private const string BrandLine = "الفارس في الرياضيات";
        private const string TeacherLine = "مستر عمرو فارس - معلم الرياضيات";
        private const string Phones = "01023582115  ·  01145484042";

        // ===================== الرسم =====================

        public static Bitmap Render(StudentCardInfo card, int width)
        {
            int height = (int)Math.Round(width * H / W);
            Bitmap bitmap = new Bitmap(width, height);

            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                DrawCard(g, width, height, card);
            }

            return bitmap;
        }

        public static Bitmap Render(StudentCardInfo card)
        {
            return Render(card, 1011);
        }

        /// <summary>بيرسم الكارت كامل في مستطيل بعرض width وارتفاع height، من الزاوية العلوية اليسرى.</summary>
        public static void DrawCard(Graphics g, float width, float height, StudentCardInfo card)
        {
            GraphicsState state = g.Save();

            g.ScaleTransform(width / W, height / H);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // الخلفية
            using (LinearGradientBrush background = new LinearGradientBrush(
                new RectangleF(0, 0, W, H), Navy, NavyDark, LinearGradientMode.Vertical))
            {
                g.FillRectangle(background, 0, 0, W, H);
            }

            // شريط ذهبي أعلى الكارت
            using (SolidBrush gold = new SolidBrush(Gold))
                g.FillRectangle(gold, 0, 0, W, 7);

            // شريط ذهبي مائل
            PointF[] band =
            {
                new PointF(W - 250, 0), new PointF(W - 150, 0),
                new PointF(W - 420, H), new PointF(W - 520, H)
            };
            using (SolidBrush bandBrush = new SolidBrush(Color.FromArgb(22, Gold)))
                g.FillPolygon(bandBrush, band);

            // لوحة الكيو ار
            using (GraphicsPath panel = Rounded(new RectangleF(40, 138, 286, 286), 26))
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                g.FillPath(white, panel);
            }

            Image qr = MakeQr(card.StudentCode);
            if (qr != null)
            {
                g.DrawImage(qr, 52, 150, 262, 262);
                qr.Dispose();
            }

            DrawText(g, "امسح الكود للحضور", 24f, FontStyle.Regular, Gold, 183, 452, true, 300f);

            // اللوجو
            float cx = W - 96, cy = 96, r = 34;
            using (Pen ring = new Pen(Color.FromArgb(90, Gold), 2f))
                g.DrawEllipse(ring, cx - r - 3, cy - r - 3, (r + 3) * 2, (r + 3) * 2);

            using (SolidBrush gold = new SolidBrush(Gold))
                g.FillEllipse(gold, cx - r, cy - r, r * 2, r * 2);

            DrawGlyph(g, "\u265E", 44f, Navy, new RectangleF(cx - r, cy - r, r * 2, r * 2));
            DrawText(g, "MATHEMATICA", 24f, FontStyle.Bold, Gold, cx - r - 20, cy, false, 300f);

            // خط فاصل
            using (Pen line = new Pen(Color.FromArgb(120, Gold), 2f))
                g.DrawLine(line, 489, 158, W - 52, 158);

            float right = W - 52;

            DrawText(g, BrandLine, 30f, FontStyle.Regular, Gold, right, 196, true, 600f);
            DrawText(g, card.StudentName, 56f, FontStyle.Bold, Color.White, right, 272, true, 620f);
            DrawText(g, card.Grade, 32f, FontStyle.Regular, Gold, right, 342, true, 600f);
            DrawText(g, "كود الطالب " + card.StudentCode, 26f, FontStyle.Regular, Soft, right, 392, true, 600f);

            using (Pen line = new Pen(Color.FromArgb(40, Color.White), 1f))
                g.DrawLine(line, 489, 470, W - 52, 470);

            DrawText(g, TeacherLine, 26f, FontStyle.Regular, Color.White, right, 505, true, 600f);
            DrawText(g, Phones, 24f, FontStyle.Regular, Soft, right, 548, false, 600f);

            g.Restore(state);
        }

        private static void DrawText(Graphics g, string text, float size, FontStyle style, Color color,
            float right, float centerY, bool arabic, float maxWidth)
        {
            if (string.IsNullOrEmpty(text)) return;

            using (Font font = new Font("Segoe UI", size, style, GraphicsUnit.Pixel))
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Far;
                format.LineAlignment = StringAlignment.Center;
                if (arabic) format.FormatFlags = StringFormatFlags.DirectionRightToLeft;

                RectangleF box = new RectangleF(right - maxWidth, centerY - 45, maxWidth, 90);
                g.DrawString(text, font, brush, box, format);
            }
        }

        private static void DrawGlyph(Graphics g, string glyph, float size, Color color, RectangleF box)
        {
            using (Font font = new Font("Segoe UI Symbol", size, FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                g.DrawString(glyph, font, brush, box, format);
            }
        }

        private static GraphicsPath Rounded(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2;

            if (rect.Width < d || rect.Height < d)
            {
                path.AddRectangle(rect);
                return path;
            }

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Image MakeQr(string text)
        {
            try
            {
                byte[] bytes = DataConn.GenerateQRCode(text);
                if (bytes == null || bytes.Length == 0) return null;

                using (MemoryStream stream = new MemoryStream(bytes))
                using (Image image = Image.FromStream(stream))
                {
                    return new Bitmap(image);
                }
            }
            catch
            {
                return null;
            }
        }

        // ===================== الطباعة =====================

        private const float MmToUnit = 100f / 25.4f;
        private const float CardWidthMm = 86f;
        private const float CardHeightMm = 54f;

        /// <summary>معاينة طباعة لكل الطلاب في ورقة A4، 10 كروت في الصفحة.</summary>
        public static void PreviewAll()
        {
            Preview(LoadFromDatabase());
        }

        public static void Preview(List<StudentCardInfo> cards)
        {
            if (cards == null || cards.Count == 0)
            {
                MessageBox.Show("مفيش طلاب.", "تنبيه");
                return;
            }

            PrintDocument document = new PrintDocument();
            document.DocumentName = "كروت الطلاب";
            document.DefaultPageSettings.Margins = new Margins(30, 30, 30, 30);

            int next = 0;
            document.PrintPage += delegate (object s, PrintPageEventArgs e)
            {
                next = DrawPage(e, cards, next);
                e.HasMorePages = next < cards.Count;
            };

            PrintPreviewDialog preview = new PrintPreviewDialog
            {
                Document = document,
                Width = 900,
                Height = 900,
                Text = "معاينة كروت الطلاب",
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true
            };
            preview.ShowDialog();
        }

        private static int DrawPage(PrintPageEventArgs e, List<StudentCardInfo> cards, int start)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = e.MarginBounds;
            float cardWidth = CardWidthMm * MmToUnit;
            float cardHeight = CardHeightMm * MmToUnit;
            float gapX = 4 * MmToUnit;
            float gapY = 2 * MmToUnit;

            int columns = (int)((bounds.Width + gapX) / (cardWidth + gapX));
            int rows = (int)((bounds.Height + gapY) / (cardHeight + gapY));
            if (columns < 1) columns = 1;
            if (rows < 1) rows = 1;

            int perPage = columns * rows;
            int index = start;

            for (int i = 0; i < perPage && index < cards.Count; i++, index++)
            {
                int column = i % columns;
                int row = i / columns;

                float x = bounds.Right - cardWidth - column * (cardWidth + gapX);
                float y = bounds.Top + row * (cardHeight + gapY);

                GraphicsState state = g.Save();
                g.TranslateTransform(x, y);

                DrawCard(g, cardWidth, cardHeight, cards[index]);

                using (Pen guide = new Pen(Color.FromArgb(210, 210, 210), 1f))
                    g.DrawRectangle(guide, 0, 0, cardWidth, cardHeight);

                g.Restore(state);
            }

            return index;
        }

        public static List<StudentCardInfo> LoadFromDatabase()
        {
            List<StudentCardInfo> list = new List<StudentCardInfo>();

            DataTable table = DataConn.GetStudents();
            foreach (DataRow row in table.Rows)
            {
                StudentCardInfo card = new StudentCardInfo();
                card.StudentName = row["StudentName"] == DBNull.Value ? "" : Convert.ToString(row["StudentName"]);
                card.StudentCode = row["StudentCode"] == DBNull.Value ? "" : Convert.ToString(row["StudentCode"]);
                card.Grade = row["Grade"] == DBNull.Value ? "" : Convert.ToString(row["Grade"]);
                list.Add(card);
            }

            return list;
        }
    }
}

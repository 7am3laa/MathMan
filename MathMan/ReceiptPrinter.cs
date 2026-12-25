using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace MathMan
{
    /// <summary>إيصال استلام بسيط بالـ PrintDocument — من غير أي مكتبة تقارير.</summary>
    public static class ReceiptPrinter
    {
        public static void Preview(SubscriptionRow row, decimal amount, string receiptNo, string method, decimal remainingAfter)
        {
            PrintDocument doc = new PrintDocument();
            doc.DocumentName = "إيصال " + receiptNo;
            doc.PrintPage += delegate(object s, PrintPageEventArgs e)
            {
                Draw(e, row, amount, receiptNo, method, remainingAfter);
            };

            PrintPreviewDialog preview = new PrintPreviewDialog
            {
                Document = doc,
                Width = 820,
                Height = 900,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                Text = "معاينة الإيصال"
            };
            preview.ShowDialog();
        }

        private static void Draw(PrintPageEventArgs e, SubscriptionRow row, decimal amount, string receiptNo, string method, decimal remainingAfter)
        {
            Graphics g = e.Graphics;
            int left = e.MarginBounds.Left;
            int width = e.MarginBounds.Width;
            int y = e.MarginBounds.Top + 10;

            StringFormat rtl = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.DirectionRightToLeft };
            StringFormat center = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.DirectionRightToLeft };

            using (Font brand = new Font("Segoe UI", 20F, FontStyle.Bold))
            using (Font title = new Font("Segoe UI", 14F, FontStyle.Bold))
            using (Font body = new Font("Segoe UI", 11F))
            using (Font big = new Font("Segoe UI", 16F, FontStyle.Bold))
            using (Font small = new Font("Segoe UI", 9F))
            using (SolidBrush navy = new SolidBrush(UiTheme.Navy))
            using (SolidBrush gold = new SolidBrush(UiTheme.Gold))
            using (SolidBrush dark = new SolidBrush(Color.FromArgb(40, 40, 40)))
            using (SolidBrush muted = new SolidBrush(UiTheme.Muted))
            using (Pen pen = new Pen(UiTheme.Line, 1))
            using (Pen goldPen = new Pen(UiTheme.Gold, 2))
            {
                g.DrawString("MATHEMATICA", brand, navy, new RectangleF(left, y, width, 34), center);
                y += 34;
                g.DrawString("الفارس في الرياضيات", title, gold, new RectangleF(left, y, width, 26), center);
                y += 30;
                g.DrawLine(goldPen, left + width / 4, y, left + width - width / 4, y);
                y += 22;

                g.DrawString("إيصال استلام", title, navy, new RectangleF(left, y, width, 26), center);
                y += 40;

                g.DrawString("رقم الإيصال: " + receiptNo, body, dark, new RectangleF(left, y, width, 22), rtl);
                y += 24;
                g.DrawString("التاريخ: " + DateTime.Now.ToString("dd/MM/yyyy hh:mm tt"), body, dark, new RectangleF(left, y, width, 22), rtl);
                y += 24;
                g.DrawString("الطالب: " + row.StudentName, body, dark, new RectangleF(left, y, width, 22), rtl);
                y += 24;
                g.DrawString("المجموعة: " + row.GroupName, body, dark, new RectangleF(left, y, width, 22), rtl);
                y += 24;
                g.DrawString("عن شهر: " + SubsDb.MonthLabel(row.Month) + " " + row.Year, body, dark, new RectangleF(left, y, width, 22), rtl);
                y += 30;

                g.DrawLine(pen, left, y, left + width, y);
                y += 16;

                g.DrawString("المبلغ المدفوع: " + amount.ToString("N2") + " جنيه", big, navy, new RectangleF(left, y, width, 30), rtl);
                y += 34;
                g.DrawString("طريقة الدفع: " + method, body, dark, new RectangleF(left, y, width, 22), rtl);
                y += 24;
                g.DrawString("المتبقي بعد الدفعة: " + remainingAfter.ToString("N2") + " جنيه", body, dark, new RectangleF(left, y, width, 22), rtl);
                y += 30;

                g.DrawLine(pen, left, y, left + width, y);
                y += 18;

                g.DrawString("شكراً لكم — " + DateTime.Now.ToString("yyyy"), small, muted,
                    new RectangleF(left, y, width, 20), center);
            }
        }
    }
}

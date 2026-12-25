using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace MathMan
{
    /// <summary>نافذة تسجيل دفعة (كاش / فودافون كاش / إنستاباي / تحويل).</summary>
    public class PaymentDialog : Form
    {
        private readonly NumericUpDown numAmount;
        private readonly ComboBox cmbMethod;
        private readonly TextBox txtNotes;

        public decimal Amount { get { return numAmount.Value; } }
        public string Method { get { return Convert.ToString(cmbMethod.SelectedItem); } }
        public string Notes { get { return txtNotes.Text.Trim(); } }

        public PaymentDialog(SubscriptionRow row)
        {
            UiTheme.Apply(this, "تسجيل دفعة");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(460, 360);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 16, 18, 12),
                ColumnCount = 2,
                RowCount = 6
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            layout.Controls.Add(Field("الطالب"), 0, 0);
            layout.Controls.Add(Value(row.StudentName + " — " + SubsDb.MonthLabel(row.Month) + " " + row.Year), 1, 0);

            layout.Controls.Add(Field("المتبقي"), 0, 1);
            Label remaining = Value(row.Remaining.ToString("N2") + " ج");
            remaining.ForeColor = UiTheme.Danger;
            layout.Controls.Add(remaining, 1, 1);

            numAmount = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                DecimalPlaces = 2,
                Maximum = Math.Max(row.Remaining, 1000m),
                Minimum = 0m,
                Value = row.Remaining,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = UiTheme.Navy,
                TextAlign = HorizontalAlignment.Center
            };
            layout.Controls.Add(Field("المبلغ"), 0, 2);
            layout.Controls.Add(numAmount, 1, 2);

            cmbMethod = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbMethod.Items.AddRange(new object[] { "كاش", "فودافون كاش", "إنستاباي", "تحويل بنكي" });
            cmbMethod.SelectedIndex = 0;
            layout.Controls.Add(Field("طريقة الدفع"), 0, 3);
            layout.Controls.Add(cmbMethod, 1, 3);

            txtNotes = new TextBox { Dock = DockStyle.Fill };
            layout.Controls.Add(Field("ملاحظات"), 0, 4);
            layout.Controls.Add(txtNotes, 1, 4);

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 8, 0, 0)
            };

            Button ok = UiTheme.Button("تسجيل", true);
            ok.Click += delegate
            {
                if (numAmount.Value <= 0)
                {
                    MessageBox.Show("اكتب مبلغ أكبر من صفر.", "تنبيه");
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            Button cancel = UiTheme.Button("إلغاء", false);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);

            layout.Controls.Add(buttons, 0, 5);
            layout.SetColumnSpan(buttons, 2);

            Controls.Add(layout);
            CancelButton = cancel;
            AcceptButton = ok;
        }

        private static Label Field(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = UiTheme.Muted
            };
        }

        private static Label Value(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = UiTheme.Navy
            };
        }
    }

    /// <summary>نافذة تعديل مبلغ/خصم/تاريخ استحقاق، وبتُستخدم كمان في تجديد الشهر.</summary>
    public class SubEditDialog : Form
    {
        private readonly NumericUpDown numAmount;
        private readonly NumericUpDown numDiscount;
        private readonly DateTimePicker dtDue;

        public decimal Amount { get { return numAmount.Value; } }
        public decimal Discount { get { return numDiscount.Value; } }
        public DateTime DueDate { get { return dtDue.Value.Date; } }

        public SubEditDialog(decimal amount, decimal discount, DateTime dueDate, bool showDiscount)
        {
            UiTheme.Apply(this, "الاشتراك");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(440, showDiscount ? 300 : 250);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 16, 18, 12),
                ColumnCount = 2,
                RowCount = showDiscount ? 4 : 3
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            numAmount = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                DecimalPlaces = 2,
                Maximum = 1000000m,
                Minimum = 0m,
                Value = Math.Min(Math.Max(amount, 0m), 1000000m),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = UiTheme.Navy,
                TextAlign = HorizontalAlignment.Center
            };

            numDiscount = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                DecimalPlaces = 2,
                Maximum = 1000000m,
                Minimum = 0m,
                Value = Math.Min(Math.Max(discount, 0m), 1000000m),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = UiTheme.Navy,
                TextAlign = HorizontalAlignment.Center
            };

            dtDue = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, Value = dueDate };

            int row = 0;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            layout.Controls.Add(Field("المبلغ"), 0, row);
            layout.Controls.Add(numAmount, 1, row++);

            if (showDiscount)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
                layout.Controls.Add(Field("الخصم"), 0, row);
                layout.Controls.Add(numDiscount, 1, row++);
            }

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            layout.Controls.Add(Field("تاريخ الاستحقاق"), 0, row);
            layout.Controls.Add(dtDue, 1, row++);

            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 6, 0, 0)
            };

            Button ok = UiTheme.Button("حفظ", true);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };

            Button cancel = UiTheme.Button("إلغاء", false);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, row);
            layout.SetColumnSpan(buttons, 2);

            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        private static Label Field(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = UiTheme.Muted
            };
        }
    }

    /// <summary>كل الدفعات اللي اتسجلت على اشتراك واحد.</summary>
    public class PaymentsDialog : Form
    {
        public PaymentsDialog(SubscriptionRow row, DataTable payments)
        {
            UiTheme.Apply(this, "دفعات " + row.StudentName);
            ClientSize = new Size(760, 480);
            StartPosition = FormStartPosition.CenterParent;

            DataGridView grid = UiTheme.Grid();
            grid.Columns.Add("ReceiptNo", "رقم الإيصال");
            grid.Columns.Add("Amount", "المبلغ");
            grid.Columns.Add("PaidAt", "التاريخ");
            grid.Columns.Add("Method", "الطريقة");
            grid.Columns.Add("Notes", "ملاحظات");

            foreach (DataRow payment in payments.Rows)
            {
                DateTime paidAt = payment["PaymentDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(payment["PaymentDate"]);
                decimal amount = payment["Amount"] == DBNull.Value ? 0m : Convert.ToDecimal(payment["Amount"]);
                grid.Rows.Add(
                    "R" + Convert.ToInt32(payment["PaymentID"]).ToString("000000"),
                    amount.ToString("N2"),
                    paidAt == DateTime.MinValue ? "" : paidAt.ToString("dd/MM/yyyy hh:mm tt"),
                    Convert.ToString(payment["Method"]),
                    Convert.ToString(payment["Notes"]));
            }

            Label summary = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(16, 0, 16, 0),
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = UiTheme.Navy,
                BackColor = Color.White,
                Text = "المطلوب: " + (row.Amount - row.Discount).ToString("N2") +
                       " ج    •    المدفوع: " + row.Paid.ToString("N2") +
                       " ج    •    المتبقي: " + row.Remaining.ToString("N2") + " ج"
            };

            Controls.Add(grid);
            Controls.Add(summary);
        }
    }
}

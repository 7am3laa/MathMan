using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace MathMan
{
    /// <summary>
    /// شاشة الاشتراكات والمدفوعات.
    /// الافتراضات: كل طالب له اشتراك لكل شهر، والمدفوع بيتجمع من جدول Payments،
    /// فالسداد الجزئي شغال، والمتبقي = المبلغ - الخصم - المدفوع.
    /// </summary>
    public class FrmSubscriptions : Form
    {
        private ComboBox cmbMonth, cmbYear, cmbGroup;
        private TextBox txtSearch;
        private CheckBox chkDebts;
        private DataGridView grid;
        private Label lblExpected, lblPaid, lblRemaining, lblCount;
        private readonly List<SubscriptionRow> rows = new List<SubscriptionRow>();

        public FrmSubscriptions()
        {
            UiTheme.Apply(this, "الاشتراكات والمدفوعات");
            MinimumSize = new Size(980, 620);
            WindowState = FormWindowState.Maximized;
            BuildUi();
            FillFilters();
            Reload();
        }

        // ===================== الواجهة =====================

        private void BuildUi()
        {
            SuspendLayout();

            grid = UiTheme.Grid();
            BuildColumns();
            grid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0) TakePayment();
            };

            Controls.Add(grid);
            Controls.Add(BuildTotalsBar());
            Controls.Add(BuildActionsBar());
            Controls.Add(BuildFiltersBar());
            Controls.Add(UiTheme.Header("الاشتراكات والمدفوعات",
                "اشتراك كل طالب، اللي اتدفع واللي باقي، والمتأخرات"));

            ResumeLayout(true);
        }

        private void BuildColumns()
        {
            AddColumn("الطالب", "StudentName", 24);
            AddColumn("المجموعة", "GroupName", 16);
            AddColumn("الشهر", "MonthLabel", 12);
            AddColumn("المطلوب", "Amount", 11);
            AddColumn("الخصم", "Discount", 9);
            AddColumn("المدفوع", "Paid", 11);
            AddColumn("المتبقي", "Remaining", 11);
            AddColumn("الاستحقاق", "DueDate", 12);
            AddColumn("الحالة", "Status", 10);
        }

        private void AddColumn(string header, string name, int weight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.HeaderText = header;
            column.Name = name;
            column.FillWeight = weight;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            if (name == "StudentName" || name == "GroupName")
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns.Add(column);
        }

        private Control BuildFiltersBar()
        {
            FlowLayoutPanel bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = Color.White,
                Padding = new Padding(16, 11, 16, 8),
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };

            cmbMonth = new ComboBox { Width = 110, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 0, 8, 0) };
            cmbYear = new ComboBox { Width = 90, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 0, 8, 0) };
            cmbGroup = new ComboBox { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 0, 8, 0) };
            txtSearch = new TextBox { Width = 180, Margin = new Padding(0, 0, 8, 0) };
            chkDebts = new CheckBox { Text = "المتأخرات فقط", AutoSize = true, Margin = new Padding(0, 8, 8, 0), ForeColor = UiTheme.Navy };

            Button refresh = UiTheme.Button("تحديث", false);
            refresh.Click += delegate { Reload(); };

            cmbMonth.SelectedIndexChanged += delegate { if (!loading) Reload(); };
            cmbYear.SelectedIndexChanged += delegate { if (!loading) Reload(); };
            cmbGroup.SelectedIndexChanged += delegate { if (!loading) Reload(); };
            chkDebts.CheckedChanged += delegate { if (!loading) Reload(); };
            txtSearch.TextChanged += delegate { if (!loading) Reload(); };

            bar.Controls.Add(cmbMonth);
            bar.Controls.Add(UiTheme.Text("الشهر", 9.5F, FontStyle.Regular, UiTheme.Muted));
            bar.Controls.Add(cmbYear);
            bar.Controls.Add(UiTheme.Text("السنة", 9.5F, FontStyle.Regular, UiTheme.Muted));
            bar.Controls.Add(cmbGroup);
            bar.Controls.Add(UiTheme.Text("المجموعة", 9.5F, FontStyle.Regular, UiTheme.Muted));
            bar.Controls.Add(txtSearch);
            bar.Controls.Add(UiTheme.Text("بحث", 9.5F, FontStyle.Regular, UiTheme.Muted));
            bar.Controls.Add(chkDebts);
            bar.Controls.Add(refresh);
            return bar;
        }

        private Control BuildActionsBar()
        {
            FlowLayoutPanel bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 54,
                BackColor = UiTheme.PageBack,
                Padding = new Padding(16, 8, 16, 8),
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };

            Button renew = UiTheme.Button("تجديد الشهر", true);
            renew.Click += delegate { RenewMonth(); };

            Button pay = UiTheme.Button("تسجيل دفعة", false);
            pay.Click += delegate { TakePayment(); };

            Button edit = UiTheme.Button("تعديل", false);
            edit.Click += delegate { EditSelected(); };

            Button history = UiTheme.Button("الدفعات", false);
            history.Click += delegate { ShowPayments(); };

            Button fees = UiTheme.Button("أسعار الطلاب", false);
            fees.Click += delegate { OpenFees(); };

            Button remove = UiTheme.Button("حذف", false);
            remove.Click += delegate { DeleteSelected(); };

            bar.Controls.Add(renew);
            bar.Controls.Add(pay);
            bar.Controls.Add(edit);
            bar.Controls.Add(history);
            bar.Controls.Add(fees);
            bar.Controls.Add(remove);
            return bar;
        }

        private Control BuildTotalsBar()
        {
            Panel panel = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.White, Padding = new Padding(16, 12, 16, 8) };
            FlowLayoutPanel flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };

            lblExpected = UiTheme.Text("", 10.5F, FontStyle.Bold, UiTheme.Navy);
            lblPaid = UiTheme.Text("", 10.5F, FontStyle.Bold, UiTheme.Ok);
            lblRemaining = UiTheme.Text("", 10.5F, FontStyle.Bold, UiTheme.Danger);
            lblCount = UiTheme.Text("", 9.5F, FontStyle.Regular, UiTheme.Muted);

            flow.Controls.Add(lblExpected);
            flow.Controls.Add(lblPaid);
            flow.Controls.Add(lblRemaining);
            flow.Controls.Add(lblCount);
            panel.Controls.Add(flow);
            return panel;
        }

        // ===================== البيانات =====================

        private bool loading;

        private void FillFilters()
        {
            loading = true;
            try
            {
                cmbMonth.Items.Clear();
                cmbMonth.Items.Add("كل الشهور");
                for (int i = 1; i <= 12; i++) cmbMonth.Items.Add(SubsDb.MonthLabel(i));
                cmbMonth.SelectedIndex = DateTime.Today.Month;

                cmbYear.Items.Clear();
                int year = DateTime.Today.Year;
                for (int y = year - 1; y <= year + 1; y++) cmbYear.Items.Add(y.ToString());
                cmbYear.SelectedIndex = 1;

                cmbGroup.Items.Clear();
                cmbGroup.Items.Add(new GroupItem(0, "كل المجموعات"));

                try
                {
                    DataTable groups = SubsDb.GetGroups();
                    foreach (DataRow row in groups.Rows)
                    {
                        cmbGroup.Items.Add(new GroupItem(Convert.ToInt32(row["GroupID"]), Convert.ToString(row["GroupName"])));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("مش لاقي جدول المجموعات: " + ex.Message, "تنبيه",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                cmbGroup.SelectedIndex = 0;
            }
            finally
            {
                loading = false;
            }
        }

        private void Reload()
        {
            if (loading) return;

            try
            {
                Cursor = Cursors.WaitCursor;

                int month = cmbMonth.SelectedIndex;
                int year = 0;
                int.TryParse(Convert.ToString(cmbYear.SelectedItem), out year);
                GroupItem group = cmbGroup.SelectedItem as GroupItem;
                int groupId = group == null ? 0 : group.Id;

                rows.Clear();
                rows.AddRange(SubsDb.Query(year, month, groupId, txtSearch.Text.Trim(), chkDebts.Checked));

                grid.Rows.Clear();
                decimal expected = 0m, paid = 0m, remaining = 0m;

                foreach (SubscriptionRow row in rows)
                {
                    int index = grid.Rows.Add(
                        row.StudentName,
                        row.GroupName,
                        SubsDb.MonthLabel(row.Month) + " " + row.Year,
                        row.Amount.ToString("N2"),
                        row.Discount.ToString("N2"),
                        row.Paid.ToString("N2"),
                        row.Remaining.ToString("N2"),
                        row.DueDate.ToString("dd/MM/yyyy"),
                        row.Status);

                    grid.Rows[index].Tag = row;

                    if (row.Remaining > 0)
                        grid.Rows[index].Cells["Remaining"].Style.ForeColor = UiTheme.Danger;
                    else
                        grid.Rows[index].Cells["Status"].Style.ForeColor = UiTheme.Ok;

                    expected += row.Amount - row.Discount;
                    paid += row.Paid;
                    remaining += row.Remaining;
                }

                lblExpected.Text = "المتوقع: " + expected.ToString("N2") + " ج";
                lblPaid.Text = "المحصّل: " + paid.ToString("N2") + " ج";
                lblRemaining.Text = "المتبقي: " + remaining.ToString("N2") + " ج";
                lblCount.Text = "عدد الاشتراكات: " + rows.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show("مشكلة في قاعدة البيانات: " + ex.Message, "خطأ",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private SubscriptionRow Selected()
        {
            if (grid.SelectedRows.Count == 0) return null;
            return grid.SelectedRows[0].Tag as SubscriptionRow;
        }

        // ===================== العمليات =====================

        private void TakePayment()
        {
            SubscriptionRow row = Selected();
            if (row == null)
            {
                MessageBox.Show("اختار طالب من القائمة الأول.", "تنبيه");
                return;
            }

            if (row.Remaining <= 0)
            {
                MessageBox.Show("الاشتراك ده مدفوع بالكامل.", "تنبيه");
                return;
            }

            using (PaymentDialog dialog = new PaymentDialog(row))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    string receipt = SubsDb.AddPayment(row, dialog.Amount, dialog.Method, dialog.Notes);
                    decimal remainingAfter = row.Remaining - dialog.Amount;
                    Reload();

                    DialogResult print = MessageBox.Show(
                        "تم تسجيل الدفعة. رقم الإيصال: " + receipt + Environment.NewLine +
                        "تحب تطلع الإيصال؟", "تم", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

                    if (print == DialogResult.Yes)
                        ReceiptPrinter.Preview(row, dialog.Amount, receipt, dialog.Method, remainingAfter);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("مش قادر أسجل الدفعة: " + ex.Message, "خطأ",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void EditSelected()
        {
            SubscriptionRow row = Selected();
            if (row == null)
            {
                MessageBox.Show("اختار طالب من القائمة الأول.", "تنبيه");
                return;
            }

            using (SubEditDialog dialog = new SubEditDialog(row.Amount, row.Discount, row.DueDate, true))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    SubsDb.UpdateSubscription(row.SubscriptionID, dialog.Amount, dialog.Discount, dialog.DueDate, "");
                    Reload();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("مش قادر أعدّل: " + ex.Message, "خطأ",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void DeleteSelected()
        {
            SubscriptionRow row = Selected();
            if (row == null)
            {
                MessageBox.Show("اختار طالب من القائمة الأول.", "تنبيه");
                return;
            }

            DialogResult answer = MessageBox.Show("تحذف اشتراك " + row.StudentName + " لشهر " +
                SubsDb.MonthLabel(row.Month) + "؟", "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);

            if (answer != DialogResult.Yes) return;

            try
            {
                SubsDb.DeleteSubscription(row.SubscriptionID);
                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "مش هينفع", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowPayments()
        {
            SubscriptionRow row = Selected();
            if (row == null)
            {
                MessageBox.Show("اختار طالب من القائمة الأول.", "تنبيه");
                return;
            }

            try
            {
                DataTable payments = SubsDb.GetPayments(row.SubscriptionID);
                using (PaymentsDialog dialog = new PaymentsDialog(row, payments))
                    dialog.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("مش قادر أجيب الدفعات: " + ex.Message, "خطأ",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenFees()
        {
            using (FrmStudentFees dialog = new FrmStudentFees())
                dialog.ShowDialog(this);

            Reload();
        }

        private void RenewMonth()
        {
            int month = cmbMonth.SelectedIndex;
            if (month == 0)
            {
                MessageBox.Show("اختار شهر من الفلتر الأول (مش كل الشهور).", "تنبيه");
                return;
            }

            int year;
            if (!int.TryParse(Convert.ToString(cmbYear.SelectedItem), out year))
            {
                MessageBox.Show("اختار سنة.", "تنبيه");
                return;
            }

            GroupItem group = cmbGroup.SelectedItem as GroupItem;
            int groupId = group == null ? 0 : group.Id;
            string scope = groupId == 0 ? "كل الطلاب" : group.Name;

            using (SubEditDialog dialog = new SubEditDialog(0m, 0m, SubsDb.DefaultDueDate(year, month), false))
            {
                dialog.Text = "تجديد شهر " + SubsDb.MonthLabel(month) + " " + year + " - " + scope;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    int created = SubsDb.CreateMonth(groupId, year, month, dialog.Amount, dialog.DueDate);
                    Reload();

                    MessageBox.Show(
                        "تم إنشاء " + created + " اشتراك لشهر " + SubsDb.MonthLabel(month) + " " + year + "." +
                        Environment.NewLine +
                        "المبلغ الافتراضي " + dialog.Amount.ToString("N2") + " ج، وأي طالب ليه سعر خاص في شاشة أسعار الطلاب اتاخد سعره.",
                        "تم", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("مش قادر أعمل التجديد: " + ex.Message, "خطأ",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private sealed class GroupItem
        {
            public readonly int Id;
            public readonly string Name;

            public GroupItem(int id, string name) { Id = id; Name = name; }
            public override string ToString() { return Name; }
        }
    }
}

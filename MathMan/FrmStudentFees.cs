using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MathMan
{
    /// <summary>
    /// سعر كل طالب على حدة. التجديد بياخد السعر ده لو موجود،
    /// ولو الطالب سعره صفر بياخد المبلغ الافتراضي اللي بتكتبه وقت التجديد.
    /// </summary>
    public class FrmStudentFees : Form
    {
        private TextBox txtSearch;
        private NumericUpDown numBulk;
        private DataGridView grid;
        private Label lblCount;
        private readonly List<SubsDb.StudentFee> fees = new List<SubsDb.StudentFee>();

        public FrmStudentFees()
        {
            UiTheme.Apply(this, "أسعار الطلاب");
            ClientSize = new Size(900, 640);
            MinimumSize = new Size(820, 520);
            StartPosition = FormStartPosition.CenterParent;
            BuildUi();
            Reload();
        }

        private void BuildUi()
        {
            SuspendLayout();

            grid = UiTheme.Grid();
            grid.ReadOnly = false;
            grid.EditMode = DataGridViewEditMode.EditOnEnter;

            DataGridViewTextBoxColumn name = new DataGridViewTextBoxColumn();
            name.HeaderText = "الطالب";
            name.Name = "StudentName";
            name.FillWeight = 46;
            name.ReadOnly = true;
            name.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns.Add(name);

            DataGridViewTextBoxColumn grade = new DataGridViewTextBoxColumn();
            grade.HeaderText = "الصف";
            grade.Name = "Grade";
            grade.FillWeight = 20;
            grade.ReadOnly = true;
            grade.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns.Add(grade);

            DataGridViewTextBoxColumn fee = new DataGridViewTextBoxColumn();
            fee.HeaderText = "السعر الشهري";
            fee.Name = "Fee";
            fee.FillWeight = 24;
            fee.ValueType = typeof(decimal);
            fee.DefaultCellStyle.Format = "N2";
            fee.DefaultCellStyle.BackColor = Color.FromArgb(255, 251, 236);
            fee.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns.Add(fee);

            Controls.Add(grid);
            Controls.Add(BuildBar());
            Controls.Add(UiTheme.Header("أسعار الطلاب", "السعر الشهري لكل طالب — التجديد بيستخدمه تلقائي"));

            ResumeLayout(true);
        }

        private Control BuildBar()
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

            txtSearch = new TextBox { Width = 200, Margin = new Padding(0, 0, 8, 0) };
            txtSearch.TextChanged += delegate { Reload(); };

            numBulk = new NumericUpDown
            {
                Width = 110,
                DecimalPlaces = 2,
                Maximum = 1000000m,
                Minimum = 0m,
                TextAlign = HorizontalAlignment.Center,
                Margin = new Padding(0, 0, 8, 0),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };

            Button applyAll = UiTheme.Button("تطبيق على الكل", false);
            applyAll.Click += delegate { ApplyToAll(); };

            Button save = UiTheme.Button("حفظ", true);
            save.Click += delegate { Save(); };

            lblCount = UiTheme.Text("", 9.5F, FontStyle.Regular, UiTheme.Muted);

            bar.Controls.Add(txtSearch);
            bar.Controls.Add(UiTheme.Text("بحث", 9.5F, FontStyle.Regular, UiTheme.Muted));
            bar.Controls.Add(numBulk);
            bar.Controls.Add(UiTheme.Text("سعر", 9.5F, FontStyle.Regular, UiTheme.Muted));
            bar.Controls.Add(applyAll);
            bar.Controls.Add(save);
            bar.Controls.Add(lblCount);
            return bar;
        }

        private void Reload()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                fees.Clear();
                fees.AddRange(SubsDb.GetStudentFees(txtSearch == null ? "" : txtSearch.Text.Trim()));

                grid.Rows.Clear();
                foreach (SubsDb.StudentFee fee in fees)
                {
                    int index = grid.Rows.Add(fee.StudentName, fee.Grade, fee.Fee);
                    grid.Rows[index].Tag = fee;
                }

                lblCount.Text = "عدد الطلاب: " + fees.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show("مش قادر أجيب الطلاب: " + ex.Message, "خطأ",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void ApplyToAll()
        {
            if (grid.Rows.Count == 0) return;

            DialogResult answer = MessageBox.Show(
                "تحط سعر " + numBulk.Value.ToString("N2") + " ج لكل الطلاب الظاهرين؟",
                "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (answer != DialogResult.Yes) return;

            foreach (DataGridViewRow row in grid.Rows)
                row.Cells["Fee"].Value = numBulk.Value;
        }

        private void Save()
        {
            int changed = 0;

            try
            {
                Cursor = Cursors.WaitCursor;
                grid.EndEdit();

                foreach (DataGridViewRow row in grid.Rows)
                {
                    SubsDb.StudentFee fee = row.Tag as SubsDb.StudentFee;
                    if (fee == null) continue;

                    object cell = row.Cells["Fee"].Value;
                    decimal value;
                    if (cell == null || cell == DBNull.Value)
                        value = 0m;
                    else if (!decimal.TryParse(Convert.ToString(cell), out value))
                    {
                        MessageBox.Show("السعر بتاع " + fee.StudentName + " مش رقم صحيح.", "تنبيه");
                        return;
                    }

                    if (value == fee.Fee) continue;

                    SubsDb.SetStudentFee(fee.StudentID, value);
                    fee.Fee = value;
                    changed++;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("مش قادر أحفظ: " + ex.Message, "خطأ",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            MessageBox.Show(changed == 0 ? "مفيش تغييرات." : "تم حفظ " + changed + " سعر.",
                "تم", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}

using MathMan.Classes;
using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MathMan
{
    public partial class FrmAddGroups : Form
    {
        private static readonly Color Navy = Color.FromArgb(21, 48, 76);
        private static readonly Color Gold = Color.FromArgb(203, 171, 73);
        private static readonly Color PageBack = Color.FromArgb(242, 244, 248);
        private static readonly Color Muted = Color.FromArgb(110, 120, 135);
        private static readonly Color Danger = Color.FromArgb(178, 52, 52);
        private static readonly Color Success = Color.FromArgb(34, 120, 74);

        private List<GroupItem> groups = new List<GroupItem>();
        private GroupItem selected;   // null = مجموعة جديدة
        private bool bindingGrid;     // لمنع أحداث الاختيار أثناء تعبئة الجدول

        private DataGridView grid;
        private TextBox txtSearch, txtName, txtCode, txtTime;
        private Button btnSave, btnNew, btnDelete;
        private Label lblMode, lblStatus;

        public FrmAddGroups()
        {
            InitializeComponent();
            BuildUi();

            Load += FrmAddGroups_Load;
            FormClosing += (s, e) => e.Cancel = !ConfirmDiscard();
        }

        // ===================== اللوجيك =====================

        private void FrmAddGroups_Load(object sender, EventArgs e)
        {
            StartNew();
            ReloadGroups();
        }

        private bool ReloadGroups()
        {
            try
            {
                groups = GroupStore.GetAll();
                BindGrid();
                return true;
            }
            catch (Exception ex)
            {
                ShowError("تعذر تحميل المجاميع.", ex);
                SetStatus("تعذر تحميل المجاميع - اضغط F5 لإعادة المحاولة", Danger);
                return false;
            }
        }

        private void BindGrid()
        {
            string term = txtSearch.Text.Trim();
            List<GroupItem> visible = groups.Where(g => term.Length == 0 ||
                Contains(g.Name, term) || Contains(g.Code, term) || Contains(g.Time, term)).ToList();

            bindingGrid = true;
            grid.Rows.Clear();
            foreach (GroupItem g in visible)
            {
                int index = grid.Rows.Add(g.Name, g.Code, g.Time);
                grid.Rows[index].Tag = g;
            }
            HighlightSelected();
            bindingGrid = false;

            SetStatus("عدد المجاميع: " + visible.Count + " من " + groups.Count, Muted);
        }

        private static bool Contains(string text, string term)
        {
            return text.IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void HighlightSelected()
        {
            bool wasBinding = bindingGrid;
            bindingGrid = true;

            grid.CurrentCell = null;
            grid.ClearSelection();
            if (selected != null)
            {
                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (((GroupItem)row.Tag).Id != selected.Id) continue;
                    grid.CurrentCell = row.Cells[0];
                    row.Selected = true;
                    break;
                }
            }

            bindingGrid = wasBinding;
        }

        private void Grid_SelectionChanged(object sender, EventArgs e)
        {
            if (bindingGrid || grid.SelectedRows.Count == 0) return;

            GroupItem item = (GroupItem)grid.SelectedRows[0].Tag;
            if (selected != null && selected.Id == item.Id) return;

            if (!ConfirmDiscard())
            {
                // نرجع للاختيار السابق بعد انتهاء حدث الجدول
                BeginInvoke(new Action(HighlightSelected));
                return;
            }

            ShowInEditor(item);
        }

        private void ShowInEditor(GroupItem item)
        {
            selected = item;
            txtName.Text = item == null ? "" : item.Name;
            txtCode.Text = item == null ? "" : item.Code;
            txtTime.Text = item == null ? "" : item.Time;

            bool editing = item != null;
            lblMode.Text = editing ? "تعديل مجموعة" : "مجموعة جديدة";
            btnSave.Text = editing ? "حفظ التعديلات" : "إضافة المجموعة";
            btnDelete.Enabled = editing;
        }

        private void StartNew()
        {
            ShowInEditor(null);
            HighlightSelected();
            txtName.Focus();
        }

        private bool IsDirty()
        {
            return txtName.Text.Trim() != (selected == null ? "" : selected.Name.Trim())
                || txtCode.Text.Trim() != (selected == null ? "" : selected.Code.Trim())
                || txtTime.Text.Trim() != (selected == null ? "" : selected.Time.Trim());
        }

        private bool ConfirmDiscard()
        {
            return !IsDirty() || Ask("توجد بيانات غير محفوظة. هل تريد تجاهلها؟");
        }

        private void Save()
        {
            GroupItem item = new GroupItem
            {
                Id = selected == null ? 0 : selected.Id,
                Name = txtName.Text.Trim(),
                Code = txtCode.Text.Trim(),
                Time = txtTime.Text.Trim()
            };

            if (item.Name.Length == 0) { Warn("برجاء إدخال اسم المجموعة", txtName); return; }
            if (item.Code.Length == 0) { Warn("برجاء إدخال كود المجموعة", txtCode); return; }

            try
            {
                // نقرأ من جديد حتى يكون فحص التكرار على أحدث بيانات
                bool duplicate = GroupStore.GetAll().Any(g => g.Id != item.Id &&
                    string.Equals(g.Code.Trim(), item.Code, StringComparison.OrdinalIgnoreCase));
                if (duplicate) { Warn("هذا الكود مستخدم لمجموعة أخرى", txtCode); return; }

                bool isNew = selected == null;
                if (isNew)
                {
                    GroupStore.Add(item);
                }
                else if (!GroupStore.Update(item, selected.Code.Trim()))
                {
                    Warn("المجموعة لم تعد موجودة", txtName);
                    selected = null;
                    ReloadGroups();
                    return;
                }

                txtSearch.Clear();
                if (isNew) StartNew(); else ShowInEditor(item);

                if (ReloadGroups())
                    SetStatus(isNew ? "✔ تم تسجيل المجموعة بنجاح" : "✔ تم حفظ التعديلات", Success);
            }
            catch (Exception ex)
            {
                ShowError("حدث خطأ أثناء الحفظ.", ex);
            }
        }

        private void DeleteSelected()
        {
            if (selected == null) return;
            try
            {
                int students = GroupStore.StudentsBlockingDelete(selected.Id, selected.Code.Trim());
                if (students > 0)
                {
                    SetStatus("لا يمكن الحذف: المجموعة بها " + students + " طالب. انقلهم أولاً.", Danger);
                    return;
                }
            }
            catch (Exception ex)
            {
                ShowError("تعذر فحص طلاب المجموعة.", ex);
                return;
            }

            if (!Ask("هل أنت متأكد من حذف المجموعة \"" + selected.Name + "\"؟")) return;

            try
            {
                bool deleted = GroupStore.Delete(selected.Id);
                StartNew();
                if (ReloadGroups())
                    SetStatus(deleted ? "✔ تم حذف المجموعة" : "المجموعة كانت محذوفة بالفعل",
                        deleted ? Success : Muted);
            }
            catch (Exception ex)
            {
                ShowError("تعذر حذف المجموعة.", ex);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.S:
                    Save();
                    return true;
                case Keys.Control | Keys.N:
                    if (ConfirmDiscard()) StartNew();
                    return true;
                case Keys.F5:
                    ReloadGroups();
                    return true;
                case Keys.Escape:
                    Close();
                    return true;
                case Keys.Enter:
                    if (txtName.Focused || txtCode.Focused || txtTime.Focused) { Save(); return true; }
                    break;
                case Keys.Delete:
                    if (grid.Focused) { DeleteSelected(); return true; }
                    break;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ===================== الرسائل =====================

        private void SetStatus(string text, Color color)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = color;
        }

        private void Warn(string message, Control focus)
        {
            SetStatus(message, Danger);
            focus.Focus();
        }

        private bool Ask(string question)
        {
            return MessageBox.Show(this, question, "تأكيد", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign) == DialogResult.Yes;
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
            Controls.Add(BuildList());
            Controls.Add(BuildStatusBar());
            Controls.Add(BuildEditor());
            Controls.Add(BuildHeader());
            ResumeLayout(true);
        }

        private Control BuildHeader()
        {
            return new Label
            {
                Text = "المجاميع والمواعيد",
                Dock = DockStyle.Top,
                Height = 70,
                Padding = new Padding(20, 0, 20, 0),
                BackColor = Navy,
                ForeColor = Gold,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft // مع RightToLeft تظهر على اليمين
            };
        }

        private Control BuildStatusBar()
        {
            lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 32,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.5F),
                TextAlign = ContentAlignment.MiddleCenter
            };
            return lblStatus;
        }

        private Control BuildEditor()
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 340,
                Padding = new Padding(22, 16, 22, 16),
                BackColor = Color.White
            };

            lblMode = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Navy
            };
            txtName = MakeTextBox(0);
            txtCode = MakeTextBox(1);
            txtTime = MakeTextBox(2);

            btnSave = MakeButton("إضافة المجموعة", Navy, Color.White, 3);
            btnNew = MakeButton("جديد", PageBack, Navy, 4);
            btnDelete = MakeButton("حذف", Color.White, Danger, 5);
            btnSave.Click += (s, e) => Save();
            btnNew.Click += (s, e) => { if (ConfirmDiscard()) StartNew(); };
            btnDelete.Click += (s, e) => DeleteSelected();

            // من أعلى لأسفل
            Control[] rows =
            {
                lblMode,
                MakeCaption("الصف / اسم المجموعة"), txtName,
                MakeCaption("كود المجموعة"), txtCode,
                MakeCaption("مواعيد المجموعة"), txtTime,
                Spacer(24), btnSave,
                Spacer(8), btnNew,
                Spacer(8), btnDelete
            };
            // مع Dock=Top نضيف بالعكس
            for (int i = rows.Length - 1; i >= 0; i--)
                panel.Controls.Add(rows[i]);

            return panel;
        }

        private Control BuildList()
        {
            Panel panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = PageBack };

            txtSearch = MakeTextBox(6);
            txtSearch.TextChanged += (s, e) => BindGrid();

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                TabIndex = 7,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.Gainsboro,
                EnableHeadersVisualStyles = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 42,
                Font = new Font("Segoe UI", 11F)
            };
            grid.RowTemplate.Height = 38;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            grid.DefaultCellStyle.SelectionBackColor = Gold;
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.AlternatingRowsDefaultCellStyle.BackColor = PageBack;
            grid.Columns.Add("name", "المجموعة");
            grid.Columns.Add("code", "الكود");
            grid.Columns.Add("time", "المواعيد");
            grid.Columns["name"].FillWeight = 40;
            grid.Columns["code"].FillWeight = 20;
            grid.Columns["time"].FillWeight = 40;
            grid.SelectionChanged += Grid_SelectionChanged;

            panel.Controls.Add(grid);
            panel.Controls.Add(Spacer(10));
            panel.Controls.Add(txtSearch);
            panel.Controls.Add(MakeCaption("بحث بالاسم أو الكود أو الموعد"));
            return panel;
        }

        private void FrmAddGroups_Load_1(object sender, EventArgs e)
        {

        }

        private static TextBox MakeTextBox(int tabIndex)
        {
            return new TextBox
            {
                Dock = DockStyle.Top,
                TabIndex = tabIndex,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 12F)
            };
        }

        private static Label MakeCaption(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 34,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Muted,
                TextAlign = ContentAlignment.BottomLeft
            };
        }

        private static Button MakeButton(string text, Color back, Color fore, int tabIndex)
        {
            Button button = new Button
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 46,
                TabIndex = tabIndex,
                BackColor = back,
                ForeColor = fore,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderColor = fore == Color.White ? back : fore;
            return button;
        }

        private static Panel Spacer(int height)
        {
            return new Panel { Dock = DockStyle.Top, Height = height };
        }

        // ===================== البيانات =====================

        private class GroupItem
        {
            public int Id;
            public string Code, Name, Time;
        }

        private static class GroupStore
        {
            public static List<GroupItem> GetAll()
            {
                List<GroupItem> list = new List<GroupItem>();
                using (OleDbConnection conn = new OleDbConnection(db.ConnectionString))
                using (OleDbCommand cmd = new OleDbCommand(
                    "SELECT ID, GroupCode, GroupNm, GroupTime FROM Groups ORDER BY GroupNm", conn))
                {
                    conn.Open();
                    using (OleDbDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new GroupItem
                            {
                                Id = Convert.ToInt32(reader["ID"]),
                                Code = reader["GroupCode"].ToString(),
                                Name = reader["GroupNm"].ToString(),
                                Time = reader["GroupTime"].ToString()
                            });
                        }
                    }
                }
                return list;
            }

            public static void Add(GroupItem g)
            {
                Execute("INSERT INTO Groups (GroupCode, GroupNm, GroupTime) VALUES (?, ?, ?)",
                    Text(g.Code), Text(g.Name), Text(g.Time));
            }

            // تعديل المجموعة ونقل طلابها للكود الجديد في عملية واحدة
            public static bool Update(GroupItem g, string oldCode)
            {
                using (OleDbConnection conn = new OleDbConnection(db.ConnectionString))
                {
                    conn.Open();
                    using (OleDbTransaction tx = conn.BeginTransaction())
                    {
                        bool moveStudents = oldCode.Length > 0 && oldCode != g.Code &&
                            !CodeUsedByOther(conn, tx, g.Id, oldCode);

                        // ترتيب المعاملات مهم مع OleDb
                        using (OleDbCommand cmd = new OleDbCommand(
                            "UPDATE Groups SET GroupCode = ?, GroupNm = ?, GroupTime = ? WHERE ID = ?", conn, tx))
                        {
                            cmd.Parameters.AddRange(new[] { Text(g.Code), Text(g.Name), Text(g.Time), Number(g.Id) });
                            if (cmd.ExecuteNonQuery() == 0) return false;
                        }

                        if (moveStudents)
                        {
                            using (OleDbCommand cmd = new OleDbCommand(
                                "UPDATE Students SET Grade = ? WHERE Grade = ?", conn, tx))
                            {
                                cmd.Parameters.AddRange(new[] { Text(g.Code), Text(oldCode) });
                                cmd.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        return true;
                    }
                }
            }

            // عدد الطلاب المرتبطين بالكود (صفر لو الكود مكرر في مجموعة أخرى)
            public static int StudentsBlockingDelete(int id, string code)
            {
                if (code.Length == 0) return 0;

                using (OleDbConnection conn = new OleDbConnection(db.ConnectionString))
                {
                    conn.Open();
                    if (CodeUsedByOther(conn, null, id, code)) return 0;

                    using (OleDbCommand cmd = new OleDbCommand("SELECT COUNT(*) FROM Students WHERE Grade = ?", conn))
                    {
                        cmd.Parameters.Add(Text(code));
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }

            private static bool CodeUsedByOther(OleDbConnection conn, OleDbTransaction tx, int id, string code)
            {
                using (OleDbCommand cmd = new OleDbCommand("SELECT ID, GroupCode FROM Groups", conn, tx))
                using (OleDbDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (Convert.ToInt32(reader["ID"]) != id && string.Equals(
                            reader["GroupCode"].ToString().Trim(), code, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
                return false;
            }

            public static bool Delete(int id)
            {
                return Execute("DELETE FROM Groups WHERE ID = ?", Number(id)) > 0;
            }

            private static OleDbParameter Text(string value)
            {
                return new OleDbParameter("?", OleDbType.VarWChar) { Value = value };
            }

            private static OleDbParameter Number(int value)
            {
                return new OleDbParameter("?", OleDbType.Integer) { Value = value };
            }

            private static int Execute(string sql, params OleDbParameter[] parameters)
            {
                using (OleDbConnection conn = new OleDbConnection(db.ConnectionString))
                using (OleDbCommand cmd = new OleDbCommand(sql, conn))
                {
                    cmd.Parameters.AddRange(parameters);
                    conn.Open();
                    return cmd.ExecuteNonQuery();
                }
            }
        }
    }
}

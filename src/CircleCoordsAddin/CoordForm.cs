using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace CircleCoords
{
    /// <summary>Hop thoai tuy chon cho lenh TOADOTAM (tao bang code, khong can Designer).</summary>
    public class CoordForm : Form
    {
        private readonly RadioButton rbRows;
        private readonly RadioButton rbCols;
        private readonly RadioButton rbManual;
        private readonly ComboBox cbUcs;
        private readonly ComboBox cbUnit;
        private readonly TextBox tbTol;
        private readonly NumericUpDown nudStart;
        private readonly TextBox tbPrefix;
        private readonly CheckBox chkUcsCols;
        private readonly CheckBox chkLabel;
        private readonly TextBox tbTextH;
        private readonly ComboBox cbLayer;

        // Ket qua
        public SortMode Mode { get; private set; }
        public UcsOption SelectedUcs { get; private set; }
        public double UnitToMm { get; private set; }
        public double Tolerance { get; private set; }
        public int StartNumber { get; private set; }
        public string Prefix { get; private set; }
        public bool IncludeUcsColumns { get; private set; }
        public bool LabelInDrawing { get; private set; }
        public double TextHeight { get; private set; }
        public string LeaderLayer { get; private set; }

        private static readonly (string Name, double ToMm)[] Units =
        {
            ("mm", 1.0), ("cm", 10.0), ("m", 1000.0), ("inch", 25.4), ("feet", 304.8)
        };

        public CoordForm(List<UcsOption> ucsList, int defaultUcs, int insUnits, double minRadius, int count,
                         List<string> layers, string currentLayer, double defaultTextHeight)
        {
            Text = "Toạ độ tâm đường tròn → Excel";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(460, 430);

            int y = 12;
            var lblCount = new Label
            {
                Text = count > 0 ? $"Đã chọn {count} đường tròn." : "Chưa chọn đường tròn nào – chỉ pick bằng tay.",
                Location = new Point(14, y), AutoSize = true, Font = new Font(Font, FontStyle.Bold)
            };
            Controls.Add(lblCount);
            y += 28;

            // --- Thu tu ---
            var gbSort = new GroupBox { Text = "Thứ tự đánh số", Location = new Point(12, y), Size = new Size(436, 134) };
            rbRows = new RadioButton
            {
                Text = "Trên → Dưới, Trái → Phải   (theo hàng: hàng trên cùng trước,\n    trong mỗi hàng đánh từ trái sang phải)",
                Location = new Point(12, 20), Size = new Size(415, 34), Checked = true
            };
            rbCols = new RadioButton
            {
                Text = "Trái → Phải, Trên → Dưới   (theo cột: cột bên trái trước,\n    trong mỗi cột đánh từ trên xuống dưới)",
                Location = new Point(12, 56), Size = new Size(415, 34)
            };
            rbManual = new RadioButton
            {
                Text = "Pick bằng tay: click chọn từng đường tròn theo thứ tự, tự lấy\n    tâm  (U = bỏ đường tròn vừa chọn, Enter = xong)",
                Location = new Point(12, 92), Size = new Size(415, 34)
            };
            gbSort.Controls.Add(rbRows); gbSort.Controls.Add(rbCols); gbSort.Controls.Add(rbManual);
            if (count == 0)
            {
                rbRows.Enabled = false; rbCols.Enabled = false; rbManual.Checked = true;
            }
            Controls.Add(gbSort);
            y += 144;

            // --- UCS ---
            Controls.Add(new Label { Text = "Lấy toạ độ & sắp xếp theo UCS:", Location = new Point(14, y + 3), AutoSize = true });
            cbUcs = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(220, y), Width = 228 };
            foreach (var u in ucsList) cbUcs.Items.Add(u);
            cbUcs.SelectedIndex = Math.Max(0, Math.Min(defaultUcs, ucsList.Count - 1));
            Controls.Add(cbUcs);
            y += 32;

            // --- Don vi ---
            Controls.Add(new Label { Text = "Đơn vị bản vẽ (xuất ra mm):", Location = new Point(14, y + 3), AutoSize = true });
            cbUnit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(220, y), Width = 100 };
            foreach (var u in Units) cbUnit.Items.Add(u.Name);
            cbUnit.SelectedIndex = UnitIndexFromInsUnits(insUnits);
            Controls.Add(cbUnit);
            y += 32;

            // --- Dung sai ---
            Controls.Add(new Label { Text = "Dung sai gom hàng/cột (đv bản vẽ):", Location = new Point(14, y + 3), AutoSize = true });
            tbTol = new TextBox { Location = new Point(220, y), Width = 100, Text = Fmt(minRadius) };
            rbManual.CheckedChanged += (s, e) => tbTol.Enabled = !rbManual.Checked;
            tbTol.Enabled = !rbManual.Checked;
            Controls.Add(tbTol);
            Controls.Add(new Label
            {
                Text = "Các tâm lệch nhau ≤ giá trị này được coi là cùng hàng/cột.",
                Location = new Point(14, y + 26), AutoSize = true, ForeColor = SystemColors.GrayText
            });
            y += 52;

            // --- STT bat dau ---
            Controls.Add(new Label { Text = "Số thứ tự bắt đầu:", Location = new Point(14, y + 3), AutoSize = true });
            nudStart = new NumericUpDown { Location = new Point(220, y), Width = 100, Minimum = 0, Maximum = 1000000, Value = 1 };
            Controls.Add(nudStart);
            y += 32;

            // --- Tien to ---
            Controls.Add(new Label { Text = "Tiền tố trước số thứ tự:", Location = new Point(14, y + 3), AutoSize = true });
            tbPrefix = new TextBox { Location = new Point(220, y), Width = 100, Text = "" };
            Controls.Add(tbPrefix);
            var lblPrefixEx = new Label { Location = new Point(326, y + 3), AutoSize = true, ForeColor = SystemColors.GrayText, Text = "VD: 1, 2, 3…" };
            Controls.Add(lblPrefixEx);
            EventHandler upd = (s, e) =>
            {
                int st = (int)nudStart.Value;
                lblPrefixEx.Text = $"VD: {tbPrefix.Text}{st}, {tbPrefix.Text}{st + 1}, …";
            };
            tbPrefix.TextChanged += upd; nudStart.ValueChanged += upd; upd(null, EventArgs.Empty);
            y += 34;

            // --- Tuy chon ---
            chkUcsCols = new CheckBox
            {
                Text = "Xuất kèm cột X, Y theo UCS đã chọn (ngoài X, Y theo WCS)",
                Location = new Point(14, y), AutoSize = true, Checked = true
            };
            Controls.Add(chkUcsCols);
            y += 26;

            // --- Leader ---
            var gbLeader = new GroupBox { Location = new Point(12, y), Size = new Size(436, 86) };
            chkLabel = new CheckBox
            {
                Text = "Tạo leader chỉ vào tâm đường tròn (nội dung = STT)",
                Location = new Point(10, 0), AutoSize = true, Checked = true, BackColor = SystemColors.Control
            };
            gbLeader.Controls.Add(chkLabel);

            gbLeader.Controls.Add(new Label { Text = "Layer leader:", Location = new Point(12, 26), AutoSize = true });
            cbLayer = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Location = new Point(208, 23), Width = 216 };
            foreach (var l in layers) cbLayer.Items.Add(l);
            cbLayer.Text = currentLayer;
            gbLeader.Controls.Add(cbLayer);

            gbLeader.Controls.Add(new Label { Text = "Chiều cao chữ leader:", Location = new Point(12, 56), AutoSize = true });
            tbTextH = new TextBox { Location = new Point(208, 53), Width = 80, Text = Fmt(defaultTextHeight) };
            gbLeader.Controls.Add(tbTextH);
            gbLeader.Controls.Add(new Label { Text = "(đv bản vẽ)", Location = new Point(294, 56), AutoSize = true, ForeColor = SystemColors.GrayText });

            chkLabel.CheckedChanged += (s, e) => { tbTextH.Enabled = chkLabel.Checked; cbLayer.Enabled = chkLabel.Checked; };
            Controls.Add(gbLeader);
            y += 100;

            // --- Nut ---
            var btnOk = new Button { Text = "Xuất Excel", Location = new Point(262, y), Size = new Size(90, 28) };
            var btnCancel = new Button { Text = "Huỷ", Location = new Point(358, y), Size = new Size(90, 28), DialogResult = DialogResult.Cancel };
            btnOk.Click += OnOk;
            Controls.Add(btnOk); Controls.Add(btnCancel);
            AcceptButton = btnOk; CancelButton = btnCancel;
            ClientSize = new Size(460, y + 42);
        }

        private void OnOk(object sender, EventArgs e)
        {
            double tol = 0;
            if (!rbManual.Checked && (!TryParse(tbTol.Text, out tol) || tol < 0))
            {
                MessageBox.Show(this, "Dung sai không hợp lệ.", Text); tbTol.Focus(); return;
            }
            double th = 0;
            if (chkLabel.Checked && (!TryParse(tbTextH.Text, out th) || th <= 0))
            {
                MessageBox.Show(this, "Chiều cao chữ không hợp lệ.", Text); tbTextH.Focus(); return;
            }
            string layer = (cbLayer.Text ?? "").Trim();
            if (chkLabel.Checked && !IsValidLayerName(layer))
            {
                MessageBox.Show(this, "Tên layer không hợp lệ.", Text); cbLayer.Focus(); return;
            }

            Mode = rbManual.Checked ? SortMode.Manual
                 : rbRows.Checked ? SortMode.TopBottom_LeftRight : SortMode.LeftRight_TopBottom;
            SelectedUcs = (UcsOption)cbUcs.SelectedItem;
            UnitToMm = Units[cbUnit.SelectedIndex].ToMm;
            Tolerance = tol;
            StartNumber = (int)nudStart.Value;
            Prefix = tbPrefix.Text ?? "";
            IncludeUcsColumns = chkUcsCols.Checked;
            LabelInDrawing = chkLabel.Checked;
            TextHeight = th;
            LeaderLayer = layer;

            DialogResult = DialogResult.OK;
            Close();
        }

        private static bool IsValidLayerName(string n)
        {
            if (string.IsNullOrWhiteSpace(n) || n.Length > 255) return false;
            return n.IndexOfAny("<>/\\\":;?*|,=`".ToCharArray()) < 0;
        }

        private static int UnitIndexFromInsUnits(int ins)
        {
            switch (ins)
            {
                case 5: return 1;  // cm
                case 6: return 2;  // m
                case 1: return 3;  // inch
                case 2: return 4;  // feet
                default: return 0; // mm hoac chua dat
            }
        }

        private static string Fmt(double v) => Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);

        private static bool TryParse(string s, out double v)
        {
            s = (s ?? "").Trim();
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)
                || double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out v);
        }
    }
}

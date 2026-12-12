using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Colors;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace Caddin
{
    // Class chứa dữ liệu cho mỗi dòng trong bảng Layer
    public class LayerItem
    {
        public bool IsSelected { get; set; }
        public string LayerName { get; set; }
    }

    public partial class HatchUI : Window
    {
        public ObservableCollection<LayerItem> FilteredLayers { get; set; }

        public HatchUI()
        {
            InitializeComponent();
            
            FilteredLayers = new ObservableCollection<LayerItem>();
            lvLayers.ItemsSource = FilteredLayers; 

            // Gán sự kiện cho các nút bấm
            btnFilter.Click += BtnFilter_Click;
            btnHatch.Click += BtnHatch_Click;
        }

        // ==========================================
        // 1. CHỨC NĂNG FILTER: LẤY LAYER TỪ BẢN VẼ
        // ==========================================
        private void BtnFilter_Click(object sender, RoutedEventArgs e)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            // Ẩn bảng giao diện để người dùng dễ quét chuột
            this.Hide();

            PromptSelectionOptions pso = new PromptSelectionOptions();
            pso.MessageForAdding = "\nQuét chọn các đối tượng để lấy Layer: ";
            PromptSelectionResult psr = ed.GetSelection(pso);

            if (psr.Status == PromptStatus.OK)
            {
                using (Transaction tr = doc.TransactionManager.StartTransaction())
                {
                    foreach (SelectedObject so in psr.Value)
                    {
                        Entity ent = tr.GetObject(so.ObjectId, OpenMode.ForRead) as Entity;
                        if (ent != null)
                        {
                            string layerName = ent.Layer;
                            // Kiểm tra xem layer đã có trong danh sách chưa, nếu chưa thì Add (mặc định chọn)
                            if (!FilteredLayers.Any(l => l.LayerName == layerName))
                            {
                                FilteredLayers.Add(new LayerItem { LayerName = layerName, IsSelected = true });
                            }
                        }
                    }
                    tr.Commit();
                }
            }

            // Hiện lại bảng giao diện sau khi quét xong
            this.Show();
        }

        // ==========================================
        // 2. CHỨC NĂNG HATCH & TÔ VÀNG ĐỐI TƯỢNG HỞ
        // ==========================================
        private void BtnHatch_Click(object sender, RoutedEventArgs e)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // Lấy danh sách các layer đang được đánh dấu Checkbox
            var selectedLayers = FilteredLayers.Where(l => l.IsSelected).Select(l => l.LayerName).ToArray();
            
            if (selectedLayers.Length == 0)
            {
                MessageBox.Show("Vui lòng tích chọn ít nhất 1 Layer để Hatch!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Lấy mẫu Hatch từ ComboBox (Đảm bảo XAML của bạn có ComboBox tên là cmbHatchPattern)
            // Lấy mẫu Hatch từ ComboBox
            string patternName = "SOLID"; 
            double patternScale = 1.0; // Khởi tạo Scale mặc định

           // Dựa theo cấu hình XAML trước đó: 0 là Beton, 1 là Steel, 2 là Solid 
            if (cmbHatchPattern.SelectedIndex == 0) 
                {
                    patternName = "ANSI31"; // Beton
                    patternScale = 0.5;      // Set Linetype scale = 0.5
                }
            else if (cmbHatchPattern.SelectedIndex == 1) 
                {
                    patternName = "ANSI31";  // Steel
                    patternScale = 0.25;     // Set Linetype scale = 0.25
                }
            else if (cmbHatchPattern.SelectedIndex == 2) 
                {
                    patternName = "SOLID";   // Solid
                    patternScale = 1.0;      // Solid không bị ảnh hưởng bởi scale
                }

            // Tạo bộ lọc: Chỉ chọn các đối tượng thuộc những Layer đã tích
            string layerNamesStr = string.Join(",", selectedLayers);
            TypedValue[] tvs = new TypedValue[] { new TypedValue((int)DxfCode.LayerName, layerNamesStr) };
            SelectionFilter filter = new SelectionFilter(tvs);
            
            PromptSelectionResult psr = ed.SelectAll(filter);
            if (psr.Status != PromptStatus.OK)
            {
                MessageBox.Show("Không tìm thấy đối tượng nào thuộc các Layer đã chọn trên bản vẽ.");
                return;
            }

            // Bắt đầu khóa bản vẽ và chạy vòng lặp xử lý
            using (DocumentLock docLock = doc.LockDocument())
            {
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    int hatchedCount = 0;
                    int openCount = 0;

                    foreach (SelectedObject so in psr.Value)
                    {
                        Entity ent = tr.GetObject(so.ObjectId, OpenMode.ForWrite) as Entity;
                        if (ent == null) continue;

                        bool isClosed = false;

                        // Kiểm tra tính chất đóng/hở của đối tượng
                        if (ent is Polyline poly) isClosed = poly.Closed;
                        else if (ent is Polyline2d poly2d) isClosed = poly2d.Closed;
                        else if (ent is Circle || ent is Ellipse) isClosed = true;

                        if (isClosed)
                        {
                            try
                            {
                                // Tạo Hatch cho đối tượng kín
                                Hatch hatch = new Hatch();
                                btr.AppendEntity(hatch);
                                tr.AddNewlyCreatedDBObject(hatch, true);

                                hatch.SetDatabaseDefaults();
                                hatch.SetHatchPattern(HatchPatternType.PreDefined, patternName);
                                hatch.PatternScale = patternScale; // <--- DÒNG BẠN CẦN THÊM VÀO ĐÂY
                                hatch.LinetypeScale = patternScale;
                                hatch.Associative = true;

                                ObjectIdCollection ids = new ObjectIdCollection { ent.ObjectId };
                                hatch.AppendLoop(HatchLoopTypes.Default, ids);
                                hatch.EvaluateHatch(true);

                            }
                            catch { /* Bỏ qua nếu có lỗi hình học không thể Hatch */ }
                        }
                        else
                        {
                            // Nếu hở: Đổi sang màu vàng (ColorIndex = 2)
                            ent.ColorIndex = 2;
                            openCount++;
                        }
                    }
                    tr.Commit();
                    
                    MessageBox.Show($"Hoàn thành!\n- Đã Hatch: {hatchedCount} đối tượng kín.\n- Highlight vàng: {openCount} đối tượng hở.", "Kết quả");
                }
            }
        }
    }
}
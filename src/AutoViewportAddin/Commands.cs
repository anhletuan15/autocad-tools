using System;
using System.Collections.Generic;
using System.Windows;          // Thư viện vẽ giao diện Window
using System.Windows.Controls; // Thư viện ListBox, TextBlock
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoViewportAddin
{
    public class Commands
    {
        [CommandMethod("LO")]
        public void LayoutViewportCommand()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            Matrix3d ucs = ed.CurrentUserCoordinateSystem;
            ViewTableRecord view = ed.GetCurrentView();

            // --- BƯỚC 1: QUÉT CHỌN VÙNG BÊN MODEL ---
            PromptPointOptions ppo1 = new PromptPointOptions("\nChọn góc thứ nhất của khung bao quanh đối tượng: ");
            PromptPointResult ppr1 = ed.GetPoint(ppo1);
            if (ppr1.Status != PromptStatus.OK) return;

            PromptCornerOptions ppo2 = new PromptCornerOptions("\nChọn góc đối diện: ", ppr1.Value);
            PromptPointResult ppr2 = ed.GetCorner(ppo2);
            if (ppr2.Status != PromptStatus.OK) return;

            Point3d pt1Ucs = ppr1.Value;
            Point3d pt2Ucs = ppr2.Value;

            double width = Math.Abs(pt2Ucs.X - pt1Ucs.X);
            double height = Math.Abs(pt2Ucs.Y - pt1Ucs.Y);

            Point3d centerUcs = new Point3d((pt1Ucs.X + pt2Ucs.X) / 2.0, (pt1Ucs.Y + pt2Ucs.Y) / 2.0, (pt1Ucs.Z + pt2Ucs.Z) / 2.0);
            Point3d centerWcs = centerUcs.TransformBy(ucs);

            // --- BƯỚC 1.5: NHẬP TỶ LỆ BẢN VẼ ---
            PromptDoubleOptions pdo = new PromptDoubleOptions("\nNhập mẫu số tỷ lệ bản vẽ (Ví dụ: gõ 100 cho tỷ lệ 1:100, 50 cho 1:50) <100>: ");
            pdo.DefaultValue = 100.0; 
            pdo.AllowZero = false;
            pdo.AllowNegative = false;
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            if (pdr.Status != PromptStatus.OK) return;
            
            double scale = pdr.Value;
            double paperWidth = width / scale;
            double paperHeight = height / scale;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                // --- BƯỚC 2: LỌC VÀ HIỂN THỊ BẢNG CHỌN LAYOUT ---
                List<string> layoutNames = new List<string>();
                DBDictionary layoutDict = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
                
                foreach (DBDictionaryEntry entry in layoutDict)
                {
                    if (entry.Key != "Model")
                    {
                        layoutNames.Add(entry.Key);
                    }
                }
                
                if (layoutNames.Count == 0)
                {
                    ed.WriteMessage("\nBản vẽ hiện tại chưa có Layout nào!");
                    return;
                }
                
                layoutNames.Sort();

                // TẠO GIAO DIỆN BẢNG CHỌN (UI) BẰNG CODE C# THUẦN TÚY
                Window win = new Window();
                win.Title = "Chọn Layout đích";
                win.Width = 300;
                win.Height = 350;
                win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                win.Topmost = true; // Luôn nổi trên AutoCAD

                Grid grid = new Grid();
                grid.Margin = new Thickness(15);
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

                TextBlock txtTitle = new TextBlock();
                txtTitle.Text = "Nháy đúp (Double-click) vào Layout để chọn:";
                txtTitle.FontWeight = FontWeights.Bold;
                txtTitle.Margin = new Thickness(0, 0, 0, 10);
                Grid.SetRow(txtTitle, 0);

                ListBox lstLayouts = new ListBox();
                lstLayouts.ItemsSource = layoutNames;
                Grid.SetRow(lstLayouts, 1);

                string targetLayout = null;

                // Gắn sự kiện Double-click cho danh sách Layout
                lstLayouts.MouseDoubleClick += (s, e) =>
                {
                    if (lstLayouts.SelectedItem != null)
                    {
                        targetLayout = lstLayouts.SelectedItem.ToString();
                        win.DialogResult = true;
                        win.Close(); // Tự động đóng bảng sau khi click đúp
                    }
                };

                grid.Children.Add(txtTitle);
                grid.Children.Add(lstLayouts);
                win.Content = grid;

                // Hiển thị bảng và chờ người dùng thao tác
                bool? dialogResult = Application.ShowModalWindow(win);

                // Nếu người dùng bấm X tắt bảng thay vì chọn Layout
                if (dialogResult != true || string.IsNullOrEmpty(targetLayout))
                {
                    ed.WriteMessage("\nĐã hủy lệnh tạo Viewport.");
                    return;
                }

                // Chuyển tab sang layout đã chọn
                LayoutManager lm = LayoutManager.Current;
                lm.CurrentLayout = targetLayout;

                // --- BƯỚC 3: ĐẶT VIEWPORT BÊN LAYOUT ---
                PromptPointOptions ppo3 = new PromptPointOptions($"\nĐã chuyển sang {targetLayout}. Click 1 điểm để đặt tâm khung nhìn MV: ");
                PromptPointResult ppr3 = ed.GetPoint(ppo3);
                if (ppr3.Status != PromptStatus.OK) return;

                // TẠO LAYER DEFPOINTS TỰ ĐỘNG
                LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                if (!lt.Has("DEFPOINTS"))
                {
                    lt.UpgradeOpen();
                    LayerTableRecord defLayer = new LayerTableRecord();
                    defLayer.Name = "DEFPOINTS";
                    defLayer.IsPlottable = false;
                    lt.Add(defLayer);
                    tr.AddNewlyCreatedDBObject(defLayer, true);
                }

                Layout layout = (Layout)tr.GetObject(lm.GetLayoutId(targetLayout), OpenMode.ForRead);
                BlockTableRecord btr = (BlockTableRecord)tr.GetObject(layout.BlockTableRecordId, OpenMode.ForWrite);

                // --- BƯỚC 4: TẠO VÀ CẤU HÌNH KHUNG MV ---
                Viewport vp = new Viewport();
                
                vp.CenterPoint = ppr3.Value; 
                vp.Width = paperWidth;            
                vp.Height = paperHeight;   
                vp.Layer = "DEFPOINTS";

                btr.AppendEntity(vp);
                tr.AddNewlyCreatedDBObject(vp, true);

                vp.ViewDirection = view.ViewDirection;
                vp.TwistAngle = view.ViewTwist;
                vp.ViewTarget = centerWcs;
                vp.ViewCenter = Point2d.Origin;
                vp.ViewHeight = height; 
                
                // 1. Chốt tỷ lệ Zoom (Custom Scale)
                vp.CustomScale = 1.0 / scale;

                // 2. ĐỒNG BỘ TỶ LỆ ANNOTATION SCALE
                ObjectContextManager ocm = db.ObjectContextManager;
                if (ocm != null)
                {
                    ObjectContextCollection occ = ocm.GetContextCollection("ACDB_ANNOTATIONSCALES");
                    if (occ != null)
                    {
                        foreach (ObjectContext oc in occ)
                        {
                            AnnotationScale annScale = oc as AnnotationScale;
                            if (annScale != null)
                            {
                                double scaleRatio = annScale.PaperUnits / annScale.DrawingUnits;
                                if (Math.Abs(scaleRatio - (1.0 / scale)) < 1e-6)
                                {
                                    vp.AnnotationScale = annScale; 
                                    break; 
                                }
                            }
                        }
                    }
                }

                // 3. Bật khung nhìn
                vp.On = true;

                // 4. KHÓA KHUNG NHÌN (DISPLAY LOCK) BẢO VỆ TỶ LỆ
                vp.Locked = true;

                tr.Commit();
                ed.WriteMessage($"\nTạo MV (Tỷ lệ 1:{scale}, Layout: {targetLayout}, Layer: DEFPOINTS, Đã khóa hiển thị) thành công!");
            }
        }
    }
}
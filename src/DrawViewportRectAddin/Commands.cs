using System;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace DrawViewportRectAddin
{
    public class Commands
    {
        [CommandMethod("VPR", CommandFlags.UsePickSet)] // Lệnh VPR: ViewPort Rectangle
        public void DrawViewportRectangle()
        {
            Document doc = AcApp.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // --- BƯỚC 1: BỘ LỌC CHỌN VIEWPORT ---
            TypedValue[] tvs = new TypedValue[] { new TypedValue((int)DxfCode.Start, "VIEWPORT") };
            SelectionFilter filter = new SelectionFilter(tvs);

            PromptSelectionOptions pso = new PromptSelectionOptions();
            pso.MessageForAdding = "\nQuét chọn các khung Viewport cần bo viền: ";

            PromptSelectionResult psr = ed.GetSelection(pso, filter);
            if (psr.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                
                // Tên layer có sẵn trong bản vẽ của bạn
                string targetLayer = "Ney-Caché-Verborgen";

                // Kiểm tra an toàn: Đảm bảo layer này thực sự tồn tại trong bản vẽ
                if (!lt.Has(targetLayer))
                {
                    ed.WriteMessage($"\nCảnh báo: Không tìm thấy layer '{targetLayer}' trong bản vẽ này!");
                    return;
                }

                // --- BƯỚC 2: CHUẨN BỊ LAYER DEFPOINTS CHO VIEWPORT GỐC ---
                if (!lt.Has("DEFPOINTS"))
                {
                    lt.UpgradeOpen();
                    LayerTableRecord defLayer = new LayerTableRecord();
                    defLayer.Name = "DEFPOINTS";
                    defLayer.IsPlottable = false; // Khóa in ấn
                    lt.Add(defLayer);
                    tr.AddNewlyCreatedDBObject(defLayer, true);
                }

                // --- BƯỚC 3: VẼ POLYLINE ĐÈ LÊN TỪNG VIEWPORT ---
                int count = 0;
                foreach (SelectedObject so in psr.Value)
                {
                    Viewport vp = tr.GetObject(so.ObjectId, OpenMode.ForWrite) as Viewport;
                    if (vp != null)
                    {
                        // Bỏ qua Viewport tổng (mang ID số 1, bao trọn toàn bộ tờ giấy Layout)
                        if (vp.Number == 1) continue;

                        // 1. Đẩy Viewport gốc sang DEFPOINTS để tàng hình khi in
                        vp.Layer = "DEFPOINTS";

                        // 2. Lấy không gian chứa Viewport (Đảm bảo vẽ đúng vào Layout hiện tại)
                        BlockTableRecord btr = (BlockTableRecord)tr.GetObject(vp.OwnerId, OpenMode.ForWrite);

                        // 3. Tính toán 4 góc của khung Viewport
                        Point3d center = vp.CenterPoint;
                        double halfW = vp.Width / 2.0;
                        double halfH = vp.Height / 2.0;

                        // 4. Khởi tạo và vẽ Polyline
                        Polyline pline = new Polyline();
                        pline.AddVertexAt(0, new Point2d(center.X - halfW, center.Y - halfH), 0, 0, 0);
                        pline.AddVertexAt(1, new Point2d(center.X + halfW, center.Y - halfH), 0, 0, 0);
                        pline.AddVertexAt(2, new Point2d(center.X + halfW, center.Y + halfH), 0, 0, 0);
                        pline.AddVertexAt(3, new Point2d(center.X - halfW, center.Y + halfH), 0, 0, 0);
                        
                        pline.Closed = true; // Đóng kín hình chữ nhật
                        
                        // Áp layer có sẵn của bạn cho hình chữ nhật này
                        pline.Layer = targetLayer; 

                        // 5. Thêm Polyline vào bản vẽ
                        btr.AppendEntity(pline);
                        tr.AddNewlyCreatedDBObject(pline, true);
                        
                        count++;
                    }
                }

                tr.Commit();
                ed.Regen();
                ed.WriteMessage($"\n--- THÀNH CÔNG --- Đã vẽ đè {count} hình chữ nhật bằng layer {targetLayer}!");
            }
        }
    }
}
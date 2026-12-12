using System;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AlignViewportAddin
{
    public class Commands
    {
        // CommandFlags.UsePickSet cho phép bôi đen chọn Viewport trước rồi mới gõ lệnh
        [CommandMethod("AV", CommandFlags.UsePickSet)]
        public void AlignViewportCommand()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // --- BƯỚC 1: LỌC VÀ CHỌN CÁC VIEWPORT ---
            // Tạo bộ lọc để người dùng quét chuột thoải mái nhưng AutoCAD chỉ nhận Viewport
            TypedValue[] tvs = new TypedValue[] { new TypedValue((int)DxfCode.Start, "VIEWPORT") };
            SelectionFilter filter = new SelectionFilter(tvs);

            // Kiểm tra xem người dùng có chọn đối tượng trước khi gõ lệnh không
            PromptSelectionResult psr = ed.SelectImplied();
            if (psr.Status != PromptStatus.OK)
            {
                PromptSelectionOptions pso = new PromptSelectionOptions();
                pso.MessageForAdding = "\nChọn các khung Viewport cần dóng hàng: ";
                psr = ed.GetSelection(pso, filter);
                if (psr.Status != PromptStatus.OK) return;
            }

            // --- BƯỚC 2: CHỌN CẠNH CHUẨN CỦA 1 VIEWPORT ---
            PromptEntityOptions peo = new PromptEntityOptions("\nClick vào CẠNH của 1 khung Viewport để làm chuẩn: ");
            peo.SetRejectMessage("\nĐối tượng bạn chọn bắt buộc phải là Viewport!");
            peo.AddAllowedClass(typeof(Viewport), true);
            
            // GetEntity không chỉ lấy đối tượng mà còn lấy được chính xác tọa độ điểm click chuột
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                Viewport refVp = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Viewport;
                if (refVp == null) return;

                // --- BƯỚC 3: XÁC ĐỊNH CẠNH NÀO ĐƯỢC CLICK GẦN NHẤT ---
                // Tính toán tọa độ X, Y của 4 đường viền khung Viewport chuẩn
                double refLeft = refVp.CenterPoint.X - refVp.Width / 2.0;
                double refRight = refVp.CenterPoint.X + refVp.Width / 2.0;
                double refTop = refVp.CenterPoint.Y + refVp.Height / 2.0;
                double refBottom = refVp.CenterPoint.Y - refVp.Height / 2.0;

                Point3d pickedPt = per.PickedPoint;
                
                // Đo khoảng cách từ điểm click chuột đến 4 viền
                double distLeft = Math.Abs(pickedPt.X - refLeft);
                double distRight = Math.Abs(pickedPt.X - refRight);
                double distTop = Math.Abs(pickedPt.Y - refTop);
                double distBottom = Math.Abs(pickedPt.Y - refBottom);

                // Tìm ra khoảng cách ngắn nhất
                double minDist = Math.Min(Math.Min(distLeft, distRight), Math.Min(distTop, distBottom));

                string alignMode = "";
                double targetVal = 0; // Lưu lại tọa độ chuẩn để dóng

                if (minDist == distLeft) { alignMode = "TRÁI"; targetVal = refLeft; }
                else if (minDist == distRight) { alignMode = "PHẢI"; targetVal = refRight; }
                else if (minDist == distTop) { alignMode = "TRÊN"; targetVal = refTop; }
                else if (minDist == distBottom) { alignMode = "DƯỚI"; targetVal = refBottom; }

                // --- BƯỚC 4: DỊCH CHUYỂN CÁC VIEWPORT ĐƯỢC CHỌN ---
                int count = 0;
                foreach (SelectedObject so in psr.Value)
                {
                    Viewport vp = tr.GetObject(so.ObjectId, OpenMode.ForWrite) as Viewport;
                    if (vp != null)
                    {
                        // Bỏ qua Viewport bao toàn bộ Layout (luôn có ID Number == 1)
                        if (vp.Number == 1) continue;

                        Point3d newCenter = vp.CenterPoint;
                        
                        // Công thức: Tọa độ tâm mới = Tọa độ viền chuẩn + (hoặc -) một nửa kích thước của nó
                        if (alignMode == "TRÁI") 
                            newCenter = new Point3d(targetVal + vp.Width / 2.0, vp.CenterPoint.Y, vp.CenterPoint.Z);
                        else if (alignMode == "PHẢI") 
                            newCenter = new Point3d(targetVal - vp.Width / 2.0, vp.CenterPoint.Y, vp.CenterPoint.Z);
                        else if (alignMode == "TRÊN") 
                            newCenter = new Point3d(vp.CenterPoint.X, targetVal - vp.Height / 2.0, vp.CenterPoint.Z);
                        else if (alignMode == "DƯỚI") 
                            newCenter = new Point3d(vp.CenterPoint.X, targetVal + vp.Height / 2.0, vp.CenterPoint.Z);

                        // Gán tâm mới để Viewport dịch chuyển
                        vp.CenterPoint = newCenter;
                        count++;
                    }
                }

                tr.Commit();
                ed.WriteMessage($"\nĐã dóng hàng {count} Viewport theo mép {alignMode} thành công!");
            }
        }
    }
}
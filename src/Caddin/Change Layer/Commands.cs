using System.Collections.Generic;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace ChangeLayerAddin
{
    public class Commands
    {
        // CommandFlags.UsePickSet cho phép lệnh nhận diện đối tượng đã được chọn trước khi gõ lệnh
        [CommandMethod("CL", CommandFlags.UsePickSet)]
        public void ChangeLayerCommand()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;
            Database db = doc.Database;

            // 1. Bắt các đối tượng đã được chọn trước (Highlight)
            PromptSelectionResult psr = ed.SelectImplied();

            // Nếu người dùng chưa chọn đối tượng nào trước đó, yêu cầu họ quét chọn
            if (psr.Status != PromptStatus.OK)
            {
                PromptSelectionOptions pso = new PromptSelectionOptions();
                pso.MessageForAdding = "\nChọn các đối tượng cần đổi Layer: ";
                psr = ed.GetSelection(pso);
                
                // Nếu người dùng vẫn không chọn (nhấn ESC), thì thoát lệnh
                if (psr.Status != PromptStatus.OK) return; 
            }

            List<string> layerNames = new List<string>();

            // 2. Đọc danh sách Layer từ bản vẽ hiện hành
            using (Transaction tr = doc.TransactionManager.StartTransaction())
            {
                // Mở bảng Layer (LayerTable) để đọc
                LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                
                foreach (ObjectId layerId in lt)
                {
                    LayerTableRecord ltr = (LayerTableRecord)tr.GetObject(layerId, OpenMode.ForRead);
                    layerNames.Add(ltr.Name);
                }
                tr.Commit(); // Hoàn tất quá trình đọc
            }

            // Sắp xếp tên layer theo thứ tự Alphabet cho dễ nhìn trên UI
            layerNames.Sort();

            // 3. Mở giao diện và đổ dữ liệu vào ComboBox
            ChangeLayerUI ui = new ChangeLayerUI();
            ui.cmbLayers.ItemsSource = layerNames;

            // Hiển thị cửa sổ giao diện (ShowModalWindow khóa AutoCAD lại khi Form đang mở)
            Application.ShowModalWindow(ui);

            // 4. Đổi Layer nếu người dùng bấm "Xác nhận"
            if (ui.IsConfirmed)
            {
                // Sử dụng Transaction để chỉnh sửa cơ sở dữ liệu bản vẽ
                using (Transaction tr = doc.TransactionManager.StartTransaction())
                {
                    foreach (SelectedObject so in psr.Value)
                    {
                        // Mở đối tượng đã chọn với quyền chỉnh sửa (ForWrite)
                        Entity ent = (Entity)tr.GetObject(so.ObjectId, OpenMode.ForWrite);
                        
                        // Thay đổi thuộc tính Layer
                        ent.Layer = ui.SelectedLayerName;
                    }
                    
                    // Lưu mọi thay đổi xuống bản vẽ
                    tr.Commit(); 
                }
                
                // Hiển thị thông báo hoàn thành dưới thanh Command Line
                ed.WriteMessage($"\nĐã chuyển thành công {psr.Value.Count} đối tượng sang layer: {ui.SelectedLayerName}");
            }
        }
    }
}
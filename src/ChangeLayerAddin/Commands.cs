using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Windows;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace ChangeLayerAddin
{
    public class Commands
    {
        // Khai báo một biến tĩnh để lưu giữ PaletteSet trên bộ nhớ
        static PaletteSet _ps = null;
        static ChangeLayerUI _ui = null;

        [CommandMethod("CL")]
        public void ShowLayerPalette()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;

            // Nếu Palette chưa được tạo, ta sẽ khởi tạo nó
            if (_ps == null)
            {
                // Tạo một PaletteSet mới (Tên hiển thị, GUID ngẫu nhiên để AutoCAD quản lý registry)
                _ps = new PaletteSet("Công cụ Đổi Layer", new Guid("A1B2C3D4-E5F6-4A5B-8C9D-0E1F2A3B4C5D"));
                
                // Đặt kích thước mặc định và cho phép dock
                _ps.Size = new System.Drawing.Size(300, 400);
                _ps.DockEnabled = (DockSides)((int)DockSides.Left + (int)DockSides.Right);

                // Nạp dữ liệu Layer vào UI
                _ui = new ChangeLayerUI();
                RefreshLayerList(doc, _ui);

                // Nhúng giao diện WPF vào PaletteSet
                _ps.AddVisual("Danh sách Layer", _ui);
            }
            else
            {
                // Nếu Palette đã tồn tại, ta làm mới lại danh sách Layer phòng trường hợp có Layer mới được tạo
                RefreshLayerList(doc, _ui);
            }

            // Bật hiển thị Palette
            _ps.Visible = true;
        }

        // Hàm hỗ trợ đọc Layer từ bản vẽ
        private void RefreshLayerList(Document doc, ChangeLayerUI ui)
        {
            List<string> layerNames = new List<string>();
            using (Transaction tr = doc.TransactionManager.StartTransaction())
            {
                LayerTable lt = (LayerTable)tr.GetObject(doc.Database.LayerTableId, OpenMode.ForRead);
                foreach (ObjectId layerId in lt)
                {
                    LayerTableRecord ltr = (LayerTableRecord)tr.GetObject(layerId, OpenMode.ForRead);
                    layerNames.Add(ltr.Name);
                }
                tr.Commit();
            }
            layerNames.Sort();
            ui.lstLayers.ItemsSource = layerNames;
        }
    }
}
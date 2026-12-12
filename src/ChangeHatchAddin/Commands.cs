using System;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Windows;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace ChangeHatchAddin
{
    public class Commands
    {
        static PaletteSet _ps = null;
        static ChangeHatchUI _ui = null;

        [CommandMethod("CH")]
        public void ShowHatchPalette()
        {
            if (_ps == null)
            {
                // Tạo PaletteSet với một GUID ngẫu nhiên mới (khác với dự án Layer)
                _ps = new PaletteSet("Công cụ Đổi Hatch", new Guid("98765432-ABCD-EF01-2345-67890ABCDEF0"));
                
                _ps.Size = new System.Drawing.Size(300, 400);
                _ps.DockEnabled = (DockSides)((int)DockSides.Left + (int)DockSides.Right);

                _ui = new ChangeHatchUI();
                _ps.AddVisual("Danh sách Hatch", _ui);
            }

            _ps.Visible = true;
        }
    }
}
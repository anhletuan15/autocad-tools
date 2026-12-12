using Autodesk.AutoCAD.Runtime;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace Caddin
{
    public class Class1
    {
        [CommandMethod("AUTOHATCH")]
        public void ShowAutoHatchUI()
        {
            // Khởi tạo và hiển thị cửa sổ XAML
            HatchUI ui = new HatchUI();
            Application.ShowModalWindow(ui);
        }
    }
}
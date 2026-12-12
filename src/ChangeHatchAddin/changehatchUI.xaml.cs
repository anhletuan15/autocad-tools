using System.Windows.Controls;
using System.Windows.Input; 
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace ChangeHatchAddin
{
    public partial class ChangeHatchUI : UserControl
    {
        public ChangeHatchUI()
        {
            System.Windows.Application.LoadComponent(this, new System.Uri("/ChangeHatchAddin;component/ChangeHatchUI.xaml", System.UriKind.Relative));
        }

        private void LstHatches_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lstHatches.SelectedItem == null) return;

            // Lấy tên mẫu Hatch từ dòng được chọn
            ListBoxItem selectedItem = (ListBoxItem)lstHatches.SelectedItem;
            string targetPattern = selectedItem.Content.ToString();

            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            // Lấy các đối tượng đang được người dùng bôi đen
            PromptSelectionResult psr = ed.SelectImplied();

            if (psr.Status == PromptStatus.OK)
            {
                using (DocumentLock docLock = doc.LockDocument())
                {
                    using (Transaction tr = doc.TransactionManager.StartTransaction())
                    {
                        int successCount = 0;
                        foreach (SelectedObject so in psr.Value)
                        {
                            Entity ent = (Entity)tr.GetObject(so.ObjectId, OpenMode.ForWrite);

                            // Chỉ can thiệp nếu đối tượng đó thực sự là Hatch
                            if (ent is Hatch hatch)
                            {
                                // Hàm API của AutoCAD để đổi mẫu Hatch
                                hatch.SetHatchPattern(HatchPatternType.PreDefined, targetPattern);
                                hatch.EvaluateHatch(true); // Bắt buộc gọi để AutoCAD vẽ lại Hatch mới
                                successCount++;
                            }
                        }
                        tr.Commit();
                        ed.WriteMessage($"\nĐã chuyển {successCount} đối tượng Hatch sang mẫu: {targetPattern}");
                    }
                }
            }
            else
            {
                ed.WriteMessage("\nBạn chưa bôi đen đối tượng nào!");
            }
            
            // Trả lại tiêu điểm cho màn hình vẽ AutoCAD
            Application.MainWindow.Focus();
        }
    }
}
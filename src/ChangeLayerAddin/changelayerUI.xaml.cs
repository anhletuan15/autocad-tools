using System.Windows;
using System.Windows.Controls;
using System.Windows.Input; 
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace ChangeLayerAddin
{
    public partial class ChangeLayerUI : UserControl
    {
        public ChangeLayerUI()
        {
            System.Windows.Application.LoadComponent(this, new System.Uri("/ChangeLayerAddin;component/ChangeLayerUI.xaml", System.UriKind.Relative));
        }

        // Hàm xử lý khi người dùng nháy đúp chuột vào một dòng trong ListBox
        private void LstLayers_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lstLayers.SelectedItem == null)
            {
                return;
            }

            string targetLayer = lstLayers.SelectedItem.ToString();
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            PromptSelectionResult psr = ed.SelectImplied();

            if (psr.Status == PromptStatus.OK)
            {
                using (DocumentLock docLock = doc.LockDocument())
                {
                    using (Transaction tr = doc.TransactionManager.StartTransaction())
                    {
                        foreach (SelectedObject so in psr.Value)
                        {
                            Entity ent = (Entity)tr.GetObject(so.ObjectId, OpenMode.ForWrite);
                            ent.Layer = targetLayer;
                        }
                        tr.Commit();
                    }
                }
                ed.WriteMessage($"\nĐã chuyển {psr.Value.Count} đối tượng sang layer: {targetLayer}");
            }
            else
            {
                ed.WriteMessage("\nBạn chưa bôi đen đối tượng nào!");
            }
            
            Application.MainWindow.Focus();
        }
    }
}
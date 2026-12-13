using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using WinForms = System.Windows.Forms;

[assembly: CommandClass(typeof(CircleCoords.Commands))]

namespace CircleCoords
{
    /// <summary>Mot UCS co the chon: ten hien thi + ma tran UCS -> WCS.</summary>
    public class UcsOption
    {
        public string Name { get; set; }
        public Matrix3d UcsToWcs { get; set; }
        public override string ToString() => Name;
    }

    /// <summary>Mot tam duong tron da lay.</summary>
    public class CirclePoint
    {
        public ObjectId Id;
        public Point3d Wcs;      // toa do WCS (don vi ban ve)
        public Point3d Ucs;      // toa do trong UCS da chon (don vi ban ve)
        public double Radius;
        public int Index;        // so thu tu sau khi sap xep
        public string Label;     // tien to + so thu tu (vd "C1")
    }

    public enum SortMode
    {
        /// <summary>Theo hang: hang tren cung truoc, trong hang tu trai sang phai.</summary>
        TopBottom_LeftRight,
        /// <summary>Theo cot: cot trai nhat truoc, trong cot tu tren xuong duoi.</summary>
        LeftRight_TopBottom,
        /// <summary>Pick bang tay: danh so theo thu tu click.</summary>
        Manual
    }

    public class Commands
    {
        [CommandMethod("TOADOTAM", CommandFlags.Modal | CommandFlags.UsePickSet)]
        public void ExportCircleCenters()
        {
            Document doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Editor ed = doc.Editor;

            // 1. Lay cac duong tron (dung luon vung chon san neu co)
            var filter = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, "CIRCLE") });
            PromptSelectionResult psr = ed.SelectImplied();
            if (psr.Status == PromptStatus.OK && psr.Value != null)
            {
                // loc lai chi lay CIRCLE trong vung chon san
                var ids = new List<ObjectId>();
                foreach (ObjectId id in psr.Value.GetObjectIds())
                    if (id.ObjectClass.DxfName == "CIRCLE") ids.Add(id);
                ed.SetImpliedSelection(new ObjectId[0]);
                if (ids.Count > 0) { Run(doc, ids); return; }
            }

            var pso = new PromptSelectionOptions
            {
                MessageForAdding = "\nChon cac duong tron can lay toa do tam (Enter bo qua neu chi pick bang tay): "
            };
            psr = ed.GetSelection(pso, filter);
            if (psr.Status == PromptStatus.Cancel) return;
            var picked = (psr.Status == PromptStatus.OK && psr.Value != null)
                ? psr.Value.GetObjectIds().ToList()
                : new List<ObjectId>();
            Run(doc, picked);
        }

        private static void Run(Document doc, List<ObjectId> circleIds)
        {
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // 2. Doc tam + ban kinh (Circle.Center luon la toa do WCS)
            var pts = new List<CirclePoint>();
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                foreach (ObjectId id in circleIds)
                {
                    var c = tr.GetObject(id, OpenMode.ForRead) as Circle;
                    if (c == null) continue;
                    pts.Add(new CirclePoint { Id = id, Wcs = c.Center, Radius = c.Radius });
                }
                tr.Commit();
            }

            // 3. Danh sach UCS: Hien tai, World, cac UCS co ten
            List<UcsOption> ucsList = BuildUcsList(doc, out int defaultIndex);

            // 4. Hop thoai tuy chon
            double minR = pts.Count > 0 ? pts.Min(p => p.Radius) : 0;
            int insUnits = Convert.ToInt32(AcApp.GetSystemVariable("INSUNITS"));
            List<string> layers = GetLayerNames(db);
            string curLayer = Convert.ToString(AcApp.GetSystemVariable("CLAYER"));
            double defTextH = Convert.ToDouble(AcApp.GetSystemVariable("TEXTSIZE"));
            if (defTextH <= 0) defTextH = minR > 0 ? minR : 2.5;
            var form = new CoordForm(ucsList, defaultIndex, insUnits, minR, pts.Count, layers, curLayer, defTextH);
            if (AcApp.ShowModalDialog(form) != WinForms.DialogResult.OK) return;

            UcsOption ucs = form.SelectedUcs;
            Matrix3d wcsToUcs = ucs.UcsToWcs.Inverse();
            foreach (var p in pts) p.Ucs = p.Wcs.TransformBy(wcsToUcs);

            List<CirclePoint> sorted;
            if (form.Mode == SortMode.Manual)
            {
                // 5b. Pick bang tay (so thu tu ghi ngay khi pick neu bat tuy chon)
                sorted = ManualPick(doc, pts, ucs.UcsToWcs, form);
                if (sorted == null || sorted.Count == 0) { ed.WriteMessage("\nKhong co diem nao duoc pick."); return; }
            }
            else
            {
                if (pts.Count == 0) { ed.WriteMessage("\nKhong co duong tron nao."); return; }

                // 5. Sap xep trong UCS da chon
                sorted = SortPoints(pts, form.Mode, form.Tolerance);
                for (int i = 0; i < sorted.Count; i++)
                {
                    sorted[i].Index = form.StartNumber + i;
                    sorted[i].Label = form.Prefix + sorted[i].Index;
                }

                // 6. Ghi so thu tu len ban ve (tuy chon)
                if (form.LabelInDrawing)
                {
                    EnsureLayer(doc, form.LeaderLayer);
                    foreach (var p in sorted) AddLeader(doc, p, ucs.UcsToWcs, form.TextHeight, form.LeaderLayer);
                }
            }

            // 7. Chon noi luu file Excel
            string dwgPath = db.Filename;
            string dwgName = Path.GetFileNameWithoutExtension(doc.Name);
            string folder = (!string.IsNullOrEmpty(dwgPath) && File.Exists(dwgPath))
                ? Path.GetDirectoryName(dwgPath)
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            string outFile;
            using (var sfd = new WinForms.SaveFileDialog
            {
                Title = "Lưu bảng toạ độ tâm đường tròn",
                Filter = "Excel (*.xlsx)|*.xlsx",
                InitialDirectory = folder,
                FileName = dwgName + "_ToaDoTam.xlsx",
                OverwritePrompt = true
            })
            {
                if (sfd.ShowDialog() != WinForms.DialogResult.OK) return;
                outFile = sfd.FileName;
            }

            // 8. Xuat Excel (mm, 3 so le)
            double k = form.UnitToMm;
            string ucsName = ucs.Name;
            var header = new List<string> { "STT" };
            if (form.IncludeUcsColumns)
            {
                header.Add("X (" + ucsName + ") mm");
                header.Add("Y (" + ucsName + ") mm");
            }
            header.Add("X (WCS) mm");
            header.Add("Y (WCS) mm");

            var rows = new List<object[]>();
            foreach (var p in sorted)
            {
                var row = new List<object> { string.IsNullOrEmpty(form.Prefix) ? (object)p.Index : p.Label };
                if (form.IncludeUcsColumns)
                {
                    row.Add(R3(p.Ucs.X * k));
                    row.Add(R3(p.Ucs.Y * k));
                }
                row.Add(R3(p.Wcs.X * k));
                row.Add(R3(p.Wcs.Y * k));
                rows.Add(row.ToArray());
            }

            string title = "Bản vẽ: " + Path.GetFileName(doc.Name)
                         + "   |   Sắp xếp theo UCS: " + ucsName
                         + "   |   Thứ tự: " + (form.Mode == SortMode.TopBottom_LeftRight
                                                   ? "Trên-Dưới, Trái-Phải (theo hàng)"
                                                   : form.Mode == SortMode.LeftRight_TopBottom
                                                       ? "Trái-Phải, Trên-Dưới (theo cột)"
                                                       : "Pick bằng tay")
                         + "   |   Đơn vị: mm";

            try
            {
                XlsxWriter.Write(outFile, "ToaDoTam", title, header.ToArray(), rows);
            }
            catch (IOException ex)
            {
                WinForms.MessageBox.Show("Không ghi được file (có thể file đang mở trong Excel):\n" + ex.Message,
                    "TOADOTAM", WinForms.MessageBoxButtons.OK, WinForms.MessageBoxIcon.Error);
                return;
            }

            ed.WriteMessage($"\nDa xuat {sorted.Count} tam duong tron -> {outFile}");

            if (WinForms.MessageBox.Show($"Đã xuất {sorted.Count} điểm.\nMở file Excel ngay?",
                    "TOADOTAM", WinForms.MessageBoxButtons.YesNo, WinForms.MessageBoxIcon.Information)
                == WinForms.DialogResult.Yes)
            {
                try { System.Diagnostics.Process.Start(outFile); } catch { /* bo qua */ }
            }
        }

        private static double R3(double v) => Math.Round(v, 3, MidpointRounding.AwayFromZero);

        /// <summary>Tao danh sach UCS. defaultIndex = UCS dang hien hanh.</summary>
        private static List<UcsOption> BuildUcsList(Document doc, out int defaultIndex)
        {
            Database db = doc.Database;
            Editor ed = doc.Editor;
            var list = new List<UcsOption>();

            Matrix3d cur = ed.CurrentUserCoordinateSystem;
            string curName = Convert.ToString(AcApp.GetSystemVariable("UCSNAME"));
            if (string.IsNullOrWhiteSpace(curName)) curName = "Chưa đặt tên";

            list.Add(new UcsOption { Name = "<Hiện tại: " + curName + ">", UcsToWcs = cur });
            list.Add(new UcsOption { Name = "World (WCS)", UcsToWcs = Matrix3d.Identity });

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                var ut = (UcsTable)tr.GetObject(db.UcsTableId, OpenMode.ForRead);
                foreach (ObjectId id in ut)
                {
                    var rec = (UcsTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    Vector3d x = rec.XAxis.GetNormal();
                    Vector3d y = rec.YAxis.GetNormal();
                    Vector3d z = x.CrossProduct(y).GetNormal();
                    Matrix3d m = Matrix3d.AlignCoordinateSystem(
                        Point3d.Origin, Vector3d.XAxis, Vector3d.YAxis, Vector3d.ZAxis,
                        rec.Origin, x, y, z);
                    list.Add(new UcsOption { Name = rec.Name, UcsToWcs = m });
                }
                tr.Commit();
            }

            defaultIndex = 0; // mac dinh: UCS hien tai
            return list;
        }

        /// <summary>Gom hang/cot theo dung sai roi sap xep.</summary>
        public static List<CirclePoint> SortPoints(List<CirclePoint> pts, SortMode mode, double tol)
        {
            if (tol < 0) tol = 0;
            var result = new List<CirclePoint>();

            if (mode == SortMode.TopBottom_LeftRight)
            {
                // Hang: Y giam dan; trong hang: X tang dan
                var byY = pts.OrderByDescending(p => p.Ucs.Y).ToList();
                var groups = Group(byY, p => p.Ucs.Y, tol);
                foreach (var g in groups)
                    result.AddRange(g.OrderBy(p => p.Ucs.X).ThenByDescending(p => p.Ucs.Y));
            }
            else
            {
                // Cot: X tang dan; trong cot: Y giam dan
                var byX = pts.OrderBy(p => p.Ucs.X).ToList();
                var groups = Group(byX, p => p.Ucs.X, tol);
                foreach (var g in groups)
                    result.AddRange(g.OrderByDescending(p => p.Ucs.Y).ThenBy(p => p.Ucs.X));
            }
            return result;
        }

        private static List<List<CirclePoint>> Group(List<CirclePoint> ordered, Func<CirclePoint, double> key, double tol)
        {
            var groups = new List<List<CirclePoint>>();
            List<CirclePoint> cur = null;
            double sum = 0;
            foreach (var p in ordered)
            {
                double v = key(p);
                if (cur != null && Math.Abs(v - sum / cur.Count) <= tol)
                {
                    cur.Add(p); sum += v;
                }
                else
                {
                    cur = new List<CirclePoint> { p }; sum = v;
                    groups.Add(cur);
                }
            }
            return groups;
        }

        /// <summary>
        /// Tao MLeader: mui ten chi vao tam duong tron, noi dung = STT.
        /// Chu nam ngang theo UCS da chon, dat lech len-phai so voi tam.
        /// </summary>
        private static ObjectId AddLeader(Document doc, CirclePoint p, Matrix3d ucsToWcs, double h, string layer)
        {
            Database db = doc.Database;
            using (doc.LockDocument())
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                var ms = (BlockTableRecord)tr.GetObject(
                    SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForWrite);

                // Vi tri chu (trong UCS): lech ra ngoai duong tron theo huong 45 do
                double d = p.Radius + 2.0 * h;
                Point3d textUcs = new Point3d(p.Ucs.X + d, p.Ucs.Y + d, p.Ucs.Z);
                Point3d textWcs = textUcs.TransformBy(ucsToWcs);
                Vector3d xDir = Vector3d.XAxis.TransformBy(ucsToWcs).GetNormal();
                Vector3d zDir = Vector3d.ZAxis.TransformBy(ucsToWcs).GetNormal();

                var mt = new MText();
                mt.SetDatabaseDefaults(db);
                mt.Contents = p.Label ?? p.Index.ToString();
                mt.TextHeight = h;
                mt.Normal = zDir;
                mt.Direction = xDir;
                mt.Location = textWcs;
                mt.Attachment = AttachmentPoint.MiddleLeft;

                var ml = new MLeader();
                ml.SetDatabaseDefaults(db);
                ml.ContentType = ContentType.MTextContent;
                ml.MText = mt;
                ml.TextHeight = h;
                ml.ArrowSize = h * 0.6;
                ml.LandingGap = h * 0.3;
                ml.EnableDogleg = true;
                ml.DoglegLength = h * 0.8;
                ml.Layer = layer;

                int idx = ml.AddLeaderLine(p.Wcs);   // dau mui ten tai tam duong tron
                ml.SetFirstVertex(idx, p.Wcs);

                ObjectId id = ms.AppendEntity(ml);
                tr.AddNewlyCreatedDBObject(ml, true);
                tr.Commit();
                return id;
            }
        }

        private static List<string> GetLayerNames(Database db)
        {
            var names = new List<string>();
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                foreach (ObjectId id in lt)
                {
                    var l = (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    if (!l.IsDependent) names.Add(l.Name); // bo layer Xref
                }
                tr.Commit();
            }
            names.Sort(StringComparer.CurrentCultureIgnoreCase);
            return names;
        }

        /// <summary>Tao layer neu chua co; mo khoa/bat/thaw neu dang bi khoa hoac tat.</summary>
        private static void EnsureLayer(Document doc, string name)
        {
            Database db = doc.Database;
            using (doc.LockDocument())
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                if (!lt.Has(name))
                {
                    lt.UpgradeOpen();
                    var rec = new LayerTableRecord { Name = name };
                    lt.Add(rec);
                    tr.AddNewlyCreatedDBObject(rec, true);
                }
                else
                {
                    var rec = (LayerTableRecord)tr.GetObject(lt[name], OpenMode.ForRead);
                    if (rec.IsLocked || rec.IsOff || (rec.IsFrozen && rec.ObjectId != db.Clayer))
                    {
                        rec.UpgradeOpen();
                        rec.IsLocked = false;
                        rec.IsOff = false;
                        if (rec.ObjectId != db.Clayer) rec.IsFrozen = false;
                    }
                }
                tr.Commit();
            }
        }

        /// <summary>
        /// Pick bang tay: click chon tung duong tron theo thu tu, tu lay tam duong tron.
        /// "U" = bo duong tron vua chon, Enter = ket thuc.
        /// </summary>
        private static List<CirclePoint> ManualPick(Document doc, List<CirclePoint> circles, Matrix3d ucsToWcs, CoordForm form)
        {
            Editor ed = doc.Editor;
            Database db = doc.Database;
            Matrix3d wcsToUcs = ucsToWcs.Inverse();
            var result = new List<CirclePoint>();
            var labelIds = new List<ObjectId>();
            var usedIds = new HashSet<ObjectId>();
            if (form.LabelInDrawing) EnsureLayer(doc, form.LeaderLayer);

            while (true)
            {
                int n = form.StartNumber + result.Count;
                var peo = new PromptEntityOptions($"\nChon duong tron {form.Prefix}{n} [Undo] <Enter ket thuc>: ")
                {
                    AllowNone = true
                };
                peo.SetRejectMessage("\nChi chon duong tron (CIRCLE).");
                peo.AddAllowedClass(typeof(Circle), true);
                peo.Keywords.Add("Undo");
                PromptEntityResult per = ed.GetEntity(peo);

                if (per.Status == PromptStatus.Cancel) return null;
                if (per.Status == PromptStatus.None) break;
                if (per.Status == PromptStatus.Keyword)
                {
                    if (result.Count == 0) { ed.WriteMessage("\nChua co duong tron nao de bo."); continue; }
                    var last = result[result.Count - 1];
                    result.RemoveAt(result.Count - 1);
                    usedIds.Remove(last.Id);
                    if (labelIds.Count > result.Count)
                    {
                        EraseEntity(doc, labelIds[labelIds.Count - 1]);
                        labelIds.RemoveAt(labelIds.Count - 1);
                    }
                    ed.WriteMessage($"\nDa bo duong tron {last.Label}.");
                    continue;
                }
                if (per.Status != PromptStatus.OK) continue;

                if (usedIds.Contains(per.ObjectId))
                {
                    ed.WriteMessage("\nDuong tron nay da duoc danh so, chon duong tron khac.");
                    continue;
                }

                var p = new CirclePoint { Id = per.ObjectId };
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    var c = (Circle)tr.GetObject(per.ObjectId, OpenMode.ForRead);
                    p.Wcs = c.Center;          // tam duong tron (WCS)
                    p.Radius = c.Radius;
                    tr.Commit();
                }
                p.Ucs = p.Wcs.TransformBy(wcsToUcs);
                p.Index = n;
                p.Label = form.Prefix + n;
                result.Add(p);
                usedIds.Add(p.Id);

                if (form.LabelInDrawing)
                    labelIds.Add(AddLeader(doc, p, ucsToWcs, form.TextHeight, form.LeaderLayer));
                else
                    ed.WriteMessage($"  -> {p.Label}");
            }
            return result;
        }

        private static void EraseEntity(Document doc, ObjectId id)
        {
            if (id.IsNull || id.IsErased) return;
            using (doc.LockDocument())
            using (Transaction tr = doc.Database.TransactionManager.StartTransaction())
            {
                tr.GetObject(id, OpenMode.ForWrite).Erase();
                tr.Commit();
            }
        }
    }
}

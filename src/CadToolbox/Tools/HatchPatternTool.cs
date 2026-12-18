using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using CadToolbox.Sdk;
using Microsoft.Win32;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace CadToolbox.Tools
{
    /// <summary>
    /// 自定义填充图案（模板式交互）：
    /// 1. 参数页填图案名/单元尺寸/存储路径 → 2. 生成模板框放到图形区 →
    /// 3. 用户在模板内绘制 → 4. 预览四周平铺效果 → 5. 保存 .pat。
    /// 存储路径二选一并明确显示：默认 = CAD 支持文件目录（HATCH「用户自定义」
    /// 直接可见）；自定义 = 用户选的目录（自动加入支持文件搜索路径，
    /// 重启 CAD 后 HATCH「用户自定义」可见）。
    /// 技术边界：.pat 是直线族定义，直线精确，圆弧/样条折线逼近。
    /// </summary>
    public class HatchPatternTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.hatchpattern";

        public const string TemplateLayer = "DIUDIU_HATCH_TPL";
        public const string PreviewLayer = "DIUDIU_HATCH_PREVIEW";

        // 参数（参数页与各步命令共用同一实例状态）
        public string PatternName { get; set; } = "MY_PATTERN";
        public double TemplateWidth { get; set; } = 100;
        public double TemplateHeight { get; set; } = 100;
        public int CurveSegments { get; set; } = 16;
        public bool UseCustomPath { get; set; } = false;
        public string CustomDirectory { get; set; } = "";

        // 模板状态
        private Point3d? _templateOrigin;

        public UserControl CreateParameterView() => new HatchParameterView(this);

        /// <summary>无参数直达时打开参数页（Execute 不直接执行，流程在参数页里走）。</summary>
        public void Execute(PluginContext context) =>
            Ui.ToolboxWindow.OpenTool(FindSelf());

        private Plugins.ToolEntry FindSelf()
        {
            Plugins.PluginManager.Initialize();
            foreach (var t in Plugins.PluginManager.Tools)
                if (t.Id == Id) return t;
            return null;
        }

        // ---------------- 第 2 步：生成模板 ----------------

        public void GenerateTemplate()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;

            if (TemplateWidth <= 0 || TemplateHeight <= 0)
            {
                ed.WriteMessage("\n[丢丢工具] 模板宽高必须大于 0。");
                return;
            }

            var prompt = new PromptPointOptions("\n点选模板框左下角位置：");
            var result = ed.GetPoint(prompt);
            if (result.Status != PromptStatus.OK) return;

            _templateOrigin = result.Value;
            double w = TemplateWidth, h = TemplateHeight;
            var o = result.Value;

            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                EnsureLayer(doc.Database, tr, TemplateLayer, 2); // 黄
                var space = (BlockTableRecord)tr.GetObject(
                    doc.Database.CurrentSpaceId, OpenMode.ForWrite);

                // 模板框
                var rect = new Polyline();
                rect.AddVertexAt(0, new Point2d(o.X, o.Y), 0, 0, 0);
                rect.AddVertexAt(1, new Point2d(o.X + w, o.Y), 0, 0, 0);
                rect.AddVertexAt(2, new Point2d(o.X + w, o.Y + h), 0, 0, 0);
                rect.AddVertexAt(3, new Point2d(o.X, o.Y + h), 0, 0, 0);
                rect.Closed = true;
                rect.Layer = TemplateLayer;
                space.AppendEntity(rect);
                tr.AddNewlyCreatedDBObject(rect, true);

                // 中心十字（辅助对齐）
                AddLine(space, tr, TemplateLayer,
                    new Point3d(o.X + w / 2, o.Y, 0), new Point3d(o.X + w / 2, o.Y + h, 0));
                AddLine(space, tr, TemplateLayer,
                    new Point3d(o.X, o.Y + h / 2, 0), new Point3d(o.X + w, o.Y + h / 2, 0));

                // 标注文字
                var text = new DBText
                {
                    Position = new Point3d(o.X, o.Y + h + h * 0.04, 0),
                    Height = Math.Max(h * 0.06, 1),
                    TextString = $"填充模板 {PatternName}  {w:0.##}x{h:0.##}（在框内绘制，不要超出）",
                    Layer = TemplateLayer
                };
                space.AppendEntity(text);
                tr.AddNewlyCreatedDBObject(text, true);

                tr.Commit();
            }
            ed.WriteMessage("\n[丢丢工具] 模板已生成，在框内绘制线条后回参数页点「预览效果」。");
        }

        // ---------------- 第 4 步：预览平铺 ----------------

        public void Preview()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;

            var segments = CollectTemplateSegments(doc, out string error);
            if (segments == null)
            {
                ed.WriteMessage($"\n[丢丢工具] {error}");
                return;
            }

            var o = _templateOrigin.Value;
            double w = TemplateWidth, h = TemplateHeight;

            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                EnsureLayer(doc.Database, tr, PreviewLayer, 3); // 绿
                EraseLayerEntities(doc.Database, tr, PreviewLayer);
                var space = (BlockTableRecord)tr.GetObject(
                    doc.Database.CurrentSpaceId, OpenMode.ForWrite);

                // 四周延申一圈：3x3 平铺，中心是模板本身，周围 8 格画副本
                for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    if (i == 0 && j == 0) continue;
                    foreach (var s in segments)
                    {
                        AddLine(space, tr, PreviewLayer,
                            new Point3d(o.X + s.A.X + i * w, o.Y + s.A.Y + j * h, 0),
                            new Point3d(o.X + s.B.X + i * w, o.Y + s.B.Y + j * h, 0));
                    }
                }

                // 预览外框
                var frame = new Polyline();
                frame.AddVertexAt(0, new Point2d(o.X - w, o.Y - h), 0, 0, 0);
                frame.AddVertexAt(1, new Point2d(o.X + 2 * w, o.Y - h), 0, 0, 0);
                frame.AddVertexAt(2, new Point2d(o.X + 2 * w, o.Y + 2 * h), 0, 0, 0);
                frame.AddVertexAt(3, new Point2d(o.X - w, o.Y + 2 * h), 0, 0, 0);
                frame.Closed = true;
                frame.Layer = PreviewLayer;
                space.AppendEntity(frame);
                tr.AddNewlyCreatedDBObject(frame, true);

                tr.Commit();
            }
            ed.WriteMessage(
                $"\n[丢丢工具] 预览已生成（{segments.Count} 条线段，3x3 平铺）。" +
                "改完模板内图形可再次预览；满意后回参数页点「保存为填充图案」。");
        }

        // ---------------- 第 5 步：保存 .pat ----------------

        public void SavePattern()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;

            var name = (PatternName ?? "").Trim().ToUpperInvariant();
            if (!IsValidPatternName(name))
            {
                ed.WriteMessage("\n[丢丢工具] 图案名不合法：只能用字母、数字、下划线，且不能以数字开头。");
                return;
            }

            var segments = CollectTemplateSegments(doc, out string error);
            if (segments == null)
            {
                ed.WriteMessage($"\n[丢丢工具] {error}");
                return;
            }

            var patText = BuildPatText(name, segments, TemplateWidth, TemplateHeight);
            var dir = ResolveStorageDirectory(doc.Database, out bool isCustom, out string dirError);
            if (dir == null)
            {
                ed.WriteMessage($"\n[丢丢工具] {dirError}");
                return;
            }

            string path;
            try
            {
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, name + ".pat");
                File.WriteAllText(path, patText, Encoding.ASCII);
            }
            catch (Exception ex)
            {
                ed.WriteMessage($"\n[丢丢工具] 图案文件写入失败：{ex.Message}");
                return;
            }

            if (isCustom)
            {
                bool added = EnsureSupportPath(dir);
                ed.WriteMessage(
                    $"\n[丢丢工具] 填充图案 {name} 已保存到自定义路径：{path}" +
                    (added
                        ? "\n该目录已加入 CAD 支持文件搜索路径，重启 AutoCAD 后，" +
                          "在 HATCH 对话框的「用户自定义」里即可选到。"
                        : "\n注意：未能自动把该目录加入支持文件搜索路径，" +
                          "请在「选项→文件→支持文件搜索路径」里手动添加，重启后 HATCH「用户自定义」可见。"));
            }
            else
            {
                ed.WriteMessage(
                    $"\n[丢丢工具] 填充图案 {name} 已保存到默认路径：{path}" +
                    "\n现在用 HATCH 命令，在「用户自定义」图案里即可选到它。");
            }
        }

        public void ClearTemplateAndPreview()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                EraseLayerEntities(doc.Database, tr, TemplateLayer);
                EraseLayerEntities(doc.Database, tr, PreviewLayer);
                tr.Commit();
            }
            _templateOrigin = null;
            doc.Editor.WriteMessage("\n[丢丢工具] 模板与预览已清除（模板内你画的图形保留）。");
        }

        // ---------------- 存储路径 ----------------

        /// <summary>默认存储目录 = acad.pat 所在的支持文件目录。</summary>
        public string DefaultStorageDirectory(Database db)
        {
            try
            {
                var acadPat = HostApplicationServices.Current.FindFile(
                    "acad.pat", db, FindFileHint.Default);
                if (!string.IsNullOrEmpty(acadPat))
                    return Path.GetDirectoryName(acadPat);
            }
            catch { /* 找不到返回 null，界面会提示 */ }
            return null;
        }

        private string ResolveStorageDirectory(Database db, out bool isCustom, out string error)
        {
            error = null;
            isCustom = UseCustomPath;
            if (UseCustomPath)
            {
                if (string.IsNullOrWhiteSpace(CustomDirectory))
                {
                    error = "已选自定义路径，但还没选择目录。";
                    return null;
                }
                return CustomDirectory.Trim();
            }
            var dir = DefaultStorageDirectory(db);
            if (dir == null)
                error = "找不到 CAD 支持文件目录（acad.pat），请改用自定义路径。";
            return dir;
        }

        /// <summary>
        /// 把目录加入当前配置的支持文件搜索路径（写注册表，
        /// HKCU\Software\Autodesk\AutoCAD\&lt;版本&gt;\&lt;产品&gt;\Profiles\&lt;当前配置&gt;\General 的 ACAD 值）。
        /// 返回是否已确保在路径中。重启 CAD 后生效。
        /// </summary>
        private static bool EnsureSupportPath(string dir)
        {
            try
            {
                var prefix = AcadApp.GetSystemVariable("ACADPREFIX") as string ?? "";
                foreach (var p in prefix.Split(';'))
                    if (string.Equals(p.Trim().TrimEnd('\\'), dir.TrimEnd('\\'),
                            StringComparison.OrdinalIgnoreCase))
                        return true; // 已在搜索路径里

                var profile = AcadApp.GetSystemVariable("CPROFILE") as string;
                using (var acadKey = Registry.CurrentUser.OpenSubKey(
                           @"Software\Autodesk\AutoCAD"))
                {
                    if (acadKey == null) return false;
                    foreach (var ver in acadKey.GetSubKeyNames())
                    using (var verKey = acadKey.OpenSubKey(ver))
                    {
                        if (verKey == null) continue;
                        foreach (var prod in verKey.GetSubKeyNames())
                        {
                            var generalPath = $@"{prod}\Profiles\{profile}\General";
                            using (var general = verKey.OpenSubKey(generalPath, writable: true))
                            {
                                if (general == null) continue;
                                var current = general.GetValue("ACAD") as string ?? "";
                                if (current.IndexOf(dir, StringComparison.OrdinalIgnoreCase) < 0)
                                {
                                    var updated = string.IsNullOrEmpty(current)
                                        ? dir
                                        : current.TrimEnd(';') + ";" + dir;
                                    general.SetValue("ACAD", updated);
                                }
                                return true;
                            }
                        }
                    }
                }
            }
            catch { /* 写注册表失败则如实返回 false，界面提示手动添加 */ }
            return false;
        }

        // ---------------- 模板内图形收集 ----------------

        /// <summary>
        /// 收集模板框内用户绘制的线条（相对模板左下角的二维线段）。
        /// 排除模板/预览图层自身实体。
        /// </summary>
        private List<(Point2d A, Point2d B)> CollectTemplateSegments(
            Document doc, out string error)
        {
            error = null;
            if (_templateOrigin == null)
            {
                error = "还没有模板，请先点「生成模板」。";
                return null;
            }
            var o = _templateOrigin.Value;
            double w = TemplateWidth, h = TemplateHeight;
            var ed = doc.Editor;

            var sel = ed.SelectCrossingWindow(
                new Point3d(o.X, o.Y, 0), new Point3d(o.X + w, o.Y + h, 0));
            if (sel.Status != PromptStatus.OK || sel.Value.Count == 0)
            {
                error = "模板框内没有图形，请先在框内绘制线条。";
                return null;
            }

            var segments = new List<(Point2d, Point2d)>();
            int skipped = 0;
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                foreach (SelectedObject so in sel.Value)
                {
                    if (so == null) continue;
                    var ent = tr.GetObject(so.ObjectId, OpenMode.ForRead) as Entity;
                    if (ent == null) continue;
                    if (ent.Layer == TemplateLayer || ent.Layer == PreviewLayer) continue;
                    if (!CollectSegments(ent, segments, o)) skipped++;
                }
                tr.Commit();
            }

            if (segments.Count == 0)
            {
                error = "模板框内没有可转换的线条（支持直线、多段线、圆弧、圆、样条）。";
                return null;
            }
            if (skipped > 0)
                ed.WriteMessage($"\n[丢丢工具] 跳过不支持实体 {skipped} 个（填充面/文字/块不参与图案）。");
            return segments;
        }

        private bool CollectSegments(Entity ent, List<(Point2d, Point2d)> segments, Point3d origin)
        {
            Point2d Rel(Point3d p) => new Point2d(p.X - origin.X, p.Y - origin.Y);

            switch (ent)
            {
                case Line line:
                    segments.Add((Rel(line.StartPoint), Rel(line.EndPoint)));
                    return true;

                case Polyline pl:
                    for (int i = 0; i < pl.NumberOfVertices; i++)
                    {
                        int j = (i + 1) % pl.NumberOfVertices;
                        if (j == 0 && !pl.Closed) break;
                        var a = pl.GetPoint3dAt(i);
                        var b = pl.GetPoint3dAt(j);
                        if (Math.Abs(pl.GetBulgeAt(i)) < 1e-9 ||
                            pl.GetSegmentType(i) != SegmentType.Arc)
                        {
                            segments.Add((Rel(a), Rel(b)));
                        }
                        else
                        {
                            using (var curve = pl.GetArcSegmentAt(i))
                                AddCurveSamples(curve, segments, origin);
                        }
                    }
                    return true;

                case Circle circle: // 含 Arc
                    using (var curve = circle.GetGeCurve())
                        AddCurveSamples(curve, segments, origin);
                    return true;

                case Spline spline:
                    // 按参数等分取样（GetSamplePoints 在 .NET API 里不存在，2022 实机确认）
                    double start = spline.StartParam, end = spline.EndParam;
                    Point3d prev = spline.GetPointAtParameter(start);
                    for (int i = 1; i <= CurveSegments; i++)
                    {
                        double t = start + (end - start) * i / CurveSegments;
                        Point3d p = spline.GetPointAtParameter(t);
                        segments.Add((Rel(prev), Rel(p)));
                        prev = p;
                    }
                    return true;

                default:
                    return false;
            }
        }

        private void AddCurveSamples(Curve3d curve, List<(Point2d, Point2d)> segments, Point3d origin)
        {
            var interval = curve.GetInterval();
            Point3d prev = curve.EvaluatePoint(interval.LowerBound);
            for (int i = 1; i <= CurveSegments; i++)
            {
                double t = interval.LowerBound
                    + (interval.UpperBound - interval.LowerBound) * i / CurveSegments;
                Point3d p = curve.EvaluatePoint(t);
                segments.Add((new Point2d(prev.X - origin.X, prev.Y - origin.Y),
                              new Point2d(p.X - origin.X, p.Y - origin.Y)));
                prev = p;
            }
        }

        // ---------------- .pat 生成 ----------------

        private string BuildPatText(string name, List<(Point2d A, Point2d B)> segments,
            double w, double h)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"*{name},由丢丢工具生成");
            foreach (var s in segments)
            {
                double x1 = s.A.X, y1 = s.A.Y, x2 = s.B.X, y2 = s.B.Y;
                double dx = x2 - x1, dy = y2 - y1;
                double len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 1e-9) continue;

                double theta = Math.Atan2(dy, dx);
                if (theta > Math.PI / 2 || theta <= -Math.PI / 2)
                {
                    theta += theta > 0 ? -Math.PI : Math.PI;
                    (x1, y1) = (x2, y2);
                }
                double cos = Math.Cos(theta), sin = Math.Sin(theta);
                double angleDeg = theta * 180.0 / Math.PI;
                double period = w * Math.Abs(cos) + h * Math.Abs(sin);

                double deltaX, deltaY;
                if (Math.Abs(theta) <= Math.PI / 4)
                {
                    deltaY = h * cos;
                    deltaX = h * sin;
                }
                else
                {
                    deltaY = -w * sin;
                    deltaX = w * cos;
                    if (deltaY < 0) { deltaY = -deltaY; deltaX = -deltaX; }
                }

                sb.Append(F(angleDeg)).Append(", ")
                  .Append(F(x1)).Append(", ").Append(F(y1)).Append(", ")
                  .Append(F(deltaX)).Append(", ").Append(F(deltaY));
                if (len < period - 1e-9)
                    sb.Append(", ").Append(F(len)).Append(", ").Append(F(-(period - len)));
                sb.AppendLine();
            }
            return sb.ToString();
        }

        // ---------------- 图层/实体小工具 ----------------

        private static void EnsureLayer(Database db, Transaction tr, string name, short colorIndex)
        {
            var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(name)) return;
            lt.UpgradeOpen();
            var layer = new LayerTableRecord
            {
                Name = name,
                Color = Color.FromColorIndex(ColorMethod.ByAci, colorIndex)
            };
            lt.Add(layer);
            tr.AddNewlyCreatedDBObject(layer, true);
        }

        private static void EraseLayerEntities(Database db, Transaction tr, string layerName)
        {
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
            foreach (ObjectId id in space)
            {
                var ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent != null && ent.Layer == layerName)
                {
                    ent.UpgradeOpen();
                    ent.Erase();
                }
            }
        }

        private static void AddLine(BlockTableRecord space, Transaction tr, string layer,
            Point3d a, Point3d b)
        {
            var line = new Line(a, b) { Layer = layer };
            space.AppendEntity(line);
            tr.AddNewlyCreatedDBObject(line, true);
        }

        private static bool IsValidPatternName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 31) return false;
            if (char.IsDigit(name[0])) return false;
            foreach (char c in name)
                if (!char.IsLetterOrDigit(c) && c != '_') return false;
            return true;
        }

        private static string F(double v) =>
            v.ToString("0.######", CultureInfo.InvariantCulture);
    }

    /// <summary>自定义填充图案参数页：四步流程 + 存储路径选择与显示。</summary>
    public class HatchParameterView : UserControl
    {
        public HatchParameterView(HatchPatternTool tool)
        {
            var panel = new StackPanel { Margin = new Thickness(4, 8, 4, 8) };

            TextBlock Label(string text) => new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 12, 0, 4)
            };
            Button StepButton(string text, string command)
            {
                var btn = new Button
                {
                    Content = text,
                    Height = 32,
                    Padding = new Thickness(14, 0, 14, 0),
                    Margin = new Thickness(0, 6, 8, 0),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                btn.Click += (s, e) =>
                {
                    Ui.ToolboxWindow.HideForExecution();
                    AcadHelper.ExecuteCommand(command);
                };
                return btn;
            }

            // 第 1 步：名称与尺寸
            panel.Children.Add(Label("第 1 步：图案名称与模板单元尺寸"));
            var row1 = new StackPanel { Orientation = Orientation.Horizontal };
            var txtName = new TextBox { Text = tool.PatternName, Width = 160, MaxLength = 31 };
            txtName.TextChanged += (s, e) => tool.PatternName = txtName.Text;
            row1.Children.Add(new TextBlock { Text = "名称 ", VerticalAlignment = VerticalAlignment.Center });
            row1.Children.Add(txtName);
            var txtW = new TextBox { Text = tool.TemplateWidth.ToString(CultureInfo.InvariantCulture), Width = 70 };
            txtW.TextChanged += (s, e) =>
            {
                if (double.TryParse(txtW.Text, out double v) && v > 0) tool.TemplateWidth = v;
            };
            var txtH = new TextBox { Text = tool.TemplateHeight.ToString(CultureInfo.InvariantCulture), Width = 70 };
            txtH.TextChanged += (s, e) =>
            {
                if (double.TryParse(txtH.Text, out double v) && v > 0) tool.TemplateHeight = v;
            };
            row1.Children.Add(new TextBlock { Text = "  宽 ", VerticalAlignment = VerticalAlignment.Center });
            row1.Children.Add(txtW);
            row1.Children.Add(new TextBlock { Text = "  高 ", VerticalAlignment = VerticalAlignment.Center });
            row1.Children.Add(txtH);
            panel.Children.Add(row1);

            // 存储路径
            panel.Children.Add(Label("存储路径（决定 HATCH「用户自定义」里能不能直接看到）"));
            var doc = AcadHelper.ActiveDocument;
            var defaultDir = doc != null ? tool.DefaultStorageDirectory(doc.Database) : null;

            var radioDefault = new RadioButton
            {
                Content = "默认路径（CAD 支持文件目录，保存后 HATCH 立即可见）",
                IsChecked = !tool.UseCustomPath,
                Margin = new Thickness(0, 2, 0, 2)
            };
            var radioCustom = new RadioButton
            {
                Content = "自定义路径（自动加入支持文件搜索路径，重启 CAD 后 HATCH 可见）",
                IsChecked = tool.UseCustomPath,
                Margin = new Thickness(0, 2, 0, 2)
            };
            var txtCustom = new TextBox
            {
                Text = tool.CustomDirectory,
                Width = 340,
                IsEnabled = tool.UseCustomPath
            };
            txtCustom.TextChanged += (s, e) => tool.CustomDirectory = txtCustom.Text;
            var btnBrowse = new Button
            {
                Content = "浏览…",
                Padding = new Thickness(10, 2, 10, 2),
                Margin = new Thickness(6, 0, 0, 0),
                IsEnabled = tool.UseCustomPath
            };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    dlg.Description = "选择填充图案存储目录";
                    if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                        txtCustom.Text = dlg.SelectedPath;
                }
            };
            var pathLabel = new TextBlock
            {
                Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(120, 130, 140)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            };
            void RefreshPathLabel()
            {
                pathLabel.Text = tool.UseCustomPath
                    ? "当前存储路径（自定义）：" +
                      (string.IsNullOrWhiteSpace(tool.CustomDirectory) ? "（未选择）" : tool.CustomDirectory)
                    : "当前存储路径（默认）：" + (defaultDir ?? "（未找到 CAD 支持目录）");
            }
            radioDefault.Checked += (s, e) =>
            {
                tool.UseCustomPath = false;
                txtCustom.IsEnabled = btnBrowse.IsEnabled = false;
                RefreshPathLabel();
            };
            radioCustom.Checked += (s, e) =>
            {
                tool.UseCustomPath = true;
                txtCustom.IsEnabled = btnBrowse.IsEnabled = true;
                RefreshPathLabel();
            };
            txtCustom.TextChanged += (s, e) => RefreshPathLabel();

            panel.Children.Add(radioDefault);
            panel.Children.Add(radioCustom);
            var rowCustom = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 2, 0, 0) };
            rowCustom.Children.Add(txtCustom);
            rowCustom.Children.Add(btnBrowse);
            panel.Children.Add(rowCustom);
            panel.Children.Add(pathLabel);
            RefreshPathLabel();

            // 第 2-4 步
            panel.Children.Add(Label("第 2 步：生成模板，在框内绘制"));
            panel.Children.Add(StepButton("生成模板（到图形区点位置）", "TB_HATCH_TEMPLATE"));

            panel.Children.Add(Label("第 3 步：预览四周平铺效果"));
            panel.Children.Add(StepButton("预览效果", "TB_HATCH_PREVIEW"));

            panel.Children.Add(Label("第 4 步：保存"));
            var rowSave = new StackPanel { Orientation = Orientation.Horizontal };
            rowSave.Children.Add(StepButton("保存为填充图案", "TB_HATCH_SAVE"));
            rowSave.Children.Add(StepButton("清除模板与预览", "TB_HATCH_CLEAR"));
            panel.Children.Add(rowSave);

            Content = panel;
        }
    }
}

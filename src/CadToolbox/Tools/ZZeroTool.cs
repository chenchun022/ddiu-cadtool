using System.Windows;
using System.Windows.Controls;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using CadToolbox.Sdk;

namespace CadToolbox.Tools
{
    /// <summary>
    /// 小工具 1-①：框选实体后将 Z 轴归 0。
    /// 处理直线、多段线、三维多段线、圆/圆弧、样条、块参照、文字、标注。
    /// 保守默认：倾斜的圆/圆弧跳过；块定义内部不改（参数页可改）。
    /// </summary>
    public class ZZeroTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.zzero";

        // 参数（参数页与执行共用同一实例状态）
        public bool SkipTilted { get; set; } = true;
        public bool ProcessBlockDefinitions { get; set; } = false;
        public bool ProcessTextAndDimensions { get; set; } = true;

        public UserControl CreateParameterView() => new ZZeroParameterView(this);

        public void Execute(PluginContext context)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;

            var options = new PromptSelectionOptions
            {
                MessageForAdding = "\n框选要 Z 轴归 0 的实体："
            };
            var result = ed.GetSelection(options);
            if (result.Status != PromptStatus.OK) return;

            int processed = 0, skippedTilted = 0, untouched = 0;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                foreach (SelectedObject sel in result.Value)
                {
                    if (sel == null) continue;
                    var ent = tr.GetObject(sel.ObjectId, OpenMode.ForWrite) as Entity;
                    if (ent == null) continue;

                    var r = ZeroEntity(ent, tr);
                    if (r == ZeroResult.Processed) processed++;
                    else if (r == ZeroResult.SkippedTilted) skippedTilted++;
                    else untouched++;
                }
                tr.Commit();
            }

            ed.WriteMessage(
                $"\n[丢丢工具] Z 轴归 0 完成：处理 {processed} 个" +
                (skippedTilted > 0 ? $"，跳过倾斜实体 {skippedTilted} 个" : "") +
                (untouched > 0 ? $"，未处理 {untouched} 个" : "") + "。");
        }

        private enum ZeroResult { Processed, SkippedTilted, Untouched }

        private ZeroResult ZeroEntity(Entity ent, Transaction tr)
        {
            switch (ent)
            {
                case Line line:
                    line.StartPoint = Flat(line.StartPoint);
                    line.EndPoint = Flat(line.EndPoint);
                    return ZeroResult.Processed;

                case Polyline pl:
                    // 轻量多段线顶点是二维的，Z 由标高决定
                    if (!IsFlatNormal(pl.Normal) && SkipTilted)
                        return ZeroResult.SkippedTilted;
                    pl.Normal = Vector3d.ZAxis;
                    pl.Elevation = 0;
                    return ZeroResult.Processed;

                case Polyline3d pl3:
                    foreach (ObjectId vid in pl3)
                    {
                        var v = (PolylineVertex3d)tr.GetObject(vid, OpenMode.ForWrite);
                        v.Position = Flat(v.Position);
                    }
                    return ZeroResult.Processed;

                case Polyline2d pl2:
                    pl2.Elevation = 0;
                    foreach (ObjectId vid in pl2)
                    {
                        var v = (Vertex2d)tr.GetObject(vid, OpenMode.ForWrite);
                        v.Position = Flat(v.Position);
                    }
                    return ZeroResult.Processed;

                case Circle circle: // Arc 是 Circle 的子类，一并覆盖
                    if (!IsFlatNormal(circle.Normal) && SkipTilted)
                        return ZeroResult.SkippedTilted;
                    circle.Normal = Vector3d.ZAxis;
                    circle.Center = Flat(circle.Center);
                    return ZeroResult.Processed;

                case Spline spline:
                    for (int i = 0; i < spline.NumControlPoints; i++)
                        spline.SetControlPointAt(i, Flat(spline.GetControlPointAt(i)));
                    if (spline.HasFitData)
                    {
                        for (int i = 0; i < spline.NumFitPoints; i++)
                            spline.SetFitPointAt(i, Flat(spline.GetFitPointAt(i)));
                    }
                    return ZeroResult.Processed;

                case BlockReference br:
                    br.Position = Flat(br.Position);
                    if (ProcessBlockDefinitions)
                        ZeroBlockDefinition(br, tr);
                    return ZeroResult.Processed;

                case DBText text when ProcessTextAndDimensions:
                    text.Position = Flat(text.Position);
                    return ZeroResult.Processed;

                case MText mtext when ProcessTextAndDimensions:
                    mtext.Location = Flat(mtext.Location);
                    return ZeroResult.Processed;

                case Dimension dim when ProcessTextAndDimensions:
                    dim.Elevation = 0;
                    return ZeroResult.Processed;

                default:
                    return ZeroResult.Untouched;
            }
        }

        private void ZeroBlockDefinition(BlockReference br, Transaction tr)
        {
            // 注意：改块定义会影响全图所有同名块，参数页默认关闭并有警告文案。
            var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
            foreach (ObjectId id in btr)
            {
                var ent = tr.GetObject(id, OpenMode.ForWrite) as Entity;
                if (ent != null) ZeroEntity(ent, tr);
            }
        }

        private static Point3d Flat(Point3d p) => new Point3d(p.X, p.Y, 0);

        private static bool IsFlatNormal(Vector3d n) =>
            n.IsParallelTo(Vector3d.ZAxis, Tolerance.Global);
    }

    /// <summary>Z 轴归 0 的参数页。</summary>
    public class ZZeroParameterView : UserControl
    {
        public ZZeroParameterView(ZZeroTool tool)
        {
            var panel = new StackPanel { Margin = new Thickness(16) };

            panel.Children.Add(new TextBlock
            {
                Text = "框选实体后，将其 Z 坐标归 0。\n处理范围：直线、多段线、圆/圆弧、样条、块参照、文字、标注。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var chkTilted = new CheckBox
            {
                Content = "跳过倾斜实体（法向量不朝上的圆/圆弧/多段线不压平）",
                IsChecked = tool.SkipTilted,
                Margin = new Thickness(0, 4, 0, 4)
            };
            chkTilted.Checked += (s, e) => tool.SkipTilted = true;
            chkTilted.Unchecked += (s, e) => tool.SkipTilted = false;
            panel.Children.Add(chkTilted);

            var chkText = new CheckBox
            {
                Content = "同时处理文字与标注的位置 Z",
                IsChecked = tool.ProcessTextAndDimensions,
                Margin = new Thickness(0, 4, 0, 4)
            };
            chkText.Checked += (s, e) => tool.ProcessTextAndDimensions = true;
            chkText.Unchecked += (s, e) => tool.ProcessTextAndDimensions = false;
            panel.Children.Add(chkText);

            var chkBlock = new CheckBox
            {
                Content = "同时处理块定义内部实体（警告：影响全图所有同名块）",
                IsChecked = tool.ProcessBlockDefinitions,
                Margin = new Thickness(0, 4, 0, 12)
            };
            chkBlock.Checked += (s, e) => tool.ProcessBlockDefinitions = true;
            chkBlock.Unchecked += (s, e) => tool.ProcessBlockDefinitions = false;
            panel.Children.Add(chkBlock);

            var btn = new Button
            {
                Content = "执行（回到图形区框选）",
                Padding = new Thickness(16, 8, 16, 8),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            btn.Click += (s, e) =>
            {
                // 弹窗不在命令上下文，转发到命令行命令执行（参数在工具实例上）
                Ui.ToolboxWindow.HideForExecution();
                AcadHelper.ExecuteCommand("TB_Z0_RUN");
            };
            panel.Children.Add(btn);

            Content = panel;
        }
    }
}

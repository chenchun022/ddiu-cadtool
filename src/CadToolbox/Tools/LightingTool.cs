using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using CadToolbox.Circuits;
using CadToolbox.Layers;
using CadToolbox.Lights;
using CadToolbox.Sdk;

namespace CadToolbox.Tools
{
    /// <summary>
    /// 灯具布置与回路：
    /// - 分区域一键部署：两线中心线 / 区域网格 / 沿单线，三种布置方式，
    ///   可设间距、边距、偏移（mm），灯具带区域名；
    /// - 灯具模块：内嵌射灯/轨道射灯/明装筒灯/内嵌筒灯/吊灯/吸顶灯/
    ///   灯带/面板灯，可设功率；
    /// - 一键连线：按区域或框选，就近串链连到配电箱，
    ///   标注回路编号与线序（WL1-1、WL1-2…）；
    /// - 统计：按类型数量与功率，可导出 CSV。
    /// </summary>
    public class LightingTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.lighting";

        public string TypeCode { get; set; } = "RSPOT";
        public double PowerW { get; set; } = 7;
        public double Spacing { get; set; } = 1500;
        public double SpacingY { get; set; } = 1500;
        public double Margin { get; set; } = 750;
        /// <summary>偏移（mm），正=中心线左侧。</summary>
        public double OffsetMm { get; set; } = 0;
        public string Zone { get; set; } = "";
        public string CircuitPrefix { get; set; } = "WL";
        public int CircuitStart { get; set; } = 1;

        public UserControl CreateParameterView() => new LightingParameterView(this);

        public void Execute(PluginContext context) =>
            Ui.ToolboxWindow.OpenTool(FindSelf());

        internal Plugins.ToolEntry FindSelf()
        {
            Plugins.PluginManager.Initialize();
            foreach (var t in Plugins.PluginManager.Tools)
                if (t.Id == Id) return t;
            return null;
        }

        private LightType CurrentType => LightTypes.Find(TypeCode);

        // ---------- 布置 ----------

        /// <summary>选两条线，沿其中心线等距布置。</summary>
        public void DeployTwoLines()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;

            var line1 = PickLine(ed, "\n选择第一条线：");
            if (line1 == null) return;
            var line2 = PickLine(ed, "\n选择第二条线（灯具布在两线中心线上）：");
            if (line2 == null) return;

            var (start, end) = LightService.CenterLine(
                line1.Value.Item1, line1.Value.Item2,
                line2.Value.Item1, line2.Value.Item2);
            var points = LightService.PointsAlongSegment(
                start, end, Spacing, Margin, OffsetMm);
            PlaceAll(doc, points, "两线中心线");
        }

        /// <summary>沿一条线/多段线段布置（取首尾连线）。</summary>
        public void DeployAlongLine()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var line = PickLine(doc.Editor, "\n选择一条线（沿线布置）：");
            if (line == null) return;
            var points = LightService.PointsAlongSegment(
                line.Value.Item1, line.Value.Item2, Spacing, Margin, OffsetMm);
            PlaceAll(doc, points, "沿线");
        }

        /// <summary>框选区域，网格布置。</summary>
        public void DeployGrid()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;
            var p1 = ed.GetPoint("\n指定区域第一个角点：");
            if (p1.Status != PromptStatus.OK) return;
            var p2 = ed.GetCorner("\n指定区域对角点：", p1.Value);
            if (p2.Status != PromptStatus.OK) return;

            var points = LightService.PointsInGrid(
                p1.Value, p2.Value, Spacing, SpacingY, Margin);
            PlaceAll(doc, points, "区域网格");
        }

        private void PlaceAll(Autodesk.AutoCAD.ApplicationServices.Document doc,
            System.Collections.Generic.List<Point3d> points, string mode)
        {
            if (points.Count == 0)
            {
                doc.Editor.WriteMessage("\n[丢丢工具] 没有可布置的位置（检查间距/边距是否大于区域）。");
                return;
            }
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                foreach (var p in points)
                    LightService.PlaceLight(doc.Database, tr, CurrentType, PowerW, Zone, p);
                tr.Commit();
            }
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] {mode}布置完成：{CurrentType.Name} ×{points.Count}" +
                $"（{PowerW:0.#}W/盏，间距约 {Spacing:0}mm" +
                (string.IsNullOrEmpty(Zone) ? "" : $"，区域「{Zone}」") + "）。");
        }

        private (Point3d, Point3d)? PickLine(Editor ed, string message)
        {
            var prompt = new PromptEntityOptions(message);
            prompt.SetRejectMessage("\n请选择直线或多段线。");
            prompt.AddAllowedClass(typeof(Line), exactMatch: false);
            prompt.AddAllowedClass(typeof(Polyline), exactMatch: false);
            var result = ed.GetEntity(prompt);
            if (result.Status != PromptStatus.OK) return null;

            using (var tr = ed.Document.Database.TransactionManager.StartTransaction())
            {
                var ent = tr.GetObject(result.ObjectId, OpenMode.ForRead);
                (Point3d, Point3d)? seg = null;
                if (ent is Line line)
                    seg = (line.StartPoint, line.EndPoint);
                else if (ent is Polyline pl && pl.NumberOfVertices >= 2)
                    seg = (pl.GetPoint3dAt(0), pl.GetPoint3dAt(pl.NumberOfVertices - 1));
                tr.Commit();
                return seg;
            }
        }

        // ---------- 连线 ----------

        /// <summary>按当前区域名连线（区域为空则全图灯具一条回路）。</summary>
        public void WireByZone()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var lights = LightService.CollectLights(doc.Database, tr,
                    zone: string.IsNullOrEmpty(Zone) ? null : Zone);
                Wire(doc, tr, lights);
                tr.Commit();
            }
        }

        /// <summary>框选灯具连线。</summary>
        public void WireSelected()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var sel = doc.Editor.GetSelection(new PromptSelectionOptions
            {
                MessageForAdding = "\n框选要连成一条回路的灯具："
            });
            if (sel.Status != PromptStatus.OK) return;

            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var lights = LightService.CollectLights(doc.Database, tr,
                    sel.Value.GetObjectIds().ToList());
                Wire(doc, tr, lights);
                tr.Commit();
            }
        }

        private void Wire(Autodesk.AutoCAD.ApplicationServices.Document doc,
            Transaction tr, System.Collections.Generic.List<BlockReference> lights)
        {
            if (lights.Count == 0)
            {
                doc.Editor.WriteMessage("\n[丢丢工具] 没有找到灯具（先布置，或检查区域名）。");
                return;
            }
            var panel = CircuitService.FindPanelPoint(doc.Database, tr);
            var ordered = CircuitService.OrderByNearest(lights, panel);
            string circuitId = $"{CircuitPrefix}{CircuitStart}";
            int count = CircuitService.WireCircuit(doc.Database, tr, ordered, panel,
                circuitId, LayerNames.灯具连线, LayerNames.回路编号);

            double totalPower = lights.Sum(br =>
                double.TryParse(CircuitService.GetAttribute(tr, br, "POWER"),
                    out double w) ? w : 0);
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] 回路 {circuitId} 连线完成：{count} 盏灯，总功率 {totalPower:0.#}W" +
                (panel.HasValue ? "，已连到配电箱。" : "。未找到配电箱块，连线未接箱（放一个配电箱块后重连）。"));
            CircuitStart++;
        }

        // ---------- 统计 ----------

        public void Statistics(bool exportCsv)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            System.Collections.Generic.List<LightService.LightStat> stats;
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                stats = LightService.Statistics(doc.Database, tr);
                tr.Commit();
            }
            if (stats.Count == 0)
            {
                doc.Editor.WriteMessage("\n[丢丢工具] 图中还没有灯具块（DD_LGT_*）。");
                return;
            }
            var lines = stats.Select(s =>
                $"  {s.TypeName}：{s.Count} 盏，{s.TotalPower:0.#}W");
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] 灯具统计（共 {stats.Sum(s => s.Count)} 盏，" +
                $"总功率 {stats.Sum(s => s.TotalPower):0.#}W）：\n" +
                string.Join("\n", lines));

            if (exportCsv)
            {
                var sb = new StringBuilder();
                sb.AppendLine("灯具类型,数量,总功率W");
                foreach (var s in stats)
                    sb.AppendLine($"{s.TypeName},{s.Count},{s.TotalPower:0.#}");
                var path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "丢丢工具-灯具统计.csv");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
                doc.Editor.WriteMessage($"\n[丢丢工具] 统计表已导出：{path}");
            }
        }
    }

    public class LightingParameterView : UserControl
    {
        public LightingParameterView(LightingTool tool)
        {
            var panel = new StackPanel { Margin = new Thickness(4, 8, 4, 8) };

            TextBlock Label(string text) => new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 12, 0, 4)
            };
            Button CmdButton(string text, string command)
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
            StackPanel NumRow(string label, double value, Action<double> set)
            {
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 3, 0, 3)
                };
                row.Children.Add(new TextBlock
                {
                    Text = label, Width = 130,
                    VerticalAlignment = VerticalAlignment.Center
                });
                var txt = new TextBox { Text = value.ToString("0.#"), Width = 90 };
                txt.TextChanged += (s, e) =>
                {
                    if (double.TryParse(txt.Text, out double v)) set(v);
                };
                row.Children.Add(txt);
                return row;
            }

            panel.Children.Add(Label("灯具模块"));
            var combo = new ComboBox
            {
                Width = 180,
                HorizontalAlignment = HorizontalAlignment.Left,
                ItemsSource = LightTypes.All.Select(t => $"{t.Name}（默认 {t.DefaultPower:0.#}W）").ToList(),
                SelectedIndex = LightTypes.All.FindIndex(t => t.Code == tool.TypeCode)
            };
            panel.Children.Add(combo);
            var powerRow = NumRow("功率（W）", tool.PowerW, v => tool.PowerW = v);
            combo.SelectionChanged += (s, e) =>
            {
                if (combo.SelectedIndex < 0) return;
                var type = LightTypes.All[combo.SelectedIndex];
                tool.TypeCode = type.Code;
                tool.PowerW = type.DefaultPower;
                var txt = (TextBox)powerRow.Children[1];
                txt.Text = tool.PowerW.ToString("0.#");
            };
            panel.Children.Add(powerRow);

            var zoneRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 3, 0, 3)
            };
            zoneRow.Children.Add(new TextBlock
            {
                Text = "区域名称", Width = 130,
                VerticalAlignment = VerticalAlignment.Center
            });
            var txtZone = new TextBox { Text = tool.Zone, Width = 160 };
            txtZone.TextChanged += (s, e) => tool.Zone = txtZone.Text.Trim();
            zoneRow.Children.Add(txtZone);
            panel.Children.Add(zoneRow);

            panel.Children.Add(Label("布置参数"));
            panel.Children.Add(NumRow("间距 X（mm）", tool.Spacing, v => tool.Spacing = v));
            panel.Children.Add(NumRow("间距 Y（mm，网格）", tool.SpacingY, v => tool.SpacingY = v));
            panel.Children.Add(NumRow("边距（mm）", tool.Margin, v => tool.Margin = v));
            panel.Children.Add(NumRow("偏移（mm，正=左侧）", tool.OffsetMm, v => tool.OffsetMm = v));

            var rowDeploy = new StackPanel { Orientation = Orientation.Horizontal };
            rowDeploy.Children.Add(CmdButton("两线中心线布置", "TB_LIGHT_TWOLINE"));
            rowDeploy.Children.Add(CmdButton("区域网格布置", "TB_LIGHT_GRID"));
            rowDeploy.Children.Add(CmdButton("沿单线布置", "TB_LIGHT_LINE"));
            panel.Children.Add(rowDeploy);

            panel.Children.Add(Label("回路连线"));
            var circuitRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 3, 0, 3)
            };
            circuitRow.Children.Add(new TextBlock
            {
                Text = "回路前缀/起始号", Width = 130,
                VerticalAlignment = VerticalAlignment.Center
            });
            var txtPrefix = new TextBox { Text = tool.CircuitPrefix, Width = 60 };
            txtPrefix.TextChanged += (s, e) => tool.CircuitPrefix = txtPrefix.Text.Trim();
            var txtStart = new TextBox
            {
                Text = tool.CircuitStart.ToString(), Width = 50,
                Margin = new Thickness(6, 0, 0, 0)
            };
            txtStart.TextChanged += (s, e) =>
            {
                if (int.TryParse(txtStart.Text, out int v) && v > 0) tool.CircuitStart = v;
            };
            circuitRow.Children.Add(txtPrefix);
            circuitRow.Children.Add(txtStart);
            panel.Children.Add(circuitRow);

            var rowWire = new StackPanel { Orientation = Orientation.Horizontal };
            rowWire.Children.Add(CmdButton("按区域一键连线", "TB_LIGHT_WIRE_ZONE"));
            rowWire.Children.Add(CmdButton("框选灯具连线", "TB_LIGHT_WIRE_SEL"));
            panel.Children.Add(rowWire);

            panel.Children.Add(Label("统计"));
            var rowStat = new StackPanel { Orientation = Orientation.Horizontal };
            rowStat.Children.Add(CmdButton("灯具统计", "TB_LIGHT_STAT"));
            rowStat.Children.Add(CmdButton("统计并导出 CSV", "TB_LIGHT_STAT_CSV"));
            panel.Children.Add(rowStat);

            Content = panel;
        }
    }
}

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
using CadToolbox.Modules;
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
        /// <summary>配电箱编号：图中无配电箱块时，线尾标注「接配电箱 {编号}」。</summary>
        public string PanelLabel { get; set; } = "AL1";
        /// <summary>当前选中的自定义灯具模块名（空=用内置类型）。</summary>
        public string CustomModuleName { get; set; } = "";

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
                circuitId, LayerNames.灯具连线, LayerNames.回路编号, PanelLabel);

            double totalPower = lights.Sum(br =>
                double.TryParse(CircuitService.GetAttribute(tr, br, "POWER"),
                    out double w) ? w : 0);
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] 回路 {circuitId} 连线完成：{count} 盏灯，总功率 {totalPower:0.#}W" +
                (panel.HasValue ? "，已连到配电箱。" : $"。线尾已标注接配电箱 {PanelLabel}。"));
            CircuitStart++;
        }

        // ---------- 连续点击放置 / 自定义模块 / 替换 ----------

        /// <summary>连续点击放置当前灯具（Esc/右键结束）。</summary>
        public void PlaceContinuous()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;
            int count = 0;
            while (true)
            {
                var result = ed.GetPoint(
                    $"\n点击放置{CurrentDisplayName()}（Esc 结束，已放 {count} 盏）：");
                if (result.Status != PromptStatus.OK) break;
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    PlaceOne(doc.Database, tr, result.Value);
                    tr.Commit();
                }
                count++;
            }
            ed.WriteMessage($"\n[丢丢工具] 连续放置完成：{CurrentDisplayName()} ×{count}。");
        }

        private string CurrentDisplayName() =>
            string.IsNullOrEmpty(CustomModuleName) ? CurrentType.Name : CustomModuleName;

        /// <summary>放一盏当前灯具（自定义模块优先：符号块存在则用它）。</summary>
        private void PlaceOne(Database db, Transaction tr, Point3d position)
        {
            var custom = string.IsNullOrEmpty(CustomModuleName)
                ? null
                : CustomModuleStore.Load("light")
                    .FirstOrDefault(m => m.Name == CustomModuleName);
            if (custom != null && !string.IsNullOrEmpty(custom.SymbolBlock))
            {
                var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                if (bt.Has(custom.SymbolBlock))
                {
                    var space = (BlockTableRecord)tr.GetObject(
                        db.CurrentSpaceId, OpenMode.ForWrite);
                    var br = new BlockReference(position, bt[custom.SymbolBlock])
                    {
                        LayerId = Layers.LayerService.EnsureLayer(db, tr, LayerNames.天花灯具)
                    };
                    space.AppendEntity(br);
                    tr.AddNewlyCreatedDBObject(br, true);
                    return;
                }
            }
            var type = custom != null
                ? new LightType { Code = "CUSTOM", Name = custom.Name, DefaultPower = custom.PowerW }
                : CurrentType;
            LightService.PlaceLight(db, tr, type,
                custom != null ? custom.PowerW : PowerW, Zone, position);
        }

        /// <summary>把框选的灯具替换为当前类型/功率（保留位置与回路属性）。</summary>
        public void ReplaceSelected()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var sel = doc.Editor.GetSelection(new PromptSelectionOptions
            {
                MessageForAdding = "\n框选要替换的灯具："
            });
            if (sel.Status != PromptStatus.OK) return;

            int count = 0;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var lights = LightService.CollectLights(doc.Database, tr,
                    sel.Value.GetObjectIds().ToList());
                foreach (var old in lights)
                {
                    var pos = old.Position;
                    string circuit = CircuitService.GetAttribute(tr, old, "CIRCUIT");
                    string seq = CircuitService.GetAttribute(tr, old, "SEQ");
                    string zone = CircuitService.GetAttribute(tr, old, "ZONE");
                    old.UpgradeOpen();
                    old.Erase();
                    var placed = LightService.PlaceLight(doc.Database, tr,
                        CurrentType, PowerW,
                        string.IsNullOrEmpty(zone) ? Zone : zone, pos);
                    CircuitService.SetAttribute(tr, placed, "CIRCUIT", circuit);
                    CircuitService.SetAttribute(tr, placed, "SEQ", seq);
                    count++;
                }
                tr.Commit();
            }
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] 已替换 {count} 盏为{CurrentType.Name}（{PowerW:0.#}W）。");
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

    /// <summary>两栏布局：左=模块与布置，右=回路/自定义/统计。</summary>
    public class LightingParameterView : UserControl
    {
        public LightingParameterView(LightingTool tool)
        {
            var grid = new Grid { Margin = new Thickness(4, 8, 4, 8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var left = new StackPanel();
            var right = new StackPanel();
            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 2);
            grid.Children.Add(left);
            grid.Children.Add(right);

            TextBlock Label(string text) => new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 10, 0, 4)
            };
            Button CmdButton(string text, string command)
            {
                var btn = new Button
                {
                    Content = text,
                    Height = 30,
                    Padding = new Thickness(10, 0, 10, 0),
                    Margin = new Thickness(0, 4, 6, 0),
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
                    Margin = new Thickness(0, 2, 0, 2)
                };
                row.Children.Add(new TextBlock
                {
                    Text = label, Width = 110,
                    VerticalAlignment = VerticalAlignment.Center
                });
                var txt = new TextBox { Text = value.ToString("0.#"), Width = 80 };
                txt.TextChanged += (s, e) =>
                {
                    if (double.TryParse(txt.Text, out double v)) set(v);
                };
                row.Children.Add(txt);
                return row;
            }
            StackPanel TextRow(string label, string value, Action<string> set)
            {
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 2, 0, 2)
                };
                row.Children.Add(new TextBlock
                {
                    Text = label, Width = 110,
                    VerticalAlignment = VerticalAlignment.Center
                });
                var txt = new TextBox { Text = value, Width = 130 };
                txt.TextChanged += (s, e) => set(txt.Text.Trim());
                row.Children.Add(txt);
                return row;
            }

            // 左栏：模块 + 布置
            left.Children.Add(Label("灯具模块"));
            var combo = new ComboBox
            {
                Width = 200,
                HorizontalAlignment = HorizontalAlignment.Left,
                ItemsSource = LightTypes.All.Select(t => $"{t.Name}（默认 {t.DefaultPower:0.#}W）").ToList(),
                SelectedIndex = LightTypes.All.FindIndex(t => t.Code == tool.TypeCode)
            };
            left.Children.Add(combo);
            var powerRow = NumRow("功率（W）", tool.PowerW, v => tool.PowerW = v);
            combo.SelectionChanged += (s, e) =>
            {
                if (combo.SelectedIndex < 0) return;
                var type = LightTypes.All[combo.SelectedIndex];
                tool.TypeCode = type.Code;
                tool.CustomModuleName = "";
                tool.PowerW = type.DefaultPower;
                ((TextBox)powerRow.Children[1]).Text = tool.PowerW.ToString("0.#");
            };
            left.Children.Add(powerRow);
            left.Children.Add(TextRow("区域名称", tool.Zone, v => tool.Zone = v));

            left.Children.Add(Label("布置参数"));
            left.Children.Add(NumRow("间距 X（mm）", tool.Spacing, v => tool.Spacing = v));
            left.Children.Add(NumRow("间距 Y（网格）", tool.SpacingY, v => tool.SpacingY = v));
            left.Children.Add(NumRow("边距（mm）", tool.Margin, v => tool.Margin = v));
            left.Children.Add(NumRow("偏移（正=左侧）", tool.OffsetMm, v => tool.OffsetMm = v));

            var rowDeploy = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            rowDeploy.Children.Add(CmdButton("两线中心线布置", "TB_LIGHT_TWOLINE"));
            rowDeploy.Children.Add(CmdButton("区域网格布置", "TB_LIGHT_GRID"));
            rowDeploy.Children.Add(CmdButton("沿单线布置", "TB_LIGHT_LINE"));
            rowDeploy.Children.Add(CmdButton("连续点击放置", "TB_LIGHT_PLACE"));
            rowDeploy.Children.Add(CmdButton("替换选中灯具", "TB_LIGHT_REPLACE"));
            left.Children.Add(rowDeploy);

            // 右栏：回路 + 自定义模块 + 统计
            right.Children.Add(Label("回路连线"));
            right.Children.Add(TextRow("配电箱编号", tool.PanelLabel, v => tool.PanelLabel = v));
            var circuitRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 2, 0, 2)
            };
            circuitRow.Children.Add(new TextBlock
            {
                Text = "回路前缀/起始号", Width = 110,
                VerticalAlignment = VerticalAlignment.Center
            });
            var txtPrefix = new TextBox { Text = tool.CircuitPrefix, Width = 50 };
            txtPrefix.TextChanged += (s, e) => tool.CircuitPrefix = txtPrefix.Text.Trim();
            var txtStart = new TextBox
            {
                Text = tool.CircuitStart.ToString(), Width = 44,
                Margin = new Thickness(6, 0, 0, 0)
            };
            txtStart.TextChanged += (s, e) =>
            {
                if (int.TryParse(txtStart.Text, out int v) && v > 0) tool.CircuitStart = v;
            };
            circuitRow.Children.Add(txtPrefix);
            circuitRow.Children.Add(txtStart);
            right.Children.Add(circuitRow);

            var rowWire = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            rowWire.Children.Add(CmdButton("按区域一键连线", "TB_LIGHT_WIRE_ZONE"));
            rowWire.Children.Add(CmdButton("框选灯具连线", "TB_LIGHT_WIRE_SEL"));
            right.Children.Add(rowWire);
            right.Children.Add(new TextBlock
            {
                Text = "正交走线自动避重叠；图中无配电箱块时线尾标注接配电箱编号。",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
                Margin = new Thickness(0, 4, 0, 0)
            });

            right.Children.Add(Label("自定义模块"));
            var customList = new ComboBox
            {
                Width = 200,
                HorizontalAlignment = HorizontalAlignment.Left,
                ItemsSource = CustomModuleStore.Load("light")
                    .Select(m => $"{m.Name}（{m.PowerW:0.#}W）").ToList()
            };
            customList.SelectionChanged += (s, e) =>
            {
                var mods = CustomModuleStore.Load("light");
                if (customList.SelectedIndex >= 0 &&
                    customList.SelectedIndex < mods.Count)
                {
                    tool.CustomModuleName = mods[customList.SelectedIndex].Name;
                    tool.PowerW = mods[customList.SelectedIndex].PowerW;
                }
            };
            right.Children.Add(customList);
            var txtCustomName = new TextBox { Width = 130, Margin = new Thickness(0, 4, 6, 0) };
            var rowCustom = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
            rowCustom.Children.Add(txtCustomName);
            var btnSaveCustom = new Button
            {
                Content = "存为自定义模块",
                Height = 28,
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(0, 4, 6, 0)
            };
            btnSaveCustom.Click += (s, e) =>
            {
                var name = txtCustomName.Text.Trim();
                if (string.IsNullOrEmpty(name)) return;
                CustomModuleStore.Save(new CustomModule
                {
                    Kind = "light", Name = name, PowerW = tool.PowerW
                });
                tool.CustomModuleName = name;
                Ui.ToolboxWindow.OpenTool(tool.FindSelf());
            };
            rowCustom.Children.Add(btnSaveCustom);
            right.Children.Add(rowCustom);
            right.Children.Add(new TextBlock
            {
                Text = "填名称+左侧功率存为自定义模块，下拉选中后布置/连续放置即用它。",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
                Margin = new Thickness(0, 2, 0, 0)
            });

            right.Children.Add(Label("统计"));
            var rowStat = new WrapPanel();
            rowStat.Children.Add(CmdButton("灯具统计", "TB_LIGHT_STAT"));
            rowStat.Children.Add(CmdButton("统计并导出 CSV", "TB_LIGHT_STAT_CSV"));
            right.Children.Add(rowStat);

            Content = grid;
        }
    }
}

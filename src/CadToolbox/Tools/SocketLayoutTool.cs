using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using CadToolbox.Circuits;
using CadToolbox.Layers;
using CadToolbox.Modules;
using CadToolbox.Sockets;
using CadToolbox.Sdk;

namespace CadToolbox.Tools
{
    /// <summary>
    /// 一键布置插座：
    /// 1. 定义设备：点选一个设备块，编辑它需要的插座类型/数量/高度，
    ///    保存进块定义（同名块共用，随图纸走）；
    /// 2. 一键生成：全图扫描或框选设备模块，按定义在设备旁生成插座符号
    ///    （带类型/高度/所属设备/回路属性，为后续连线配电箱统计预留）；
    /// 3. 统计：按类型+高度汇总全图插座，可导出 CSV。
    /// 未定义的设备按块名关键词套内置默认（电视/冰箱/洗衣机/空调等，
    /// 可用 bundle Contents\Config\socket-defaults.json 覆盖）。
    /// </summary>
    public class SocketLayoutTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.socket";

        /// <summary>生成前清除该设备之前生成的插座（防重复）。</summary>
        public bool ClearOld { get; set; } = true;

        /// <summary>插座回路前缀（普通 WP、24 小时 WP24、380V 三相 TP）。</summary>
        public string CircuitPrefix { get; set; } = "WP";
        public int CircuitStart { get; set; } = 1;
        /// <summary>配电箱编号：图中无配电箱块时，线尾标注「接配电箱 {编号}」。</summary>
        public string PanelLabel { get; set; } = "AL1";

        /// <summary>当前正在编辑的设备定义（点选设备后填入）。</summary>
        public DeviceSocketDefinition CurrentDefinition { get; set; }
        public string CurrentBlockName { get; set; }

        public UserControl CreateParameterView() => new SocketParameterView(this);

        public void Execute(PluginContext context) =>
            Ui.ToolboxWindow.OpenTool(FindSelf());

        internal Plugins.ToolEntry FindSelf()
        {
            Plugins.PluginManager.Initialize();
            foreach (var t in Plugins.PluginManager.Tools)
                if (t.Id == Id) return t;
            return null;
        }

        // ---------- 第 1 步：点选设备，载入定义 ----------

        public void PickDevice()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;

            var prompt = new PromptEntityOptions("\n点选一个设备块（定义它的插座需求）：");
            prompt.SetRejectMessage("\n请选择图块。");
            prompt.AddAllowedClass(typeof(BlockReference), exactMatch: false);
            var result = ed.GetEntity(prompt);
            if (result.Status != PromptStatus.OK) return;

            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var br = (BlockReference)tr.GetObject(result.ObjectId, OpenMode.ForRead);
                var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                CurrentBlockName = btr.Name;
                CurrentDefinition = SocketService.ResolveDefinition(tr, btr)
                    ?? new DeviceSocketDefinition
                    {
                        DeviceName = btr.Name,
                        Requirements = new List<SocketRequirement>
                        {
                            new SocketRequirement { TypeCode = "P10", Count = 1, Height = 300 }
                        }
                    };
                tr.Commit();
            }
            ed.WriteMessage($"\n[丢丢工具] 已载入设备「{CurrentBlockName}」的插座定义，回参数页编辑。");
            Ui.ToolboxWindow.OpenTool(FindSelf());
        }

        /// <summary>把当前编辑的定义保存进块定义。</summary>
        public void SaveCurrentDefinition()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null || CurrentDefinition == null) return;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var bt = (BlockTable)tr.GetObject(doc.Database.BlockTableId, OpenMode.ForRead);
                if (!bt.Has(CurrentBlockName))
                {
                    doc.Editor.WriteMessage($"\n[丢丢工具] 找不到块「{CurrentBlockName}」。");
                    return;
                }
                var btr = (BlockTableRecord)tr.GetObject(bt[CurrentBlockName], OpenMode.ForWrite);
                CurrentDefinition.DeviceName = CurrentBlockName;
                SocketService.SaveDefinition(tr, btr, CurrentDefinition);
                tr.Commit();
            }
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] 设备「{CurrentBlockName}」插座定义已保存" +
                $"（{CurrentDefinition.Requirements.Sum(r => r.Count)} 个插座，同名块共用）。");
        }

        // ---------- 第 2 步：一键生成 ----------

        public void GenerateAll()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var devices = CollectDevices(doc.Database, tr, null);
                var result = SocketService.Generate(doc.Database, tr, devices, ClearOld);
                tr.Commit();
                Report(doc.Editor, result, "全图");
            }
        }

        public void GenerateSelected()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;
            var sel = ed.GetSelection(new PromptSelectionOptions
            {
                MessageForAdding = "\n框选要生成插座的设备模块："
            });
            if (sel.Status != PromptStatus.OK) return;

            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var ids = sel.Value.GetObjectIds().ToList();
                var devices = CollectDevices(doc.Database, tr, ids);
                var result = SocketService.Generate(doc.Database, tr, devices, ClearOld);
                tr.Commit();
                Report(ed, result, "框选");
            }
        }

        /// <summary>
        /// 收集设备实例：有插座定义（图内定义或块名默认）的块参照；
        /// 排除插座符号块自身。ids 为 null 表示全图扫描当前空间。
        /// </summary>
        private List<BlockReference> CollectDevices(Database db, Transaction tr,
            List<ObjectId> ids)
        {
            var list = new List<BlockReference>();
            IEnumerable<ObjectId> source;
            if (ids != null)
            {
                source = ids;
            }
            else
            {
                var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
                source = space.Cast<ObjectId>().ToList();
            }

            foreach (var id in source)
            {
                var br = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
                if (br == null) continue;
                var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                if (btr.Name.StartsWith(SocketService.SymbolPrefix)) continue;
                if (btr.IsLayout || btr.IsAnonymous) continue;
                if (SocketService.ResolveDefinition(tr, btr) != null)
                    list.Add(br);
            }
            return list;
        }

        private void Report(Editor ed, SocketService.GenerateResult result, string scope)
        {
            if (result.Devices == 0)
            {
                ed.WriteMessage(
                    $"\n[丢丢工具] {scope}没有找到已定义插座需求的设备。" +
                    "先点选设备定义，或确认块名含电视/冰箱/空调等关键词可套默认。");
                return;
            }
            var detail = string.Join("，",
                result.ByType.Select(kv => $"{kv.Key}×{kv.Value}"));
            ed.WriteMessage(
                $"\n[丢丢工具] 插座布置完成：{result.Devices} 个设备，生成 {result.Sockets} 个插座（{detail}）。" +
                "\n插座排在设备下方，可整体移动微调；属性含类型/高度/所属设备。");
        }

        // ---------- 连线：按 24h / 电压分回路 ----------

        public void WireAll()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                Wire(doc, tr, SocketService.CollectSockets(doc.Database, tr));
                tr.Commit();
            }
        }

        public void WireSelected()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var sel = doc.Editor.GetSelection(new PromptSelectionOptions
            {
                MessageForAdding = "\n框选要连线的插座："
            });
            if (sel.Status != PromptStatus.OK) return;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                Wire(doc, tr, SocketService.CollectSockets(
                    doc.Database, tr, sel.Value.GetObjectIds().ToList()));
                tr.Commit();
            }
        }

        /// <summary>
        /// 自动分回路：380V 单独回路（TP）、24 小时单独回路（WP24）、
        /// 其余普通回路（WP），各自就近串链连到配电箱并标线序。
        /// </summary>
        private void Wire(Autodesk.AutoCAD.ApplicationServices.Document doc,
            Transaction tr, List<BlockReference> sockets)
        {
            if (sockets.Count == 0)
            {
                doc.Editor.WriteMessage("\n[丢丢工具] 没有找到插座（先一键生成）。");
                return;
            }
            var panel = CircuitService.FindPanelPoint(doc.Database, tr);
            var groups = sockets.GroupBy(br =>
            {
                string volt = CircuitService.GetAttribute(tr, br, "VOLT");
                string h24 = CircuitService.GetAttribute(tr, br, "H24");
                if (volt == "380") return "TP";
                if (h24 == "1") return CircuitPrefix + "24";
                return CircuitPrefix;
            });

            int n = CircuitStart;
            var report = new List<string>();
            foreach (var group in groups)
            {
                string circuitId = $"{group.Key}{n++}";
                var ordered = CircuitService.OrderByNearest(group.ToList(), panel);
                int count = CircuitService.WireCircuit(doc.Database, tr, ordered, panel,
                    circuitId, LayerNames.插座连线, LayerNames.回路编号, PanelLabel);
                report.Add($"{circuitId}×{count}");
            }
            CircuitStart = n;
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] 插座连线完成：{string.Join("，", report)}" +
                (panel.HasValue ? "，已连到配电箱。" : $"。线尾已标注接配电箱 {PanelLabel}。"));
        }

        // ---------- 连续点击放置 / 替换 ----------

        /// <summary>
        /// 连续点击放置插座：用当前定义的第一条需求（类型/高度/用途/
        /// 电压/24h），Esc 结束。未选设备时默认五孔 H:300。
        /// </summary>
        public void PlaceContinuous()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;
            var req = CurrentDefinition?.Requirements.FirstOrDefault()
                ?? new SocketRequirement();
            var type = SocketTypes.Find(req.TypeCode);
            int count = 0;
            while (true)
            {
                var result = ed.GetPoint(
                    $"\n点击放置{type.Name}" +
                    (string.IsNullOrEmpty(req.Usage) ? "" : $"（{req.Usage}）") +
                    $" H:{req.Height}（Esc 结束，已放 {count} 个）：");
                if (result.Status != PromptStatus.OK) break;
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    PlaceOneSocket(doc.Database, tr, type, req, result.Value);
                    tr.Commit();
                }
                count++;
            }
            ed.WriteMessage($"\n[丢丢工具] 连续放置完成：{type.Name} ×{count}。");
        }

        private void PlaceOneSocket(Database db, Transaction tr,
            SocketType type, SocketRequirement req, Autodesk.AutoCAD.Geometry.Point3d pos)
        {
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
            var br = new BlockReference(pos,
                SocketService.EnsureSymbolBlock(db, tr, type))
            {
                LayerId = Layers.LayerService.EnsureLayer(db, tr, type.Layer)
            };
            space.AppendEntity(br);
            tr.AddNewlyCreatedDBObject(br, true);
            SocketService.SetSocketAttributes(tr, br, type, req, "手动放置");
        }

        /// <summary>把框选插座替换为当前定义第一条需求（保留位置/回路）。</summary>
        public void ReplaceSelected()
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var sel = doc.Editor.GetSelection(new PromptSelectionOptions
            {
                MessageForAdding = "\n框选要替换的插座："
            });
            if (sel.Status != PromptStatus.OK) return;
            var req = CurrentDefinition?.Requirements.FirstOrDefault()
                ?? new SocketRequirement();
            var type = SocketTypes.Find(req.TypeCode);

            int count = 0;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var sockets = SocketService.CollectSockets(doc.Database, tr,
                    sel.Value.GetObjectIds().ToList());
                foreach (var old in sockets)
                {
                    var pos = old.Position;
                    string circuit = CircuitService.GetAttribute(tr, old, "CIRCUIT");
                    string seq = CircuitService.GetAttribute(tr, old, "SEQ");
                    old.UpgradeOpen();
                    old.Erase();
                    var space = (BlockTableRecord)tr.GetObject(
                        doc.Database.CurrentSpaceId, OpenMode.ForWrite);
                    var br = new BlockReference(pos,
                        SocketService.EnsureSymbolBlock(doc.Database, tr, type))
                    {
                        LayerId = Layers.LayerService.EnsureLayer(
                            doc.Database, tr, type.Layer)
                    };
                    space.AppendEntity(br);
                    tr.AddNewlyCreatedDBObject(br, true);
                    SocketService.SetSocketAttributes(tr, br, type, req, "替换");
                    CircuitService.SetAttribute(tr, br, "CIRCUIT", circuit);
                    CircuitService.SetAttribute(tr, br, "SEQ", seq);
                    count++;
                }
                tr.Commit();
            }
            doc.Editor.WriteMessage($"\n[丢丢工具] 已替换 {count} 个插座为{type.Name}。");
        }

        // ---------- 第 3 步：统计 ----------

        public void Statistics(bool exportCsv)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            Dictionary<string, int> stats;
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                stats = SocketService.Statistics(doc.Database, tr);
                tr.Commit();
            }
            if (stats.Count == 0)
            {
                doc.Editor.WriteMessage("\n[丢丢工具] 图中还没有插座块（DD_SKT_*）。");
                return;
            }
            var lines = stats.OrderByDescending(kv => kv.Value)
                .Select(kv => $"  {kv.Key}：{kv.Value} 个");
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] 插座统计（共 {stats.Values.Sum()} 个）：\n" +
                string.Join("\n", lines));

            if (exportCsv)
            {
                var sb = new StringBuilder();
                sb.AppendLine("插座类型（高度）,数量");
                foreach (var kv in stats.OrderByDescending(kv => kv.Value))
                    sb.AppendLine($"{kv.Key},{kv.Value}");
                var path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "丢丢工具-插座统计.csv");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
                doc.Editor.WriteMessage($"\n[丢丢工具] 统计表已导出：{path}");
            }
        }
    }

    public class SocketParameterView : UserControl
    {
        public SocketParameterView(SocketLayoutTool tool)
        {
            var grid = new Grid { Margin = new Thickness(4, 8, 4, 8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            var panel = new StackPanel();   // 左栏：定义
            var right = new StackPanel();   // 右栏：生成/连线/统计
            Grid.SetColumn(panel, 0);
            Grid.SetColumn(right, 2);
            grid.Children.Add(panel);
            grid.Children.Add(right);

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

            // 第 1 步：定义设备
            panel.Children.Add(Label("第 1 步：定义设备需要的插座"));
            var rowPick = new StackPanel { Orientation = Orientation.Horizontal };
            rowPick.Children.Add(CmdButton("点选设备块", "TB_SOCKET_PICK"));
            rowPick.Children.Add(new TextBlock
            {
                Text = tool.CurrentBlockName == null
                    ? "（未选择设备）"
                    : $"当前设备：{tool.CurrentBlockName}",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 6, 0, 0)
            });
            panel.Children.Add(rowPick);

            if (tool.CurrentDefinition != null)
            {
                var rowsPanel = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
                panel.Children.Add(rowsPanel);

                void RebuildRows()
                {
                    rowsPanel.Children.Clear();
                    foreach (var req in tool.CurrentDefinition.Requirements.ToList())
                    {
                        var row = new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            Margin = new Thickness(0, 3, 0, 3)
                        };
                        var combo = new ComboBox
                        {
                            Width = 150,
                            ItemsSource = SocketTypes.All.Select(t => t.Name).ToList(),
                            SelectedIndex = SocketTypes.All.FindIndex(t => t.Code == req.TypeCode)
                        };
                        combo.SelectionChanged += (s, e) =>
                        {
                            if (combo.SelectedIndex >= 0)
                            {
                                req.TypeCode = SocketTypes.All[combo.SelectedIndex].Code;
                                req.Height = SocketTypes.All[combo.SelectedIndex].DefaultHeight;
                                RebuildRows();
                            }
                        };
                        var txtCount = new TextBox
                        {
                            Text = req.Count.ToString(), Width = 44,
                            Margin = new Thickness(6, 0, 0, 0)
                        };
                        txtCount.TextChanged += (s, e) =>
                        {
                            if (int.TryParse(txtCount.Text, out int v) && v >= 0) req.Count = v;
                        };
                        var txtHeight = new TextBox
                        {
                            Text = req.Height.ToString(), Width = 60,
                            Margin = new Thickness(6, 0, 0, 0)
                        };
                        txtHeight.TextChanged += (s, e) =>
                        {
                            if (int.TryParse(txtHeight.Text, out int v) && v >= 0) req.Height = v;
                        };
                        var txtUsage = new TextBox
                        {
                            Text = req.Usage, Width = 80,
                            Margin = new Thickness(6, 0, 0, 0),
                            ToolTip = "用途，如 收银机/平冷冰箱"
                        };
                        txtUsage.TextChanged += (s, e) => req.Usage = txtUsage.Text.Trim();
                        var comboVolt = new ComboBox
                        {
                            Width = 70,
                            Margin = new Thickness(6, 0, 0, 0),
                            ItemsSource = new List<string> { "220V", "380V" },
                            SelectedIndex = req.Voltage == 380 ? 1 : 0
                        };
                        comboVolt.SelectionChanged += (s, e) =>
                            req.Voltage = comboVolt.SelectedIndex == 1 ? 380 : 220;
                        var chk24 = new CheckBox
                        {
                            Content = "24h",
                            IsChecked = req.Is24H,
                            Margin = new Thickness(6, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            ToolTip = "24 小时供电回路"
                        };
                        chk24.Checked += (s, e) => req.Is24H = true;
                        chk24.Unchecked += (s, e) => req.Is24H = false;
                        var btnDel = new Button
                        {
                            Content = "删",
                            Margin = new Thickness(6, 0, 0, 0),
                            Padding = new Thickness(8, 2, 8, 2)
                        };
                        btnDel.Click += (s, e) =>
                        {
                            tool.CurrentDefinition.Requirements.Remove(req);
                            RebuildRows();
                        };
                        row.Children.Add(combo);
                        row.Children.Add(new TextBlock { Text = " ×", VerticalAlignment = VerticalAlignment.Center });
                        row.Children.Add(txtCount);
                        row.Children.Add(new TextBlock { Text = " H:", VerticalAlignment = VerticalAlignment.Center });
                        row.Children.Add(txtHeight);
                        row.Children.Add(txtUsage);
                        row.Children.Add(comboVolt);
                        row.Children.Add(chk24);
                        row.Children.Add(btnDel);
                        rowsPanel.Children.Add(row);
                    }
                }
                RebuildRows();

                var rowEdit = new StackPanel { Orientation = Orientation.Horizontal };
                var btnAdd = new Button
                {
                    Content = "＋ 添加一种插座",
                    Height = 30,
                    Padding = new Thickness(12, 0, 12, 0),
                    Margin = new Thickness(0, 6, 8, 0)
                };
                btnAdd.Click += (s, e) =>
                {
                    tool.CurrentDefinition.Requirements.Add(new SocketRequirement());
                    RebuildRows();
                };
                var btnSave = new Button
                {
                    Content = "保存定义到设备块",
                    Height = 30,
                    Padding = new Thickness(12, 0, 12, 0),
                    Margin = new Thickness(0, 6, 8, 0)
                };
                btnSave.Click += (s, e) =>
                {
                    Ui.ToolboxWindow.HideForExecution();
                    AcadHelper.ExecuteCommand("TB_SOCKET_SAVEDEF");
                };
                rowEdit.Children.Add(btnAdd);
                rowEdit.Children.Add(btnSave);
                panel.Children.Add(rowEdit);
            }

            // 第 2 步：一键生成（右栏）
            right.Children.Add(Label("第 2 步：一键生成插座"));
            var chkClear = new CheckBox
            {
                Content = "生成前清除该设备之前生成的插座（防重复）",
                IsChecked = tool.ClearOld,
                Margin = new Thickness(0, 2, 0, 2)
            };
            chkClear.Checked += (s, e) => tool.ClearOld = true;
            chkClear.Unchecked += (s, e) => tool.ClearOld = false;
            right.Children.Add(chkClear);

            var rowGen = new WrapPanel();
            rowGen.Children.Add(CmdButton("全图设备一键生成", "TB_SOCKET_GEN_ALL"));
            rowGen.Children.Add(CmdButton("框选设备生成", "TB_SOCKET_GEN_SEL"));
            rowGen.Children.Add(CmdButton("连续点击放置", "TB_SOCKET_PLACE"));
            rowGen.Children.Add(CmdButton("替换选中插座", "TB_SOCKET_REPLACE"));
            right.Children.Add(rowGen);

            // 连线（右栏）
            right.Children.Add(Label("一键连线（自动分 24h / 380V / 普通回路）"));
            var panelRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 2, 0, 2)
            };
            panelRow.Children.Add(new TextBlock
            {
                Text = "配电箱编号", Width = 80,
                VerticalAlignment = VerticalAlignment.Center
            });
            var txtPanel = new TextBox { Text = tool.PanelLabel, Width = 90 };
            txtPanel.TextChanged += (s, e) => tool.PanelLabel = txtPanel.Text.Trim();
            panelRow.Children.Add(txtPanel);
            right.Children.Add(panelRow);
            var rowWire = new WrapPanel();
            rowWire.Children.Add(CmdButton("全图插座连线", "TB_SOCKET_WIRE_ALL"));
            rowWire.Children.Add(CmdButton("框选插座连线", "TB_SOCKET_WIRE_SEL"));
            right.Children.Add(rowWire);
            right.Children.Add(new TextBlock
            {
                Text = "正交走线自动避重叠；无配电箱块时线尾标注接配电箱编号。",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
                Margin = new Thickness(0, 4, 0, 0)
            });

            // 第 3 步：统计（右栏）
            right.Children.Add(Label("第 3 步：统计"));
            var rowStat = new WrapPanel();
            rowStat.Children.Add(CmdButton("插座统计", "TB_SOCKET_STAT"));
            rowStat.Children.Add(CmdButton("统计并导出 CSV", "TB_SOCKET_STAT_CSV"));
            right.Children.Add(rowStat);

            Content = grid;
        }
    }
}

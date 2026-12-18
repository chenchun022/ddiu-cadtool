using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using CadToolbox.Layers;
using CadToolbox.Sdk;

namespace CadToolbox.Tools
{
    /// <summary>
    /// 图层预设工具：一键按施工图标准生成/同步全部预设图层
    /// （颜色、线型、打印线宽、是否打印），也可按分类生成；
    /// 点图层名即切换为当前层（不存在则先建）。
    /// 后续各绘图模块通过 LayerService 自动落到对应预设层。
    /// </summary>
    public class LayerPresetTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.layers";

        /// <summary>同步已有图层属性（颜色/线型/线宽/打印按预设覆盖）。</summary>
        public bool SyncExisting { get; set; } = true;

        public UserControl CreateParameterView() => new LayerPresetParameterView(this);

        public void Execute(PluginContext context) =>
            Ui.ToolboxWindow.OpenTool(FindSelf());

        internal Plugins.ToolEntry FindSelf()
        {
            Plugins.PluginManager.Initialize();
            foreach (var t in Plugins.PluginManager.Tools)
                if (t.Id == Id) return t;
            return null;
        }

        /// <summary>应用预设（命令上下文调用）。categories 为 null = 全部。</summary>
        public void Apply(ICollection<string> categories)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            using (doc.LockDocument())
            {
                var (created, synced) = LayerService.ApplyPresets(
                    doc.Database, categories, SyncExisting);
                doc.Editor.WriteMessage(
                    $"\n[丢丢工具] 图层预设完成：新建 {created} 个" +
                    (SyncExisting ? $"，同步已有 {synced} 个" : "") +
                    $"（预设共 {LayerPresets.All.Count} 个）。");
            }
        }

        /// <summary>切换当前层（不存在先按预设建）。</summary>
        public void SetCurrent(string layerName)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                LayerService.EnsureAndSetCurrent(doc.Database, tr, layerName);
                tr.Commit();
            }
            doc.Editor.WriteMessage($"\n[丢丢工具] 当前图层：{layerName}");
        }

        /// <summary>导出图层预设表为 CSV（桌面）。</summary>
        public void ExportTable()
        {
            var sb = new StringBuilder();
            sb.AppendLine("分类,图层名,颜色ACI,线型,打印线宽mm,打印,备注");
            foreach (var p in LayerPresets.All)
                sb.AppendLine($"{p.Category},{p.Name},{p.ColorIndex},{p.Linetype}," +
                              $"{p.LineWeightMm:0.00},{(p.Plot ? "是" : "否")},{p.Note}");
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "丢丢工具-图层预设表.csv");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            AcadHelper.Editor?.WriteMessage($"\n[丢丢工具] 图层预设表已导出：{path}");
        }
    }

    public class LayerPresetParameterView : UserControl
    {
        public LayerPresetParameterView(LayerPresetTool tool)
        {
            var panel = new StackPanel { Margin = new Thickness(4, 8, 4, 8) };

            var chkSync = new CheckBox
            {
                Content = "同步已有图层属性（颜色/线型/线宽/打印按预设覆盖）",
                IsChecked = tool.SyncExisting,
                Margin = new Thickness(0, 0, 0, 8)
            };
            chkSync.Checked += (s, e) => tool.SyncExisting = true;
            chkSync.Unchecked += (s, e) => tool.SyncExisting = false;
            panel.Children.Add(chkSync);

            var row = new StackPanel { Orientation = Orientation.Horizontal };
            var btnAll = MakeButton("一键生成全部图层");
            btnAll.Click += (s, e) =>
            {
                Ui.ToolboxWindow.HideForExecution();
                AcadHelper.ExecuteCommand("TB_LAYERS_APPLY");
            };
            var btnExport = MakeButton("导出图层表 CSV");
            btnExport.Click += (s, e) => tool.ExportTable();
            row.Children.Add(btnAll);
            row.Children.Add(btnExport);
            panel.Children.Add(row);

            panel.Children.Add(new TextBlock
            {
                Text = "按分类生成 / 点图层名切换为当前层：",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 14, 0, 4)
            });

            var catGrid = new UniformGrid { Columns = 2 };
            panel.Children.Add(catGrid);
            foreach (var cat in LayerPresets.Categories)
            {
                var layers = LayerPresets.All.Where(p => p.Category == cat).ToList();
                var expander = new Expander
                {
                    Header = $"{cat}（{layers.Count}）",
                    IsExpanded = false,
                    Margin = new Thickness(0, 2, 0, 2)
                };
                var inner = new StackPanel { Margin = new Thickness(18, 4, 0, 4) };

                var btnCat = MakeButton($"生成「{cat}」全部图层");
                var capturedCat = cat;
                btnCat.Click += (s, e) =>
                {
                    Ui.ToolboxWindow.HideForExecution();
                    // 分类名经命令参数传递不便，用静态字段暂存
                    LayerPresetCommands.PendingCategory = capturedCat;
                    AcadHelper.ExecuteCommand("TB_LAYERS_APPLY_CAT");
                };
                inner.Children.Add(btnCat);

                foreach (var p in layers)
                {
                    var captured = p;
                    var btn = new Button
                    {
                        Content = $"{p.Name}　·　色{p.ColorIndex} · {p.LineWeightMm:0.00}mm" +
                                  (p.Linetype != "Continuous" ? $" · {p.Linetype}" : "") +
                                  (p.Plot ? "" : " · 不打印"),
                        HorizontalContentAlignment = HorizontalAlignment.Left,
                        Background = Brushes.Transparent,
                        BorderThickness = new Thickness(0),
                        Padding = new Thickness(4, 3, 4, 3),
                        Cursor = System.Windows.Input.Cursors.Hand,
                        ToolTip = "点击切换为当前层"
                    };
                    btn.Click += (s, e) =>
                    {
                        LayerPresetCommands.PendingLayer = captured.Name;
                        AcadHelper.ExecuteCommand("TB_LAYER_SET");
                    };
                    inner.Children.Add(btn);
                }
                expander.Content = inner;
                catGrid.Children.Add(expander);
            }

            Content = panel;
        }

        private static Button MakeButton(string text) => new Button
        {
            Content = text,
            Height = 32,
            Padding = new Thickness(14, 0, 14, 0),
            Margin = new Thickness(0, 0, 8, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            Cursor = System.Windows.Input.Cursors.Hand
        };
    }

    /// <summary>参数页与命令之间传递待处理分类/图层名（命令无参数通道）。</summary>
    public static class LayerPresetCommands
    {
        public static string PendingCategory;
        public static string PendingLayer;
    }
}

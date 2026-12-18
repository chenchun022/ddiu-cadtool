using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using CadToolbox.PlotStyles;
using CadToolbox.Sdk;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace CadToolbox.Tools
{
    /// <summary>
    /// 打印样式：预置 CTB（用户 Trendzone 打印线型改名内置）一键安装
    /// 到 CAD 打印样式目录，并设为当前图纸所有布局的打印样式，
    /// 打印时直接选预置线型。图层颜色层次已与这些 CTB 对齐。
    /// </summary>
    public class PlotStyleTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.plotstyle";

        public UserControl CreateParameterView() => new PlotStyleParameterView(this);

        public void Execute(PluginContext context) =>
            Ui.ToolboxWindow.OpenTool(FindSelf());

        internal Plugins.ToolEntry FindSelf()
        {
            Plugins.PluginManager.Initialize();
            foreach (var t in Plugins.PluginManager.Tools)
                if (t.Id == Id) return t;
            return null;
        }

        /// <summary>CAD 打印样式目录（Plot Styles）。</summary>
        public static string PlotStyleDirectory()
        {
            try
            {
                var root = AcadApp.GetSystemVariable("ROAMABLEROOTPREFIX") as string;
                if (!string.IsNullOrEmpty(root))
                    return Path.Combine(root, "Plotters", "Plot Styles");
            }
            catch { /* 退回 AppData 猜测 */ }
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Autodesk", "AutoCAD 2022", "R24.1", "chs", "Plotters", "Plot Styles");
        }

        /// <summary>安装选中的 CTB 并设为当前图纸打印样式。</summary>
        public void InstallAndApply(EmbeddedPlotStyle style)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;

            var dir = PlotStyleDirectory();
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, style.Name + ".ctb");
            File.WriteAllBytes(path, Convert.FromBase64String(style.Base64));

            using (doc.LockDocument())
            using (var tr = doc.Database.TransactionManager.StartTransaction())
            {
                var layouts = (DBDictionary)tr.GetObject(
                    doc.Database.LayoutDictionaryId, OpenMode.ForRead);
                // 布局的打印样式存在数据库的 PlotSettings 字典里（键 = 布局名），
                // Layout 对象本身没有 PlotStyleSheet 属性（2022 实测）。
                DBDictionary psDict = null;
                if (!doc.Database.PlotSettingsDictionaryId.IsNull)
                    psDict = (DBDictionary)tr.GetObject(
                        doc.Database.PlotSettingsDictionaryId, OpenMode.ForRead);
                int applied = 0;
                foreach (DBDictionaryEntry entry in layouts)
                {
                    var layout = (Layout)tr.GetObject(entry.Value, OpenMode.ForRead);
                    if (psDict == null || !psDict.Contains(layout.LayoutName)) continue;
                    var ps = tr.GetObject(psDict.GetAt(layout.LayoutName), OpenMode.ForWrite)
                        as PlotSettings;
                    if (ps == null) continue;
                    PlotSettingsValidator.Current.SetCurrentStyleSheet(
                        ps, style.Name + ".ctb");
                    applied++;
                }
                tr.Commit();
                doc.Editor.WriteMessage(
                    $"\n[丢丢工具] 已为 {applied} 个布局设置打印样式「{style.Name}.ctb」。");
            }
            doc.Editor.WriteMessage(
                $"\n[丢丢工具] 打印样式「{style.Name}.ctb」已安装并设为当前图纸打印样式" +
                $"（{dir}）。打印对话框里也可直接选它。");
        }

        /// <summary>把全部预置 CTB 安装到打印样式目录（不改当前图纸）。</summary>
        public void InstallAll()
        {
            var dir = PlotStyleDirectory();
            Directory.CreateDirectory(dir);
            foreach (var style in EmbeddedPlotStyles.All)
                File.WriteAllBytes(Path.Combine(dir, style.Name + ".ctb"),
                    Convert.FromBase64String(style.Base64));
            AcadHelper.Editor?.WriteMessage(
                $"\n[丢丢工具] {EmbeddedPlotStyles.All.Count} 个预置打印样式已安装到 {dir}。");
        }
    }

    public class PlotStyleParameterView : UserControl
    {
        public PlotStyleParameterView(PlotStyleTool tool)
        {
            var panel = new StackPanel { Margin = new Thickness(4, 8, 4, 8) };
            panel.Children.Add(new TextBlock
            {
                Text = "预置打印样式（点「安装并应用」设为当前图纸打印线型）：",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 4, 0, 6),
                TextWrapping = TextWrapping.Wrap
            });

            foreach (var style in EmbeddedPlotStyles.All)
            {
                var captured = style;
                var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var text = new StackPanel();
                text.Children.Add(new TextBlock
                {
                    Text = style.Name + ".ctb",
                    FontWeight = FontWeights.SemiBold
                });
                text.Children.Add(new TextBlock
                {
                    Text = style.Description,
                    TextWrapping = TextWrapping.Wrap,
                    Opacity = 0.75
                });
                Grid.SetColumn(text, 0);
                row.Children.Add(text);
                var btn = new Button
                {
                    Content = "安装并应用",
                    Height = 30,
                    Padding = new Thickness(12, 0, 12, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                btn.Click += (s, e) =>
                {
                    PlotStyleCommands.PendingStyle = captured;
                    Ui.ToolboxWindow.HideForExecution();
                    AcadHelper.ExecuteCommand("TB_PLOT_APPLY");
                };
                Grid.SetColumn(btn, 1);
                row.Children.Add(btn);
                panel.Children.Add(row);
            }

            var btnAll = new Button
            {
                Content = "全部安装到打印样式目录",
                Height = 32,
                Padding = new Thickness(14, 0, 14, 0),
                Margin = new Thickness(0, 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnAll.Click += (s, e) =>
            {
                Ui.ToolboxWindow.HideForExecution();
                AcadHelper.ExecuteCommand("TB_PLOT_INSTALL_ALL");
            };
            panel.Children.Add(btnAll);
            Content = panel;
        }
    }

    public static class PlotStyleCommands
    {
        public static EmbeddedPlotStyle PendingStyle;
    }
}

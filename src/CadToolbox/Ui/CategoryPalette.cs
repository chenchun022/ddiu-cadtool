using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Autodesk.AutoCAD.Windows;
using CadToolbox.Plugins;

namespace CadToolbox.Ui
{
    /// <summary>
    /// 分类工具条：每个分类一个 PaletteSet 面板，
    /// CAD 原生停靠机制，可吸附左/右/上/下，可拖拽改位置，位置随 CAD 配置记住。
    /// </summary>
    public static class CategoryPalette
    {
        private static readonly Dictionary<string, PaletteSet> _palettes =
            new Dictionary<string, PaletteSet>();

        /// <summary>显示/隐藏某分类的工具条（不存在则创建）。</summary>
        public static void Toggle(string category)
        {
            if (_palettes.TryGetValue(category, out var existing))
            {
                existing.Visible = !existing.Visible;
                return;
            }

            var palette = new PaletteSet(category, CategoryGuid(category))
            {
                Style = PaletteSetStyles.ShowAutoHideButton
                      | PaletteSetStyles.ShowCloseButton,
                DockEnabled = DockSides.Left | DockSides.Right
                            | DockSides.Top | DockSides.Bottom,
                MinimumSize = new System.Drawing.Size(180, 120),
            };
            palette.AddVisual(category, BuildToolPanel(category));
            palette.Visible = true;
            _palettes[category] = palette;
        }

        private static UserControl BuildToolPanel(string category)
        {
            var panel = new StackPanel { Margin = new Thickness(6) };
            foreach (var tool in PluginManager.Tools.Where(t => t.Category == category))
            {
                var content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(2)
                };
                if (tool.Icon != null)
                {
                    content.Children.Add(new Image
                    {
                        Source = tool.Icon,
                        Width = 20,
                        Height = 20,
                        Margin = new Thickness(0, 0, 6, 0)
                    });
                }
                content.Children.Add(new TextBlock
                {
                    Text = tool.Name,
                    VerticalAlignment = VerticalAlignment.Center
                });

                var btn = new Button
                {
                    Content = content,
                    Margin = new Thickness(0, 2, 0, 2),
                    Padding = new Thickness(6, 5, 6, 5),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    ToolTip = tool.Description,
                    Opacity = tool.IsSupportedHere ? 1.0 : 0.55
                };
                var captured = tool;
                btn.Click += (s, e) => ToolboxWindow.OpenTool(captured);
                panel.Children.Add(btn);
            }
            return new UserControl { Content = panel };
        }

        /// <summary>由分类名生成稳定 Guid，PaletteSet 靠它记住停靠位置。</summary>
        private static Guid CategoryGuid(string category)
        {
            using (var md5 = MD5.Create())
            {
                var hash = md5.ComputeHash(Encoding.UTF8.GetBytes("CadToolbox." + category));
                return new Guid(hash);
            }
        }
    }
}

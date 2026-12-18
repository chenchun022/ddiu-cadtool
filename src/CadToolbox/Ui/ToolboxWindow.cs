using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CadToolbox.Host;
using CadToolbox.Plugins;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace CadToolbox.Ui
{
    /// <summary>
    /// 丢丢工具弹窗（现代化紧凑版）：
    /// 左侧分类导航 + 顶部搜索 + 工具小卡片（图标 + 标题 + 简短说明，自动换行）；
    /// 点击工具进入详情页：使用说明折叠显示，参数区在下，可返回。
    /// 非模态显示；执行工具时自动隐藏回到图形区。
    /// </summary>
    public class ToolboxWindow : Window
    {
        private static ToolboxWindow _instance;

        // 主题色
        private static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(0, 150, 136));
        private static readonly Brush Bg = new SolidColorBrush(Color.FromRgb(245, 246, 248));
        private static readonly Brush CardBg = Brushes.White;
        private static readonly Brush TextMain = new SolidColorBrush(Color.FromRgb(38, 50, 56));
        private static readonly Brush TextSub = new SolidColorBrush(Color.FromRgb(120, 130, 140));
        private static readonly Brush BorderSoft = new SolidColorBrush(Color.FromRgb(226, 230, 234));

        private readonly StackPanel _categoryPanel;
        private readonly WrapPanel _toolList;
        private readonly TextBox _searchBox;
        private readonly Grid _homeGrid;
        private readonly DockPanel _detailPage;
        private readonly ContentControl _parameterHost;
        private readonly TextBlock _detailTitle;
        private readonly TextBlock _detailDesc;
        private readonly Image _detailIcon;
        private string _currentCategory;

        public static void ShowToolbox()
        {
            PluginManager.Initialize();
            if (_instance == null)
            {
                _instance = new ToolboxWindow();
                _instance.Closed += (s, e) => _instance = null;
                AcadApp.ShowModelessWindow(_instance);
            }
            else
            {
                _instance.RefreshAll();
                _instance.Show();
                _instance.Activate();
            }
        }

        /// <summary>执行工具前隐藏弹窗，把焦点还给图形区。</summary>
        public static void HideForExecution() => _instance?.Hide();

        private ToolboxWindow()
        {
            Title = "丢丢工具";
            Width = 900;
            Height = 500;
            MinWidth = 560;
            MinHeight = 380;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Bg;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            FontSize = 13;
            Foreground = TextMain;

            var root = new Grid();
            Content = root;

            // ---------- 主页 ----------
            _homeGrid = new Grid();
            _homeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            _homeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // 左：分类导航
            var left = new DockPanel { Background = CardBg };
            var leftTitle = new TextBlock
            {
                Text = "丢丢工具",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(14, 14, 14, 10)
            };
            DockPanel.SetDock(leftTitle, Dock.Top);
            left.Children.Add(leftTitle);

            var leftButtons = new StackPanel { Margin = new Thickness(10, 0, 10, 10) };
            var btnPalette = SmallButton("当前分类显示为工具条");
            btnPalette.Click += (s, e) =>
            {
                if (_currentCategory != null) CategoryPalette.Toggle(_currentCategory);
            };
            var btnAdd = SmallButton("添加插件…");
            btnAdd.Click += OnAddPlugin;
            leftButtons.Children.Add(btnPalette);
            leftButtons.Children.Add(btnAdd);
            DockPanel.SetDock(leftButtons, Dock.Bottom);
            left.Children.Add(leftButtons);

            _categoryPanel = new StackPanel { Margin = new Thickness(6, 0, 6, 0) };
            left.Children.Add(_categoryPanel);
            Grid.SetColumn(left, 0);
            _homeGrid.Children.Add(left);

            // 右：搜索 + 工具列表
            var right = new DockPanel { Margin = new Thickness(12) };
            _searchBox = new TextBox
            {
                Height = 30,
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 0, 10),
                ToolTip = "搜索工具"
            };
            _searchBox.TextChanged += (s, e) => RefreshTools();
            DockPanel.SetDock(_searchBox, Dock.Top);
            right.Children.Add(_searchBox);

            _toolList = new WrapPanel { Orientation = Orientation.Horizontal };
            var scroll = new ScrollViewer
            {
                Content = _toolList,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            right.Children.Add(scroll);
            Grid.SetColumn(right, 1);
            _homeGrid.Children.Add(right);

            // ---------- 详情页：返回 + 标题 + 说明（折叠）+ 参数 ----------
            _detailPage = new DockPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(12) };

            var header = new StackPanel { Orientation = Orientation.Horizontal };
            var btnBack = SmallButton("← 返回");
            btnBack.Width = 76;
            btnBack.Click += (s, e) => ShowHome();
            _detailIcon = new Image
            {
                Width = 26,
                Height = 26,
                Margin = new Thickness(10, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _detailTitle = new TextBlock
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            header.Children.Add(btnBack);
            header.Children.Add(_detailIcon);
            header.Children.Add(_detailTitle);
            DockPanel.SetDock(header, Dock.Top);
            _detailPage.Children.Add(header);

            _detailDesc = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Foreground = TextSub,
                LineHeight = 20,
                Margin = new Thickness(4, 6, 4, 6)
            };
            var expander = new Expander
            {
                Header = "使用说明",
                IsExpanded = false, // 折叠显示，点开才看
                Margin = new Thickness(0, 10, 0, 4),
                Content = new Border
                {
                    Background = CardBg,
                    BorderBrush = BorderSoft,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Child = _detailDesc,
                    Margin = new Thickness(0, 6, 0, 0)
                }
            };
            DockPanel.SetDock(expander, Dock.Top);
            _detailPage.Children.Add(expander);

            _parameterHost = new ContentControl();
            var paramScroll = new ScrollViewer
            {
                Content = _parameterHost,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            _detailPage.Children.Add(paramScroll);

            root.Children.Add(_homeGrid);
            root.Children.Add(_detailPage);

            RefreshAll();
        }

        private Button SmallButton(string text) => new Button
        {
            Content = text,
            Height = 30,
            Margin = new Thickness(0, 6, 0, 0),
            Padding = new Thickness(8, 0, 8, 0),
            Background = CardBg,
            BorderBrush = BorderSoft,
            Foreground = TextMain,
            Cursor = Cursors.Hand
        };

        private void RefreshAll()
        {
            RefreshCategories();
            RefreshTools();
        }

        private void RefreshCategories()
        {
            _categoryPanel.Children.Clear();
            var cats = PluginManager.Categories.ToList();
            if (_currentCategory == null || !cats.Contains(_currentCategory))
                _currentCategory = cats.FirstOrDefault();

            foreach (var cat in cats)
            {
                bool active = cat == _currentCategory;
                var btn = new Button
                {
                    Content = cat,
                    Height = 34,
                    Margin = new Thickness(0, 2, 0, 2),
                    Padding = new Thickness(12, 0, 8, 0),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Background = active
                        ? new SolidColorBrush(Color.FromRgb(224, 242, 240))
                        : Brushes.Transparent,
                    BorderThickness = new Thickness(active ? 3 : 0, 0, 0, 0),
                    BorderBrush = Accent,
                    Foreground = active ? Accent : TextMain,
                    FontWeight = active ? FontWeights.Bold : FontWeights.Normal,
                    Cursor = Cursors.Hand
                };
                var captured = cat;
                btn.Click += (s, e) =>
                {
                    _currentCategory = captured;
                    RefreshCategories();
                    RefreshTools();
                };
                _categoryPanel.Children.Add(btn);
            }
        }

        private void RefreshTools()
        {
            _toolList.Children.Clear();
            var keyword = (_searchBox.Text ?? "").Trim();
            IEnumerable<ToolEntry> tools = PluginManager.Tools;
            tools = string.IsNullOrEmpty(keyword)
                ? tools.Where(t => t.Category == _currentCategory)
                : tools.Where(t => t.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                                || t.Description.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);

            foreach (var tool in tools)
                _toolList.Children.Add(CreateToolCard(tool));

            if (_toolList.Children.Count == 0)
            {
                _toolList.Children.Add(new TextBlock
                {
                    Text = "没有找到工具",
                    Foreground = TextSub,
                    Margin = new Thickness(6, 12, 0, 0)
                });
            }
        }

        /// <summary>工具小卡片：32px 图标 + 标题 + 简短说明（最多两行），自动换行排列。</summary>
        private Border CreateToolCard(ToolEntry tool)
        {
            var stack = new StackPanel();

            if (tool.Icon != null)
            {
                stack.Children.Add(new Image
                {
                    Source = tool.Icon,
                    Width = 32,
                    Height = 32,
                    HorizontalAlignment = HorizontalAlignment.Left
                });
            }

            stack.Children.Add(new TextBlock
            {
                Text = tool.Name,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 4)
            });

            stack.Children.Add(new TextBlock
            {
                Text = tool.IsSupportedHere
                    ? tool.Description
                    : tool.Description + "（不支持当前 CAD 版本）",
                FontSize = 11.5,
                Foreground = TextSub,
                TextWrapping = TextWrapping.Wrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                LineHeight = 17,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                MaxHeight = 34
            });

            var card = new Border
            {
                Width = 170,
                MinHeight = 112,
                Padding = new Thickness(12, 10, 12, 12),
                Margin = new Thickness(0, 0, 10, 10),
                Background = CardBg,
                BorderBrush = BorderSoft,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Cursor = Cursors.Hand,
                Opacity = tool.IsSupportedHere ? 1.0 : 0.55,
                Child = stack
            };
            card.MouseEnter += (s, e) =>
            {
                card.BorderBrush = Accent;
                card.Background = new SolidColorBrush(Color.FromRgb(248, 252, 251));
            };
            card.MouseLeave += (s, e) =>
            {
                card.BorderBrush = BorderSoft;
                card.Background = CardBg;
            };
            card.MouseLeftButtonUp += (s, e) => OpenTool(tool);
            return card;
        }

        /// <summary>
        /// 打开工具：无参数工具转命令行执行（不在命令上下文不能直调），
        /// 有参数进详情页（说明折叠 + 参数区）。工具条按钮也走这里。
        /// </summary>
        public static void OpenTool(ToolEntry tool)
        {
            if (!tool.IsSupportedHere)
            {
                MessageBox.Show(
                    $"工具「{tool.Name}」不支持当前 CAD 版本。",
                    "丢丢工具", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Sdk.IToolboxPlugin plugin;
            try
            {
                plugin = tool.GetInstance(); // 外部插件在此刻懒加载
            }
            catch (Exception ex)
            {
                MessageBox.Show($"工具「{tool.Name}」加载失败：\n{ex.Message}",
                    "丢丢工具", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var view = plugin.CreateParameterView();
            if (view == null)
            {
                HideForExecution();
                var cmd = Commands.RunCommandByToolId(tool.Id);
                if (cmd != null)
                    Tools.AcadHelper.ExecuteCommand(cmd);
                else
                    plugin.Execute(Tools.AcadHelper.CreateContext());
                return;
            }

            ShowToolbox();
            _instance._detailTitle.Text = tool.Name;
            _instance._detailIcon.Source = tool.Icon;
            _instance._detailDesc.Text =
                string.IsNullOrEmpty(tool.LongDescription) ? tool.Description : tool.LongDescription;
            _instance._parameterHost.Content = view;
            _instance._homeGrid.Visibility = Visibility.Collapsed;
            _instance._detailPage.Visibility = Visibility.Visible;
        }

        private void ShowHome()
        {
            _parameterHost.Content = null;
            _detailPage.Visibility = Visibility.Collapsed;
            _homeGrid.Visibility = Visibility.Visible;
            RefreshAll();
        }

        private void OnAddPlugin(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择插件的 plugin.json",
                Filter = "插件清单 (plugin.json)|plugin.json|所有文件 (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var dir = System.IO.Path.GetDirectoryName(dlg.FileName);
                var entry = PluginManager.AddExternalPlugin(dir);
                _currentCategory = entry.Category;
                RefreshAll();
                MessageBox.Show(
                    $"插件「{entry.Name}」已加入丢丢工具（首次点击时加载）。\n" +
                    "注意：这样添加只在本次会话有效；要长期保留，把插件文件夹放进 bundle 的 Contents\\Plugins\\。",
                    "丢丢工具", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加插件失败：\n{ex.Message}",
                    "丢丢工具", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}

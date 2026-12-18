using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;
using CadToolbox.Host;
using CadToolbox.Sdk;

namespace CadToolbox.Plugins
{
    /// <summary>工具箱里登记的一个工具（内置或外部插件）。</summary>
    public class ToolEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        /// <summary>详细使用说明（工具页折叠区显示）。</summary>
        public string LongDescription { get; set; }
        public BitmapImage Icon { get; set; }
        public bool IsBuiltIn { get; set; }

        /// <summary>外部插件清单；内置工具为 null。</summary>
        public PluginManifest Manifest { get; set; }

        /// <summary>外部插件所在目录；内置工具为 null。</summary>
        public string PluginDirectory { get; set; }

        /// <summary>与当前 CAD 运行时是否匹配（net48 宿主）。</summary>
        public bool IsSupportedHere { get; set; } = true;

        private IToolboxPlugin _instance;

        /// <summary>
        /// 取得插件实例。外部插件在此刻才真正加载程序集（懒加载）；
        /// 加载失败抛异常，由调用方提示用户，不影响其他工具。
        /// </summary>
        public IToolboxPlugin GetInstance()
        {
            if (_instance != null) return _instance;
            if (IsBuiltIn)
                throw new InvalidOperationException("内置工具应在登记时直接提供实例。");

            var asmPath = Path.Combine(PluginDirectory, Manifest.Assembly);
            if (!File.Exists(asmPath))
                throw new FileNotFoundException($"找不到插件程序集：{asmPath}");

            var asm = Assembly.LoadFrom(asmPath);
            var type = asm.GetType(Manifest.EntryType, throwOnError: true);
            _instance = (IToolboxPlugin)Activator.CreateInstance(type);
            return _instance;
        }

        internal void SetBuiltInInstance(IToolboxPlugin instance) => _instance = instance;
    }

    /// <summary>
    /// 插件管理器：登记内置工具、扫描外部插件目录（只读清单）、
    /// 按懒加载策略在首次使用时加载外部插件。
    /// </summary>
    public static class PluginManager
    {
        private static readonly List<ToolEntry> _tools = new List<ToolEntry>();
        private static bool _initialized;

        public static IReadOnlyList<ToolEntry> Tools => _tools;

        public static IEnumerable<string> Categories =>
            _tools.Select(t => t.Category).Distinct();

        /// <summary>当前宿主运行时标识。2020-2024 为 net48；将来 2025 版改为 net8.0-windows。</summary>
        public const string HostFramework = "net48";

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            RegisterBuiltIns();
            ScanExternalPlugins(IconLoader.DefaultPluginsDirectory);
        }

        private static void RegisterBuiltIns()
        {
            AddBuiltIn(new Tools.ZZeroTool(), "清理工具", "Z 轴归 0",
                "框选实体后将线/多段线/曲线/块的 Z 坐标归 0", "zzero-32.png",
                "框选带 Z 高度的实体，一次性把 Z 坐标压回 0 平面。\n" +
                "处理范围：直线、多段线、三维多段线、圆/圆弧、样条、块参照、文字、标注。\n" +
                "默认跳过倾斜的圆/圆弧（压平会改变其平面），默认不改块定义内部" +
                "（改定义会影响全图所有同名块），两项都可在参数里改。\n" +
                "执行后命令行汇报处理/跳过数量，可 Ctrl+Z 撤销。");
            AddBuiltIn(new Tools.PlanViewTool(), "清理工具", "还原默认视角",
                "一键恢复俯视默认视角并缩放至图形范围", "planview-32.png",
                "把当前视口恢复为正上方俯视（Plan），并缩放至图形范围。" +
                "三维视图转乱了、或图纸被斜着看时点一下即可。无参数，点击即执行。");
            AddBuiltIn(new Tools.UcsWorldTool(), "清理工具", "UCS 回归世界",
                "一键将当前 UCS 恢复为世界坐标系", "ucs-32.png",
                "把当前用户坐标系（UCS）恢复为世界坐标系（WCS），UCS 图标同步更新。" +
                "坐标系被改乱、标注方向不对时用。无参数，点击即执行。");
            AddBuiltIn(new Tools.HatchPatternTool(), "填充工具", "自定义填充图案",
                "模板内绘制线条，预览平铺效果后生成填充图案", "hatch-32.png",
                "四步生成自己的填充图案：\n" +
                "1. 填图案名与单元尺寸，选存储路径；\n" +
                "2. 点「生成模板」，在图形区点一个位置放下模板框；\n" +
                "3. 在模板框内绘制线条（不要超出框），点「预览效果」看四周平铺的样子；\n" +
                "4. 满意后点「保存为填充图案」，之后 HATCH 命令里选「用户自定义」即可用到。\n" +
                "说明：直线精确转换，圆弧/样条用短直线逼近；填充面、文字、块不支持。");
            AddBuiltIn(new Tools.RqdTool(), "排布工具", "等距排布 RQD",
                "矩形/图块沿直线等距排布，自动链式标注", "rqd-32.png",
                "沿一条基准直线等距排布矩形或图块，支持均分排满/固定间距/中心对称" +
                "三种方案，生成后自动链式标注（两端空档+单元宽+间距+总长）。\n" +
                "点击后打开 RQD 对话框：选源图块（或填矩形宽高）、选基准直线、" +
                "调间距数量，可预览后生成。\n" +
                "（集成 RQDIST v2.5，标注按图块包框全精度计算。）");
            AddBuiltIn(new Tools.LayerPresetTool(), "图层工具", "图层预设",
                "一键生成施工图标准图层（颜色/线型/打印线宽）", "layers-32.png",
                "按施工图标准一键生成全部预设图层：建筑底图、平面布置、地面、" +
                "天花、墙体拆改、立面、机电点位、标注文字、图纸管理共 9 类，" +
                "每层固定颜色、线型、打印线宽与是否打印。\n" +
                "可按分类生成；已有图层可同步属性；点图层名切换为当前层。\n" +
                "后续各绘图模块自动落到对应预设层（如灯具→天花灯具、插座→插座），" +
                "为一键连线与统计打基础。完整图层表见 docs/图层预设规范.md。");
            AddBuiltIn(new Tools.SocketLayoutTool(), "机电工具", "一键布置插座",
                "为设备定义插座需求，全图一键生成并统计", "socket-32.png",
                "三步：1. 点选设备块，定义它需要的插座类型/数量/高度" +
                "（五孔10A、16A、防水、网线、音频等），保存进块定义，同名块共用；" +
                "2. 全图扫描或框选设备，一键在设备旁生成插座符号" +
                "（带类型/高度/所属设备/回路属性）；" +
                "3. 按类型+高度统计，可导出 CSV。\n" +
                "未定义的设备按块名套默认（电视/冰箱/洗衣机/空调/工位等），" +
                "默认规则可用 Contents\\Config\\socket-defaults.json 覆盖。");
            AddBuiltIn(new Tools.LightingTool(), "机电工具", "灯具布置与回路",
                "分区域布置灯具、一键连线标回路线序、功率统计", "lighting-32.png",
                "灯具模块：内嵌射灯/轨道射灯/明装筒灯/内嵌筒灯/吊灯/吸顶灯/" +
                "灯带/面板灯，可设功率与区域名。\n" +
                "布置三方式：选两条线沿中心线等距布（可设间距/边距/偏移mm）、" +
                "框选区域网格布、沿单线布。\n" +
                "一键连线：按区域或框选，就近串链连到配电箱，" +
                "标注回路编号与线序（WL1-1、WL1-2…）。\n" +
                "统计按类型数量与功率，可导出 CSV。");
            AddBuiltIn(new Tools.PlotStyleTool(), "图层工具", "打印样式",
                "一键安装并应用预置 CTB 打印线型", "layers-32.png",
                "预置 5 个打印样式（Trendzone 线型改名）：丢丢-A1细线（推荐）、" +
                "丢丢-A1、丢丢-A3、丢丢-A3加强、丢丢-极简。\n" +
                "点「安装并应用」写入 CAD 打印样式目录并设为当前图纸所有布局的" +
                "打印样式，打印时直接选预置线型。图层颜色层次已与 CTB 对齐。");
        }

        private static void AddBuiltIn(IToolboxPlugin plugin, string category,
            string name, string description, string iconFile, string longDescription)
        {
            var entry = new ToolEntry
            {
                Id = plugin.Id,
                Name = name,
                Category = category,
                Description = description,
                LongDescription = longDescription,
                Icon = IconLoader.LoadEmbedded(iconFile),
                IsBuiltIn = true,
            };
            entry.SetBuiltInInstance(plugin);
            _tools.Add(entry);
        }

        /// <summary>
        /// 扫描插件目录：每个子文件夹若含 plugin.json 即登记一个工具。
        /// 只读清单、不加载 DLL；清单里声明 loadOnStartup 的才立即加载。
        /// </summary>
        public static void ScanExternalPlugins(string pluginsDir)
        {
            try
            {
                if (!Directory.Exists(pluginsDir)) return;
                foreach (var dir in Directory.GetDirectories(pluginsDir))
                    TryRegisterExternal(dir);
            }
            catch
            {
                // 扫描失败不影响 CAD 启动与内置工具
            }
        }

        /// <summary>
        /// 添加一个外部插件（设置页「添加插件」用）。
        /// 成功返回登记条目；失败抛异常说明原因。
        /// </summary>
        public static ToolEntry AddExternalPlugin(string pluginDir)
        {
            var entry = TryRegisterExternal(pluginDir);
            if (entry == null)
                throw new InvalidOperationException(
                    "该目录下没有有效的 plugin.json，无法添加为插件。");
            return entry;
        }

        private static ToolEntry TryRegisterExternal(string dir)
        {
            var manifestPath = Path.Combine(dir, "plugin.json");
            if (!File.Exists(manifestPath)) return null;

            PluginManifest manifest;
            try
            {
                var json = File.ReadAllText(manifestPath);
                manifest = new JavaScriptSerializer().Deserialize<PluginManifest>(json);
            }
            catch
            {
                return null;
            }
            if (manifest == null || string.IsNullOrEmpty(manifest.Id)) return null;
            if (_tools.Any(t => t.Id == manifest.Id)) return null; // 重复登记跳过

            var supported = manifest.TargetFrameworks == null
                || manifest.TargetFrameworks.Count == 0
                || manifest.TargetFrameworks.Contains(HostFramework);

            var entry = new ToolEntry
            {
                Id = manifest.Id,
                Name = manifest.Name ?? manifest.Id,
                Category = string.IsNullOrEmpty(manifest.Category) ? "外部插件" : manifest.Category,
                Description = manifest.Description ?? "",
                LongDescription = string.IsNullOrEmpty(manifest.LongDescription)
                    ? manifest.Description ?? ""
                    : manifest.LongDescription,
                Icon = string.IsNullOrEmpty(manifest.Icon)
                    ? null
                    : IconLoader.LoadFromFile(Path.Combine(dir, manifest.Icon)),
                IsBuiltIn = false,
                Manifest = manifest,
                PluginDirectory = dir,
                IsSupportedHere = supported,
            };
            _tools.Add(entry);

            if (manifest.LoadOnStartup && supported)
            {
                try { entry.GetInstance(); }
                catch { /* 预加载失败不阻塞启动，首次点击时再报错 */ }
            }
            return entry;
        }
    }
}

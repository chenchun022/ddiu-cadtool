using System;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using CadToolbox.Plugins;

// 告诉 AutoCAD：本程序集的扩展入口与命令类
[assembly: ExtensionApplication(typeof(CadToolbox.Host.ToolboxExtension))]
[assembly: CommandClass(typeof(CadToolbox.Host.Commands))]

namespace CadToolbox.Host
{
    /// <summary>
    /// 插件入口：CAD 启动加载本程序集时调用 Initialize。
    /// 入口形态（用户定版）：经典菜单栏（文件/绘图/工具/帮助那一行）
    /// 增加「丢丢工具」下拉菜单。
    ///
    /// 带图标的菜单做法：COM 的 AcadPopupMenuItem 没有图标接口，只能建纯文字菜单；
    /// 图标只能由 CUIx 的 MenuMacro（SmallImage/LargeImage）提供。所以这里加载
    /// 随 bundle 分发的局部 CUIx（Contents\Cui\Diudiu.cuix）：它是 AutoCAD 原生
    /// 菜单格式，下拉菜单项带 16x16 图标；加载失败时才退回 COM 纯文字菜单兜底。
    /// </summary>
    public class ToolboxExtension : IExtensionApplication
    {
        /// <summary>Diudiu.cuix 里 MenuGroup 的 Name。</summary>
        private const string MenuGroupName = "DIUDIU";
        private const string MenuTitle = "丢丢工具";

        public void Initialize()
        {
            PluginManager.Initialize();
            // 把随 bundle 分发的填充图案库目录加入支持文件搜索路径（HATCH 直接可选）
            EnsurePatternSupportPath();
            // 菜单栏默认可能被关（MENUBAR=0），按用户要求确保显示
            try
            {
                if (Convert.ToInt32(Application.GetSystemVariable("MENUBAR")) == 0)
                    Application.SetSystemVariable("MENUBAR", 1);
            }
            catch { /* 读不到就跳过，不阻塞加载 */ }

            EnsureClassicMenu();
        }

        public void Terminate()
        {
            // 菜单由 CUIx 局部菜单管理，无需清理
        }

        /// <summary>供 TB_MENU 命令调用：菜单丢失/未加载时手动补回。</summary>
        public static void RebuildClassicMenu() => EnsureClassicMenu();

        /// <summary>
        /// 把 Contents\Patterns（导入的 180 个原始 .PAT 图案文件）加入「支持文件搜索路径」，
        /// 这样 HATCH 的「用户自定义」和 HPNAME 能直接按原图案名调用，无需手工配路径。
        /// 通过 COM Preferences.Files.SupportPath 修改：当前会话立即生效并保存到配置。
        /// 已存在则跳过；失败只写日志，不影响插件加载。
        /// </summary>
        private static void EnsurePatternSupportPath()
        {
            try
            {
                var dir = IconLoader.PatternsDirectory.TrimEnd('\\');
                if (!System.IO.Directory.Exists(dir)) return;

                dynamic prefs = Application.Preferences; // COM Preferences（编译期类型为 object）
                dynamic files = prefs.Files;
                string current = (string)files.SupportPath ?? "";
                foreach (var part in current.Split(';'))
                    if (string.Equals(part.Trim().TrimEnd('\\'), dir,
                            StringComparison.OrdinalIgnoreCase))
                        return;

                files.SupportPath = string.IsNullOrEmpty(current)
                    ? dir
                    : current.TrimEnd(';') + ";" + dir;
            }
            catch (System.Exception ex)
            {
                try
                {
                    var log = System.IO.Path.Combine(
                        System.IO.Path.GetTempPath(), "DiudiuToolbox.log");
                    System.IO.File.AppendAllText(log,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 填充图案支持路径添加失败：{ex.Message}\r\n");
                }
                catch { /* 写不了日志就跳过 */ }
            }
        }

        /// <summary>
        /// 确保「丢丢工具」下拉菜单出现在经典菜单栏：
        /// 菜单已在本机菜单栏 → 直接返回；
        /// 局部菜单组已加载（上次加载后随 CAD 启动自动加载）→ 只把它的菜单插进菜单栏；
        /// 都没加载 → 先加载 Diudiu.cuix（等同 CUILOAD 局部菜单），再插入菜单栏。
        /// 任何一步失败都退回 COM 纯文字菜单并写日志。
        /// </summary>
        private static void EnsureClassicMenu()
        {
            try
            {
                dynamic acad = Application.AcadApplication;
                dynamic menuBar = acad.MenuBar;
                dynamic groups = acad.MenuGroups;

                // 1) 已在菜单栏？顺便算好插入位置（放在「帮助」之前，找不到就放最后）
                bool inBar = false;
                int insertAt = menuBar.Count;
                for (int i = 0; i < menuBar.Count; i++)
                {
                    string name = (string)menuBar.Item(i).Name ?? "";
                    if (name.IndexOf(MenuTitle, StringComparison.Ordinal) >= 0) inBar = true;
                    if (name.Contains("帮助") ||
                        name.IndexOf("Help", StringComparison.OrdinalIgnoreCase) >= 0)
                        insertAt = i;
                }
                if (inBar) return;

                // 2) 菜单组是否已加载（持久化的局部菜单会随 CAD 启动自动加载）
                dynamic group = null;
                for (int i = 0; i < groups.Count; i++)
                {
                    dynamic g = groups.Item(i);
                    if (string.Equals((string)g.Name, MenuGroupName,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        group = g;
                        break;
                    }
                }

                // 3) 没加载过就加载随 bundle 分发的局部 CUIx（第二个参数 false = 局部菜单，同 CUILOAD）
                if (group == null)
                {
                    var cuix = IconLoader.CuiFilePath;
                    if (!System.IO.File.Exists(cuix))
                        throw new System.IO.FileNotFoundException(
                            "找不到菜单文件 Diudiu.cuix：" + cuix);
                    group = groups.Load(cuix, false);
                }

                // 4) 把「丢丢工具」下拉菜单插进菜单栏（图标由 CUIx 里的 MenuMacro 提供）
                dynamic pop = FindMenu(group);
                if (pop == null)
                    throw new InvalidOperationException(
                        "Diudiu.cuix 里没有找到「" + MenuTitle + "」下拉菜单，文件可能损坏。");
                pop.InsertInMenuBar(insertAt);
            }
            catch (System.Exception ex)
            {
                LogMenuError(ex);
                AddComFallbackMenu();
            }
        }

        /// <summary>在局部菜单组里找标题含「丢丢工具」的下拉菜单。</summary>
        private static dynamic FindMenu(dynamic group)
        {
            dynamic menus = group.Menus;
            for (int i = 0; i < menus.Count; i++)
            {
                dynamic m = menus.Item(i);
                string name = (string)m.Name ?? "";
                if (name.IndexOf(MenuTitle, StringComparison.Ordinal) >= 0)
                    return m;
            }
            return null;
        }

        /// <summary>
        /// 兜底：CUIx 加载失败时用 COM 在经典菜单栏建纯文字菜单（无图标但功能可用）。
        /// 注意 ActiveX 的 AddMenuItem 不解析 "^C^C" 写法（会原样送命令行报未知命令），
        /// 宏前缀必须用 Chr(3)+Chr(3)（ESC ESC 的 ASCII 等价），即 "\x03\x03"。
        /// </summary>
        private static void AddComFallbackMenu()
        {
            try
            {
                dynamic acad = Application.AcadApplication;
                dynamic menuBar = acad.MenuBar;
                dynamic mainGroup = acad.MenuGroups.Item(0);

                dynamic pop = null;
                for (int i = 0; i < mainGroup.Menus.Count; i++)
                {
                    dynamic m = mainGroup.Menus.Item(i);
                    if (((string)m.Name ?? "").IndexOf(MenuTitle, StringComparison.Ordinal) >= 0)
                    {
                        pop = m;
                        break;
                    }
                }
                if (pop == null)
                    pop = mainGroup.Menus.Add(MenuTitle);
                else
                    for (int i = pop.Count - 1; i >= 0; i--)
                        pop.Item(i).Delete();

                const string Cancel = "\x03\x03";
                pop.AddMenuItem(pop.Count, "打开丢丢工具", Cancel + "_TB_TOOLBOX ");
                pop.AddSeparator(pop.Count);

                dynamic subClean = pop.AddSubMenu(pop.Count, "清理工具");
                subClean.AddMenuItem(subClean.Count, "Z 轴归 0", Cancel + "_TB_Z0 ");
                subClean.AddMenuItem(subClean.Count, "还原默认视角", Cancel + "_TB_PLANVIEW ");
                subClean.AddMenuItem(subClean.Count, "UCS 回归世界", Cancel + "_TB_UCSWORLD ");

                dynamic subHatch = pop.AddSubMenu(pop.Count, "填充工具");
                subHatch.AddMenuItem(subHatch.Count, "自定义填充图案", Cancel + "_TB_HATCHPAT ");

                dynamic subArrange = pop.AddSubMenu(pop.Count, "排布工具");
                subArrange.AddMenuItem(subArrange.Count, "等距排布 RQD", Cancel + "_TB_RQD ");

                dynamic subLayer = pop.AddSubMenu(pop.Count, "图层工具");
                subLayer.AddMenuItem(subLayer.Count, "图层预设", Cancel + "_TB_LAYERS ");
                subLayer.AddMenuItem(subLayer.Count, "一键生成全部图层", Cancel + "_TB_LAYERS_APPLY ");
                subLayer.AddMenuItem(subLayer.Count, "打印样式", Cancel + "_TB_PLOT ");

                dynamic subSocket = pop.AddSubMenu(pop.Count, "机电工具");
                subSocket.AddMenuItem(subSocket.Count, "一键布置插座", Cancel + "_TB_SOCKET ");
                subSocket.AddMenuItem(subSocket.Count, "全图生成插座", Cancel + "_TB_SOCKET_GEN_ALL ");
                subSocket.AddMenuItem(subSocket.Count, "插座统计", Cancel + "_TB_SOCKET_STAT ");
                subSocket.AddMenuItem(subSocket.Count, "灯具布置与回路", Cancel + "_TB_LIGHT ");
                subSocket.AddMenuItem(subSocket.Count, "灯具统计", Cancel + "_TB_LIGHT_STAT ");

                bool inBar = false;
                int insertAt = menuBar.Count;
                for (int i = 0; i < menuBar.Count; i++)
                {
                    string name = (string)menuBar.Item(i).Name ?? "";
                    if (name.IndexOf(MenuTitle, StringComparison.Ordinal) >= 0) inBar = true;
                    if (name.Contains("帮助") ||
                        name.IndexOf("Help", StringComparison.OrdinalIgnoreCase) >= 0)
                        insertAt = i;
                }
                if (!inBar)
                    pop.InsertInMenuBar(insertAt);
            }
            catch (System.Exception ex)
            {
                LogMenuError(ex);
            }
        }

        /// <summary>菜单创建失败不阻塞插件（TB_TOOLBOX 仍可用），但要留痕方便排查。</summary>
        private static void LogMenuError(System.Exception ex)
        {
            try
            {
                var log = System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(), "DiudiuToolbox.log");
                System.IO.File.AppendAllText(log,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 经典菜单创建失败：{ex}\r\n");
                Application.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
                    "\n[丢丢工具] 菜单栏创建失败：可用 TB_MENU 重试，或 TB_TOOLBOX 打开弹窗。详情见 " + log);
            }
            catch { /* 连日志都写不了就放弃，不影响加载 */ }
        }
    }
}

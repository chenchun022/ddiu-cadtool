using Autodesk.AutoCAD.Runtime;
using CadToolbox.Plugins;
using CadToolbox.Tools;
using CadToolbox.Ui;

namespace CadToolbox.Host
{
    /// <summary>
    /// 命令行入口（TB_ 前缀避免与已有命令冲突）。
    /// TB_TOOLBOX 打开丢丢工具；TB_* 打开工具页/直达；
    /// TB_*_RUN 是参数页「执行」转发到的真正执行命令
    /// （弹窗按钮不在命令上下文，必须转命令行执行）。
    /// </summary>
    public class Commands
    {
        [CommandMethod("TB_TOOLBOX", CommandFlags.Modal)]
        public void OpenToolbox() => ToolboxWindow.ShowToolbox();

        /// <summary>手动重建经典菜单栏里的「丢丢工具」菜单（菜单被工作空间/配置弄丢时用）。</summary>
        [CommandMethod("TB_MENU", CommandFlags.Modal)]
        public void RebuildMenu() => ToolboxExtension.RebuildClassicMenu();

        [CommandMethod("TB_Z0", CommandFlags.Modal)]
        public void ZZero() => OpenBuiltIn("com.cadtoolbox.zzero");

        [CommandMethod("TB_Z0_RUN", CommandFlags.Modal)]
        public void ZZeroRun() => RunBuiltIn("com.cadtoolbox.zzero");

        [CommandMethod("TB_PLANVIEW", CommandFlags.Modal)]
        public void PlanView() => RunBuiltIn("com.cadtoolbox.planview");

        [CommandMethod("TB_UCSWORLD", CommandFlags.Modal)]
        public void UcsWorld() => RunBuiltIn("com.cadtoolbox.ucsworld");

        [CommandMethod("TB_HATCHPAT", CommandFlags.Modal)]
        public void HatchPattern() => OpenBuiltIn("com.cadtoolbox.hatchpattern");

        [CommandMethod("TB_HATCH_TEMPLATE", CommandFlags.Modal)]
        public void HatchTemplate() => HatchTool().GenerateTemplate();

        [CommandMethod("TB_HATCH_PREVIEW", CommandFlags.Modal)]
        public void HatchPreview() => HatchTool().Preview();

        [CommandMethod("TB_HATCH_SAVE", CommandFlags.Modal)]
        public void HatchSave() => HatchTool().SavePattern();

        [CommandMethod("TB_HATCH_CLEAR", CommandFlags.Modal)]
        public void HatchClear() => HatchTool().ClearTemplateAndPreview();

        [CommandMethod("TB_RQD", CommandFlags.Modal)]
        public void Rqd() => RunBuiltIn("com.cadtoolbox.rqd");

        [CommandMethod("TB_LAYERS", CommandFlags.Modal)]
        public void Layers() => OpenBuiltIn("com.cadtoolbox.layers");

        [CommandMethod("TB_LAYERS_APPLY", CommandFlags.Modal)]
        public void LayersApply() => LayerTool().Apply(null);

        [CommandMethod("TB_LAYERS_APPLY_CAT", CommandFlags.Modal)]
        public void LayersApplyCat() => LayerTool().Apply(
            LayerPresetCommands.PendingCategory == null
                ? null
                : new System.Collections.Generic.List<string>
                    { LayerPresetCommands.PendingCategory });

        [CommandMethod("TB_LAYER_SET", CommandFlags.Modal)]
        public void LayerSet()
        {
            if (LayerPresetCommands.PendingLayer != null)
                LayerTool().SetCurrent(LayerPresetCommands.PendingLayer);
        }

        [CommandMethod("TB_SOCKET", CommandFlags.Modal)]
        public void Socket() => OpenBuiltIn("com.cadtoolbox.socket");

        [CommandMethod("TB_SOCKET_PICK", CommandFlags.Modal)]
        public void SocketPick() => SocketTool().PickDevice();

        [CommandMethod("TB_SOCKET_SAVEDEF", CommandFlags.Modal)]
        public void SocketSaveDef() => SocketTool().SaveCurrentDefinition();

        [CommandMethod("TB_SOCKET_GEN_ALL", CommandFlags.Modal)]
        public void SocketGenAll() => SocketTool().GenerateAll();

        [CommandMethod("TB_SOCKET_GEN_SEL", CommandFlags.Modal)]
        public void SocketGenSel() => SocketTool().GenerateSelected();

        [CommandMethod("TB_SOCKET_STAT", CommandFlags.Modal)]
        public void SocketStat() => SocketTool().Statistics(exportCsv: false);

        [CommandMethod("TB_SOCKET_STAT_CSV", CommandFlags.Modal)]
        public void SocketStatCsv() => SocketTool().Statistics(exportCsv: true);

        [CommandMethod("TB_SOCKET_WIRE_ALL", CommandFlags.Modal)]
        public void SocketWireAll() => SocketTool().WireAll();

        [CommandMethod("TB_SOCKET_WIRE_SEL", CommandFlags.Modal)]
        public void SocketWireSel() => SocketTool().WireSelected();

        [CommandMethod("TB_LIGHT", CommandFlags.Modal)]
        public void Light() => OpenBuiltIn("com.cadtoolbox.lighting");

        [CommandMethod("TB_LIGHT_TWOLINE", CommandFlags.Modal)]
        public void LightTwoLine() => LightTool().DeployTwoLines();

        [CommandMethod("TB_LIGHT_GRID", CommandFlags.Modal)]
        public void LightGrid() => LightTool().DeployGrid();

        [CommandMethod("TB_LIGHT_LINE", CommandFlags.Modal)]
        public void LightLine() => LightTool().DeployAlongLine();

        [CommandMethod("TB_LIGHT_WIRE_ZONE", CommandFlags.Modal)]
        public void LightWireZone() => LightTool().WireByZone();

        [CommandMethod("TB_LIGHT_WIRE_SEL", CommandFlags.Modal)]
        public void LightWireSel() => LightTool().WireSelected();

        [CommandMethod("TB_LIGHT_STAT", CommandFlags.Modal)]
        public void LightStat() => LightTool().Statistics(exportCsv: false);

        [CommandMethod("TB_LIGHT_STAT_CSV", CommandFlags.Modal)]
        public void LightStatCsv() => LightTool().Statistics(exportCsv: true);

        [CommandMethod("TB_LIGHT_PLACE", CommandFlags.Modal)]
        public void LightPlace() => LightTool().PlaceContinuous();

        [CommandMethod("TB_LIGHT_REPLACE", CommandFlags.Modal)]
        public void LightReplace() => LightTool().ReplaceSelected();

        [CommandMethod("TB_SOCKET_PLACE", CommandFlags.Modal)]
        public void SocketPlace() => SocketTool().PlaceContinuous();

        [CommandMethod("TB_SOCKET_REPLACE", CommandFlags.Modal)]
        public void SocketReplace() => SocketTool().ReplaceSelected();

        [CommandMethod("TB_PLOT", CommandFlags.Modal)]
        public void Plot() => OpenBuiltIn("com.cadtoolbox.plotstyle");

        [CommandMethod("TB_PLOT_APPLY", CommandFlags.Modal)]
        public void PlotApply()
        {
            if (PlotStyleCommands.PendingStyle != null)
                PlotTool().InstallAndApply(PlotStyleCommands.PendingStyle);
        }

        [CommandMethod("TB_PLOT_INSTALL_ALL", CommandFlags.Modal)]
        public void PlotInstallAll() => PlotTool().InstallAll();

        private static PlotStyleTool PlotTool()
        {
            PluginManager.Initialize();
            foreach (var tool in PluginManager.Tools)
                if (tool.Id == "com.cadtoolbox.plotstyle")
                    return (PlotStyleTool)tool.GetInstance();
            return new PlotStyleTool();
        }

        // ---------- 快捷键（短命令，与 TB_* 等效）----------
        // DDT 工具箱 | DLAY 图层 | DSKT 插座 | DLGT 灯具 | DPLT 打印样式
        // DZ0 Z归0 | DHAT 填充 | DRQD 排布 | DGEN 全图生成插座
        // DWIR 插座连线 | DLWR 灯具连线 | DSTA 统计（插座+灯具）

        [CommandMethod("DDT", CommandFlags.Modal)]
        public void ShortcutToolbox() => ToolboxWindow.ShowToolbox();

        [CommandMethod("DLAY", CommandFlags.Modal)]
        public void ShortcutLayers() => OpenBuiltIn("com.cadtoolbox.layers");

        [CommandMethod("DSKT", CommandFlags.Modal)]
        public void ShortcutSocket() => OpenBuiltIn("com.cadtoolbox.socket");

        [CommandMethod("DLGT", CommandFlags.Modal)]
        public void ShortcutLight() => OpenBuiltIn("com.cadtoolbox.lighting");

        [CommandMethod("DPLT", CommandFlags.Modal)]
        public void ShortcutPlot() => OpenBuiltIn("com.cadtoolbox.plotstyle");

        [CommandMethod("DZ0", CommandFlags.Modal)]
        public void ShortcutZZero() => OpenBuiltIn("com.cadtoolbox.zzero");

        [CommandMethod("DHAT", CommandFlags.Modal)]
        public void ShortcutHatch() => OpenBuiltIn("com.cadtoolbox.hatchpattern");

        [CommandMethod("DRQD", CommandFlags.Modal)]
        public void ShortcutRqd() => RunBuiltIn("com.cadtoolbox.rqd");

        [CommandMethod("DGEN", CommandFlags.Modal)]
        public void ShortcutGenSocket() => SocketTool().GenerateAll();

        [CommandMethod("DWIR", CommandFlags.Modal)]
        public void ShortcutWireSocket() => SocketTool().WireAll();

        [CommandMethod("DLWR", CommandFlags.Modal)]
        public void ShortcutWireLight() => LightTool().WireByZone();

        [CommandMethod("DSTA", CommandFlags.Modal)]
        public void ShortcutStats()
        {
            SocketTool().Statistics(exportCsv: false);
            LightTool().Statistics(exportCsv: false);
        }

        private static LightingTool LightTool()
        {
            PluginManager.Initialize();
            foreach (var tool in PluginManager.Tools)
                if (tool.Id == "com.cadtoolbox.lighting")
                    return (LightingTool)tool.GetInstance();
            return new LightingTool();
        }

        private static LayerPresetTool LayerTool()
        {
            PluginManager.Initialize();
            foreach (var tool in PluginManager.Tools)
                if (tool.Id == "com.cadtoolbox.layers")
                    return (LayerPresetTool)tool.GetInstance();
            return new LayerPresetTool();
        }

        private static SocketLayoutTool SocketTool()
        {
            PluginManager.Initialize();
            foreach (var tool in PluginManager.Tools)
                if (tool.Id == "com.cadtoolbox.socket")
                    return (SocketLayoutTool)tool.GetInstance();
            return new SocketLayoutTool();
        }

        private static HatchPatternTool HatchTool()
        {
            PluginManager.Initialize();
            foreach (var tool in PluginManager.Tools)
                if (tool.Id == "com.cadtoolbox.hatchpattern")
                    return (HatchPatternTool)tool.GetInstance();
            return new HatchPatternTool();
        }

        /// <summary>打开工具：有参数页进参数页，无参数直接执行。</summary>
        private static void OpenBuiltIn(string id)
        {
            PluginManager.Initialize();
            foreach (var tool in PluginManager.Tools)
            {
                if (tool.Id != id) continue;
                var plugin = tool.GetInstance();
                if (plugin.CreateParameterView() == null)
                    plugin.Execute(AcadHelper.CreateContext());
                else
                    ToolboxWindow.OpenTool(tool);
                return;
            }
        }

        /// <summary>直接执行工具（参数已保存在工具实例上，参数页设置生效）。</summary>
        private static void RunBuiltIn(string id)
        {
            PluginManager.Initialize();
            foreach (var tool in PluginManager.Tools)
            {
                if (tool.Id != id) continue;
                tool.GetInstance().Execute(AcadHelper.CreateContext());
                return;
            }
        }

        /// <summary>工具卡片/工具条点击无参数工具时，按工具 ID 映射到执行命令。</summary>
        public static string RunCommandByToolId(string id)
        {
            switch (id)
            {
                case "com.cadtoolbox.zzero": return "TB_Z0_RUN";
                case "com.cadtoolbox.planview": return "TB_PLANVIEW";
                case "com.cadtoolbox.ucsworld": return "TB_UCSWORLD";
                case "com.cadtoolbox.rqd": return "TB_RQD";
                default: return null;
            }
        }
    }
}

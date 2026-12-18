using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using CadToolbox.Sdk;

namespace CadToolbox.Tools
{
    /// <summary>内置工具共用的文档/编辑器取得方法。</summary>
    internal static class AcadHelper
    {
        public static Document ActiveDocument =>
            Application.DocumentManager.MdiActiveDocument;

        public static Editor Editor => ActiveDocument?.Editor;

        public static PluginContext CreateContext() =>
            new PluginContext(() => ActiveDocument);

        /// <summary>
        /// 把执行转交命令行命令。
        /// 弹窗/工具条按钮不在 AutoCAD 命令上下文里，直接调用
        /// Editor.GetSelection / Editor.Command 会抛 eNotApplicable；
        /// 统一 SendStringToExecute 到 TB_* 命令里执行（2022 实机验证结论）。
        /// </summary>
        public static void ExecuteCommand(string commandName)
        {
            var doc = ActiveDocument;
            if (doc == null) return;
            doc.SendStringToExecute("_." + commandName + " ", true, false, true);
        }
    }
}

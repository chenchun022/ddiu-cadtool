using System.IO;
using System.Windows.Controls;
using CadToolbox.Host;
using CadToolbox.Sdk;

namespace CadToolbox.Tools
{
    /// <summary>
    /// 等距排布 RQD：集成用户自有 AutoLISP 插件 RQDIST（v2.5 标注精度修复版），
    /// 矩形/图块沿直线等距排布 + 自动链式标注。
    /// lsp 文件随 bundle 放在 Contents\Lisp\RQDIST.lsp；
    /// 首次使用时静默加载（*rq:silent* 抑制其永久安装询问，加载由丢丢工具管理），
    /// 之后直接调 RQD 命令。每个文档的 lisp 命名空间独立，故每次先判空再加载。
    /// </summary>
    public class RqdTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.rqd";

        public UserControl CreateParameterView() => null;

        public void Execute(PluginContext context)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;

            var lispPath = Path.GetFullPath(Path.Combine(
                IconLoader.AssemblyDirectory, "..", "Lisp", "RQDIST.lsp"));
            if (!File.Exists(lispPath))
            {
                doc.Editor.WriteMessage(
                    $"\n[丢丢工具] 找不到 RQDIST.lsp：{lispPath}，请确认 bundle 完整。");
                return;
            }

            // AutoLISP 路径用正斜杠；progn 里判空加载后直接调用命令函数
            var lispPathFwd = lispPath.Replace("\\", "/");
            doc.SendStringToExecute(
                $"(progn (setq *rq:silent* T) (if (null c:RQD) (load \"{lispPathFwd}\")) (c:RQD)) ",
                true, false, true);
        }
    }
}

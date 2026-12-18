using System.Windows.Controls;

namespace CadToolbox.Sdk
{
    /// <summary>
    /// 外部插件与内置工具统一实现的接口。
    /// 插件 DLL 引用 CadToolbox.Sdk.dll，实现本接口即可接入工具箱。
    /// </summary>
    public interface IToolboxPlugin
    {
        /// <summary>全局唯一 ID，建议用反域名格式，如 com.example.mytool。</summary>
        string Id { get; }

        /// <summary>
        /// 返回该工具的参数调节页控件。
        /// 无参数工具（点击即执行）返回 null，工具箱会直接调用 Execute。
        /// </summary>
        UserControl CreateParameterView();

        /// <summary>执行工具。参数页里的「执行」按钮或无参数点击都会走到这里。</summary>
        void Execute(PluginContext context);
    }

    /// <summary>
    /// 执行上下文。刻意不直接暴露 AutoCAD 类型，
    /// 避免 SDK 与具体 CAD 版本的 API 程序集绑定；
    /// 插件需要文档/数据库时，通过 GetActiveDocument() 拿到后自行强转
    /// 为 Autodesk.AutoCAD.ApplicationServices.Document。
    /// </summary>
    public class PluginContext
    {
        private readonly System.Func<object> _getActiveDocument;

        public PluginContext(System.Func<object> getActiveDocument)
        {
            _getActiveDocument = getActiveDocument;
        }

        /// <summary>当前活动文档，实际类型为 Autodesk.AutoCAD.ApplicationServices.Document，可能为 null。</summary>
        public object GetActiveDocument() => _getActiveDocument?.Invoke();
    }
}

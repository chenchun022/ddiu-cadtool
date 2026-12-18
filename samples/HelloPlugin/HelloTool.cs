// 示例外部插件源码：新建 net48 类库工程，引用 CadToolbox.Sdk.dll 与
// AutoCAD 的 AcMgd/AcDbMgd（Copy Local = False），把本文件加入工程编译，
// 得到的 HelloPlugin.dll 与 plugin.json、icon.png 放同一文件夹，
// 再把整个文件夹拷到 bundle 的 Contents\Plugins\ 下（或在工具箱里点「添加插件」）。
using System.Windows.Controls;
using Autodesk.AutoCAD.ApplicationServices;
using CadToolbox.Sdk;

namespace HelloPlugin
{
    public class HelloTool : IToolboxPlugin
    {
        public string Id => "com.example.hello";

        // 无参数工具：返回 null，点击即执行
        public UserControl CreateParameterView() => null;

        public void Execute(PluginContext context)
        {
            var doc = context.GetActiveDocument() as Document;
            doc?.Editor.WriteMessage("\n[示例插件] Hello from external plugin!");
        }
    }
}

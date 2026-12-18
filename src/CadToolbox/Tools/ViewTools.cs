using System.Windows.Controls;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using CadToolbox.Sdk;

namespace CadToolbox.Tools
{
    /// <summary>小工具 1-②：一键还原默认视角（俯视 + 缩放至图形范围）。无参数，点击即执行。</summary>
    public class PlanViewTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.planview";

        public UserControl CreateParameterView() => null;

        public void Execute(PluginContext context)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;

            using (doc.LockDocument())
            using (ViewTableRecord view = ed.GetCurrentView())
            {
                view.ViewDirection = Vector3d.ZAxis; // 正上方俯视
                view.ViewTwist = 0;
                view.Target = Point3d.Origin;
                ed.SetCurrentView(view);
            }
            ed.Command("_.ZOOM", "_E");
            ed.WriteMessage("\n[丢丢工具] 已还原默认视角。");
        }
    }

    /// <summary>小工具 1-③：一键 UCS 回归世界坐标系。无参数，点击即执行。</summary>
    public class UcsWorldTool : IToolboxPlugin
    {
        public string Id => "com.cadtoolbox.ucsworld";

        public UserControl CreateParameterView() => null;

        public void Execute(PluginContext context)
        {
            var doc = AcadHelper.ActiveDocument;
            if (doc == null) return;
            var ed = doc.Editor;

            using (doc.LockDocument())
            {
                ed.CurrentUserCoordinateSystem = Matrix3d.Identity;
            }
            ed.WriteMessage("\n[丢丢工具] UCS 已回归世界坐标系。");
        }
    }
}

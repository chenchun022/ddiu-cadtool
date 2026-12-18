using System.Collections.Generic;

namespace CadToolbox.Sdk
{
    /// <summary>
    /// 插件清单，对应插件目录下的 plugin.json。
    /// 工具箱启动时只读清单登记显示，不加载 DLL（懒加载）；
    /// 首次点击工具时才加载程序集。
    /// </summary>
    public class PluginManifest
    {
        /// <summary>全局唯一 ID，与 IToolboxPlugin.Id 一致。</summary>
        public string Id { get; set; }

        /// <summary>工具名称（工具箱里显示）。</summary>
        public string Name { get; set; }

        /// <summary>所属分类，如「清理工具」「填充工具」。</summary>
        public string Category { get; set; }

        /// <summary>一句话说明（工具列表里显示）。</summary>
        public string Description { get; set; }

        /// <summary>详细使用说明（工具页折叠区显示）；不填则用 Description。</summary>
        public string LongDescription { get; set; }

        /// <summary>图标文件名（相对插件目录），PNG，建议 64x64。</summary>
        public string Icon { get; set; }

        /// <summary>插件程序集文件名（相对插件目录）。</summary>
        public string Assembly { get; set; }

        /// <summary>实现 IToolboxPlugin 的类型全名。</summary>
        public string EntryType { get; set; }

        /// <summary>
        /// 是否在 CAD 启动时立即加载。默认 false（懒加载）；
        /// 仅常驻监听类插件才应设为 true。
        /// </summary>
        public bool LoadOnStartup { get; set; }

        /// <summary>
        /// 插件提供的运行时版本列表，如 ["net48"] 或 ["net48","net8.0-windows"]。
        /// AutoCAD 2020-2024 需要 net48，2025 需要 net8.0-windows。
        /// 与当前 CAD 不匹配时，工具箱照常显示但标注「不支持当前 CAD 版本」。
        /// </summary>
        public List<string> TargetFrameworks { get; set; } = new List<string>();
    }
}

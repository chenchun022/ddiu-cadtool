using System;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace CadToolbox.Host
{
    /// <summary>图标加载小工具：优先读插件目录旁的 PNG，其次读嵌入资源。</summary>
    public static class IconLoader
    {
        /// <summary>从嵌入资源加载内置图标，如 LoadEmbedded("toolbox-32.png")。</summary>
        public static BitmapImage LoadEmbedded(string fileName)
        {
            var uri = new Uri($"pack://application:,,,/CadToolbox;component/Resources/{fileName}", UriKind.Absolute);
            var img = new BitmapImage();
            img.BeginInit();
            img.UriSource = uri;
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            img.Freeze();
            return img;
        }

        /// <summary>从文件路径加载图标，失败返回 null。</summary>
        public static BitmapImage LoadFromFile(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                var img = new BitmapImage();
                img.BeginInit();
                img.UriSource = new Uri(path, UriKind.Absolute);
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.EndInit();
                img.Freeze();
                return img;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>插件主程序集所在目录（bundle 的 Contents\net48）。</summary>
        public static string AssemblyDirectory =>
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        /// <summary>外部插件默认存放目录：Contents\Plugins（与 net48 同级）。</summary>
        public static string DefaultPluginsDirectory =>
            Path.GetFullPath(Path.Combine(AssemblyDirectory, "..", "Plugins"));

        /// <summary>带图标的经典菜单局部 CUIx：Contents\Cui\Diudiu.cuix（与 net48 同级）。</summary>
        public static string CuiFilePath =>
            Path.GetFullPath(Path.Combine(AssemblyDirectory, "..", "Cui", "Diudiu.cuix"));

        /// <summary>导入的填充图案库：Contents\Patterns（原始 .PAT，HATCH 直接选用）。</summary>
        public static string PatternsDirectory =>
            Path.GetFullPath(Path.Combine(AssemblyDirectory, "..", "Patterns"));
    }
}

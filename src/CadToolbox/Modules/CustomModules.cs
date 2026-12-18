using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace CadToolbox.Modules
{
    /// <summary>
    /// 用户自定义模块（灯具/插座）：名称 + 参数 + 符号块名（可选，
    /// 留空用通用符号）。存 %AppData%\DiudiuTool\custom-modules.json，
    /// 跨图纸复用；参数页可增删改，插入时单独调整参数。
    /// </summary>
    public class CustomModule
    {
        /// <summary>light 或 socket。</summary>
        public string Kind { get; set; }
        public string Name { get; set; }
        /// <summary>符号块名（图中有此块则用它作符号，否则通用符号）。</summary>
        public string SymbolBlock { get; set; } = "";
        // 灯具参数
        public double PowerW { get; set; } = 12;
        // 插座参数
        public int Voltage { get; set; } = 220;
        public bool Is24H { get; set; } = false;
        public int Height { get; set; } = 300;
        public string Usage { get; set; } = "";
    }

    public static class CustomModuleStore
    {
        private static string StorePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DiudiuTool", "custom-modules.json");

        public static List<CustomModule> Load(string kind)
        {
            try
            {
                if (!File.Exists(StorePath)) return new List<CustomModule>();
                var all = new JavaScriptSerializer()
                    .Deserialize<List<CustomModule>>(File.ReadAllText(StorePath))
                    ?? new List<CustomModule>();
                return all.Where(m => m.Kind == kind).ToList();
            }
            catch { return new List<CustomModule>(); }
        }

        public static void Save(CustomModule module)
        {
            var all = LoadAll();
            all.RemoveAll(m => m.Kind == module.Kind && m.Name == module.Name);
            all.Add(module);
            WriteAll(all);
        }

        public static void Delete(string kind, string name)
        {
            var all = LoadAll();
            all.RemoveAll(m => m.Kind == kind && m.Name == name);
            WriteAll(all);
        }

        private static List<CustomModule> LoadAll()
        {
            try
            {
                if (!File.Exists(StorePath)) return new List<CustomModule>();
                return new JavaScriptSerializer()
                    .Deserialize<List<CustomModule>>(File.ReadAllText(StorePath))
                    ?? new List<CustomModule>();
            }
            catch { return new List<CustomModule>(); }
        }

        private static void WriteAll(List<CustomModule> all)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StorePath));
            File.WriteAllText(StorePath,
                new JavaScriptSerializer().Serialize(all));
        }
    }
}

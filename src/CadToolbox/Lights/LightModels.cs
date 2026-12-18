using System.Collections.Generic;

namespace CadToolbox.Lights
{
    /// <summary>灯具类型：模块符号、默认功率、落层。</summary>
    public class LightType
    {
        public string Code { get; set; }
        public string Name { get; set; }
        /// <summary>默认功率（W），布置时可改。</summary>
        public double DefaultPower { get; set; }
        public string Layer { get; set; } = "T-天花灯具";
    }

    public static class LightTypes
    {
        public static readonly List<LightType> All = new List<LightType>
        {
            new LightType { Code = "RSPOT",  Name = "内嵌射灯", DefaultPower = 7 },
            new LightType { Code = "TSPOT",  Name = "轨道射灯", DefaultPower = 12 },
            new LightType { Code = "SDOWN",  Name = "明装筒灯", DefaultPower = 12 },
            new LightType { Code = "RDOWN",  Name = "内嵌筒灯", DefaultPower = 12 },
            new LightType { Code = "PEND",   Name = "吊灯",     DefaultPower = 40 },
            new LightType { Code = "CEIL",   Name = "吸顶灯",   DefaultPower = 24 },
            new LightType { Code = "STRIP",  Name = "灯带",     DefaultPower = 10, Layer = "T-天花灯具" },
            new LightType { Code = "PANEL",  Name = "面板灯",   DefaultPower = 36 },
        };

        public static LightType Find(string code)
        {
            foreach (var t in All)
                if (t.Code == code) return t;
            return All[0];
        }
    }
}

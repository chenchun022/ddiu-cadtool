using System.Collections.Generic;

namespace CadToolbox.Sockets
{
    /// <summary>插座/面板类型目录。Code 用于图块名与统计，Layer 决定落层。</summary>
    public class SocketType
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Layer { get; set; }
        /// <summary>默认安装高度（mm，距地）。</summary>
        public int DefaultHeight { get; set; }
    }

    public static class SocketTypes
    {
        public static readonly List<SocketType> All = new List<SocketType>
        {
            new SocketType { Code = "P10",   Name = "五孔插座 10A",   Layer = "E-插座",     DefaultHeight = 300 },
            new SocketType { Code = "P16",   Name = "三孔插座 16A",   Layer = "E-插座",     DefaultHeight = 300 },
            new SocketType { Code = "WP10",  Name = "防水五孔插座",   Layer = "E-插座",     DefaultHeight = 1300 },
            new SocketType { Code = "WP16",  Name = "防水三孔 16A",   Layer = "E-插座",     DefaultHeight = 1300 },
            new SocketType { Code = "AC",    Name = "空调插座 16A",   Layer = "E-插座",     DefaultHeight = 2200 },
            new SocketType { Code = "USB",   Name = "五孔带 USB",     Layer = "E-插座",     DefaultHeight = 300 },
            new SocketType { Code = "FLOOR", Name = "地面插座",       Layer = "E-插座",     DefaultHeight = 0 },
            new SocketType { Code = "NET1",  Name = "网线面板单口",   Layer = "E-弱电点位", DefaultHeight = 300 },
            new SocketType { Code = "NET2",  Name = "网线面板双口",   Layer = "E-弱电点位", DefaultHeight = 300 },
            new SocketType { Code = "TEL",   Name = "电话面板",       Layer = "E-弱电点位", DefaultHeight = 300 },
            new SocketType { Code = "AUDIO", Name = "音频面板",       Layer = "E-弱电点位", DefaultHeight = 300 },
            new SocketType { Code = "HDMI",  Name = "HDMI 面板",      Layer = "E-弱电点位", DefaultHeight = 300 },
            new SocketType { Code = "T380",  Name = "三相插座 380V", Layer = "E-插座",     DefaultHeight = 500 },
        };

        public static SocketType Find(string code)
        {
            foreach (var t in All)
                if (t.Code == code) return t;
            return All[0];
        }
    }

    /// <summary>
    /// 一条插座需求：类型 × 数量，安装高度，用途，电压，是否 24 小时回路。
    /// 例：收银机插座 H:500（220V 普通回路）、平冷冰箱 24h 插座 H:500。
    /// </summary>
    public class SocketRequirement
    {
        public string TypeCode { get; set; } = "P10";
        public int Count { get; set; } = 1;
        /// <summary>离地高度（mm）。</summary>
        public int Height { get; set; } = 300;
        /// <summary>用途，如 收银机 / 平冷冰箱 / 冷柜 / 制冰机。</summary>
        public string Usage { get; set; } = "";
        /// <summary>电压：220 或 380。</summary>
        public int Voltage { get; set; } = 220;
        /// <summary>是否 24 小时供电回路（冰箱/冷柜等不断电设备）。</summary>
        public bool Is24H { get; set; } = false;
        public string Note { get; set; } = "";
    }

    /// <summary>
    /// 设备块的插座定义：这个设备需要哪些插座、各几个、多高。
    /// 存在图块定义（BlockTableRecord）的扩展字典里，随图纸走，
    /// 同名块的所有实例共用一份定义；也可由配置文件按块名关键词给默认。
    /// </summary>
    public class DeviceSocketDefinition
    {
        public string DeviceName { get; set; }
        public List<SocketRequirement> Requirements { get; set; }
            = new List<SocketRequirement>();
    }
}

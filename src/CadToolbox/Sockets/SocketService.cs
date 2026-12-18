using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using CadToolbox.Host;
using CadToolbox.Layers;

namespace CadToolbox.Sockets
{
    /// <summary>
    /// 插座服务：设备定义存取（块定义扩展字典 + 配置文件默认）、
    /// 插座符号块生成、一键布置、统计。
    /// 生成的插座块带属性（类型/高度/所属设备/回路）与 XData（源设备句柄），
    /// 为后续一键连线到配电箱、回路统计预留数据。
    /// </summary>
    public static class SocketService
    {
        private const string DictKey = "DIUDIU_SOCKET_DEF";
        private const string XDataApp = "DIUDIU_SOCKET";
        public const string SymbolPrefix = "DD_SKT_";

        // ---------- 定义存取 ----------

        /// <summary>读块定义的插座定义；没有返回 null。</summary>
        public static DeviceSocketDefinition LoadDefinition(
            Transaction tr, BlockTableRecord btr)
        {
            if (btr.ExtensionDictionary == ObjectId.Null) return null;
            var dict = (DBDictionary)tr.GetObject(btr.ExtensionDictionary, OpenMode.ForRead);
            if (!dict.Contains(DictKey)) return null;
            var xrec = (Xrecord)tr.GetObject(dict.GetAt(DictKey), OpenMode.ForRead);
            var json = xrec.Data == null ? null : xrec.Data.AsArray()
                .Where(v => v.TypeCode == (int)DxfCode.Text)
                .Select(v => v.Value as string)
                .FirstOrDefault();
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return new JavaScriptSerializer().Deserialize<DeviceSocketDefinition>(json);
            }
            catch { return null; }
        }

        /// <summary>把插座定义写进块定义（同名块实例共用）。</summary>
        public static void SaveDefinition(Transaction tr, BlockTableRecord btr,
            DeviceSocketDefinition def)
        {
            if (btr.ExtensionDictionary == ObjectId.Null)
                btr.CreateExtensionDictionary();
            var dict = (DBDictionary)tr.GetObject(btr.ExtensionDictionary, OpenMode.ForWrite);
            var json = new JavaScriptSerializer().Serialize(def);
            var xrec = new Xrecord
            {
                Data = new ResultBuffer(new TypedValue((int)DxfCode.Text, json))
            };
            if (dict.Contains(DictKey))
                dict.Remove(DictKey);
            dict.SetAt(DictKey, xrec);
            tr.AddNewlyCreatedDBObject(xrec, true);
        }

        /// <summary>
        /// 取得设备定义：图内块定义优先；没有则按块名关键词匹配内置默认；
        /// 都没有返回 null（表示该块不是已定义设备）。
        /// </summary>
        public static DeviceSocketDefinition ResolveDefinition(
            Transaction tr, BlockTableRecord btr)
        {
            return LoadDefinition(tr, btr) ?? DefaultByBlockName(btr.Name);
        }

        /// <summary>按块名关键词给默认插座需求（配置文件可覆盖，见 LoadConfigDefaults）。</summary>
        public static DeviceSocketDefinition DefaultByBlockName(string blockName)
        {
            if (string.IsNullOrEmpty(blockName)) return null;
            foreach (var (keyword, reqs) in LoadConfigDefaults())
            {
                if (blockName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                return new DeviceSocketDefinition
                {
                    DeviceName = blockName,
                    Requirements = reqs.Select(r => new SocketRequirement
                    {
                        TypeCode = r.TypeCode, Count = r.Count,
                        Height = r.Height, Usage = r.Usage,
                        Voltage = r.Voltage, Is24H = r.Is24H, Note = r.Note
                    }).ToList()
                };
            }
            return null;
        }

        private static List<(string, List<SocketRequirement>)> _configCache;

        /// <summary>
        /// 默认规则：优先读 bundle Contents\Config\socket-defaults.json
        /// （格式 {"电视":[{"TypeCode":"P10","Count":2,"Height":300},...]}），
        /// 没有则用内置默认。
        /// </summary>
        private static List<(string, List<SocketRequirement>)> LoadConfigDefaults()
        {
            if (_configCache != null) return _configCache;
            try
            {
                var path = Path.GetFullPath(Path.Combine(
                    IconLoader.AssemblyDirectory, "..", "Config", "socket-defaults.json"));
                if (File.Exists(path))
                {
                    var map = new JavaScriptSerializer()
                        .Deserialize<Dictionary<string, List<SocketRequirement>>>(
                            File.ReadAllText(path));
                    if (map != null && map.Count > 0)
                    {
                        _configCache = map.Select(kv => (kv.Key, kv.Value)).ToList();
                        return _configCache;
                    }
                }
            }
            catch { /* 配置坏了就用内置默认 */ }

            SocketRequirement R(string code, int count, int height, string note = "")
                => new SocketRequirement { TypeCode = code, Count = count, Height = height, Note = note };

            _configCache = new List<(string, List<SocketRequirement>)>
            {
                ("电视",   new List<SocketRequirement> { R("P10", 2, 300), R("NET1", 1, 300), R("HDMI", 1, 300) }),
                ("冰箱",   new List<SocketRequirement> { R("P16", 1, 300) }),
                ("洗衣机", new List<SocketRequirement> { R("WP10", 1, 1300) }),
                ("热水器", new List<SocketRequirement> { R("WP16", 1, 1800) }),
                ("空调",   new List<SocketRequirement> { R("AC", 1, 2200) }),
                ("电脑",   new List<SocketRequirement> { R("P10", 2, 300), R("NET1", 1, 300) }),
                ("工位",   new List<SocketRequirement> { R("P10", 2, 300), R("NET2", 1, 300) }),
                ("床头",   new List<SocketRequirement> { R("USB", 1, 700) }),
                ("马桶",   new List<SocketRequirement> { R("WP10", 1, 400, "智能马桶") }),
                ("净水",   new List<SocketRequirement> { R("WP10", 1, 500) }),
                ("油烟机", new List<SocketRequirement> { R("P10", 1, 2200) }),
                ("微波炉", new List<SocketRequirement> { R("P16", 1, 1300) }),
                ("烤箱",   new List<SocketRequirement> { R("P16", 1, 500) }),
                ("投影",   new List<SocketRequirement> { R("P10", 1, 2800), R("HDMI", 1, 2800) }),
            };
            return _configCache;
        }

        // ---------- 插座符号块 ----------

        /// <summary>
        /// 确保某类型插座符号块存在（DD_SKT_&lt;Code&gt;），返回块定义 ID。
        /// 符号：150×150 方框 + 类型标记线 + 属性（类型/高度/设备/回路）。
        /// </summary>
        public static ObjectId EnsureSymbolBlock(Database db, Transaction tr, SocketType type)
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            string name = SymbolPrefix + type.Code;
            if (bt.Has(name))
            {
                EnsureAttDefs(tr, (BlockTableRecord)tr.GetObject(bt[name], OpenMode.ForWrite));
                return bt[name];
            }

            bt.UpgradeOpen();
            var btr = new BlockTableRecord { Name = name };
            var id = bt.Add(btr);
            tr.AddNewlyCreatedDBObject(btr, true);

            const double s = 75; // 半边长，符号 150×150
            void Add(Entity e)
            {
                btr.AppendEntity(e);
                tr.AddNewlyCreatedDBObject(e, true);
            }
            var rect = new Polyline();
            rect.AddVertexAt(0, new Point2d(-s, -s), 0, 0, 0);
            rect.AddVertexAt(1, new Point2d(s, -s), 0, 0, 0);
            rect.AddVertexAt(2, new Point2d(s, s), 0, 0, 0);
            rect.AddVertexAt(3, new Point2d(-s, s), 0, 0, 0);
            rect.Closed = true;
            Add(rect);

            // 类型标记：强电画竖线组，弱电画斜线，防水加外框角标
            bool weak = type.Layer == LayerNames.弱电点位;
            if (weak)
            {
                Add(new Line(new Point3d(-s, -s, 0), new Point3d(s, s, 0)));
            }
            else
            {
                Add(new Line(new Point3d(-30, -40, 0), new Point3d(-30, 40, 0)));
                Add(new Line(new Point3d(0, -40, 0), new Point3d(0, 40, 0)));
                Add(new Line(new Point3d(30, -40, 0), new Point3d(30, 40, 0)));
            }
            if (type.Code.StartsWith("WP"))
            {
                var outer = new Polyline();
                double o = s + 25;
                outer.AddVertexAt(0, new Point2d(-o, -o), 0, 0, 0);
                outer.AddVertexAt(1, new Point2d(o, -o), 0, 0, 0);
                outer.AddVertexAt(2, new Point2d(o, o), 0, 0, 0);
                outer.AddVertexAt(3, new Point2d(-o, o), 0, 0, 0);
                outer.Closed = true;
                Add(outer);
            }

            // 属性：类型 / 高度 / 所属设备 / 回路（回路供后续连线统计）
            void AddAtt(string tag, string prompt, Point3d pos, bool invisible)
            {
                Add(new AttributeDefinition
                {
                    Tag = tag,
                    Prompt = prompt,
                    Position = pos,
                    Height = 60,
                    Invisible = invisible,
                    TextString = ""
                });
            }
            AddAtt("USAGE", "用途", new Point3d(-s, -s - 90, 0), false);
            AddAtt("TYPE", "插座类型", new Point3d(-s, -s - 170, 0), false);
            AddAtt("H", "安装高度", new Point3d(-s, -s - 250, 0), false);
            AddAtt("DEV", "所属设备", Point3d.Origin, true);
            AddAtt("VOLT", "电压", Point3d.Origin, true);
            AddAtt("H24", "24小时回路", Point3d.Origin, true);
            AddAtt("CIRCUIT", "回路编号", Point3d.Origin, true);
            AddAtt("SEQ", "线序", Point3d.Origin, true);

            return id;
        }

        /// <summary>给已有符号块补齐新版属性定义（旧图纸升级用）。</summary>
        private static void EnsureAttDefs(Transaction tr, BlockTableRecord btr)
        {
            var existing = new System.Collections.Generic.HashSet<string>();
            foreach (ObjectId id in btr)
            {
                var attDef = tr.GetObject(id, OpenMode.ForRead) as AttributeDefinition;
                if (attDef != null) existing.Add(attDef.Tag);
            }
            void AddIfMissing(string tag, string prompt, Point3d pos, bool invisible)
            {
                if (existing.Contains(tag)) return;
                var att = new AttributeDefinition
                {
                    Tag = tag, Prompt = prompt, Position = pos,
                    Height = 60, Invisible = invisible, TextString = ""
                };
                btr.AppendEntity(att);
                tr.AddNewlyCreatedDBObject(att, true);
            }
            AddIfMissing("USAGE", "用途", new Point3d(-75, -165, 0), false);
            AddIfMissing("VOLT", "电压", Point3d.Origin, true);
            AddIfMissing("H24", "24小时回路", Point3d.Origin, true);
            AddIfMissing("SEQ", "线序", Point3d.Origin, true);
        }

        // ---------- 一键布置 ----------

        public class GenerateResult
        {
            public int Devices;
            public int Sockets;
            public Dictionary<string, int> ByType = new Dictionary<string, int>();
        }

        /// <summary>
        /// 为一批设备实例生成插座：排在设备包框下方成一行（间距 250）。
        /// clearOld=true 时先删掉这些设备之前生成的插座（按 XData 源句柄识别）。
        /// </summary>
        public static GenerateResult Generate(Database db, Transaction tr,
            IEnumerable<BlockReference> devices, bool clearOld)
        {
            var result = new GenerateResult();
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
            var deviceList = devices.ToList();

            if (clearOld)
                EraseGeneratedFor(db, tr, deviceList.Select(d => d.Handle.ToString()));

            foreach (var device in deviceList)
            {
                var btr = (BlockTableRecord)tr.GetObject(
                    device.BlockTableRecord, OpenMode.ForRead);
                var def = ResolveDefinition(tr, btr);
                if (def == null || def.Requirements.Count == 0) continue;

                Extents3d ext;
                try { ext = device.GeometricExtents; }
                catch { continue; }

                double x = ext.MinPoint.X + 100;
                double y = ext.MinPoint.Y - 300;
                result.Devices++;

                foreach (var req in def.Requirements)
                {
                    var type = SocketTypes.Find(req.TypeCode);
                    var symbolId = EnsureSymbolBlock(db, tr, type);
                    var layerId = LayerService.EnsureLayer(db, tr, type.Layer);

                    for (int i = 0; i < req.Count; i++)
                    {
                        var br = new BlockReference(new Point3d(x, y, 0), symbolId)
                        {
                            LayerId = layerId
                        };
                        space.AppendEntity(br);
                        tr.AddNewlyCreatedDBObject(br, true);
                        SetSocketAttributes(tr, br, type, req, btr.Name);
                        SetSourceXData(db, tr, br, device.Handle.ToString(), type.Code);

                        x += 250;
                        result.Sockets++;
                        result.ByType[type.Name] =
                            result.ByType.TryGetValue(type.Name, out var c) ? c + 1 : 1;
                    }
                }
            }
            return result;
        }

        public static void SetSocketAttributes(Transaction tr, BlockReference br,
            SocketType type, SocketRequirement req, string deviceName)
        {
            var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
            foreach (ObjectId id in btr)
            {
                var attDef = tr.GetObject(id, OpenMode.ForRead) as AttributeDefinition;
                if (attDef == null || attDef.Constant) continue;
                var attRef = new AttributeReference();
                attRef.SetAttributeFromBlock(attDef, br.BlockTransform);
                switch (attDef.Tag)
                {
                    case "USAGE":
                        attRef.TextString = string.IsNullOrEmpty(req.Usage)
                            ? "" : req.Usage + "插座" + (req.Is24H ? " 24h" : "");
                        break;
                    case "TYPE":
                        attRef.TextString = type.Name + $" {req.Voltage}V" +
                            (req.Is24H ? " 24h" : "");
                        break;
                    case "H":
                        attRef.TextString = req.Height > 0 ? $"H:{req.Height}mm" : "地面";
                        break;
                    case "DEV": attRef.TextString = deviceName; break;
                    case "VOLT": attRef.TextString = req.Voltage.ToString(); break;
                    case "H24": attRef.TextString = req.Is24H ? "1" : "0"; break;
                    default: attRef.TextString = ""; break;
                }
                br.AttributeCollection.AppendAttribute(attRef);
                tr.AddNewlyCreatedDBObject(attRef, true);
            }
        }

        private static void SetSourceXData(Database db, Transaction tr,
            BlockReference br, string sourceHandle, string typeCode)
        {
            var regAppTable = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);
            if (!regAppTable.Has(XDataApp))
            {
                regAppTable.UpgradeOpen();
                var rec = new RegAppTableRecord { Name = XDataApp };
                regAppTable.Add(rec);
                tr.AddNewlyCreatedDBObject(rec, true);
            }
            br.XData = new ResultBuffer(
                new TypedValue((int)DxfCode.ExtendedDataRegAppName, XDataApp),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, sourceHandle),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, typeCode));
        }

        private static void EraseGeneratedFor(Database db, Transaction tr,
            IEnumerable<string> sourceHandles)
        {
            var handles = new HashSet<string>(sourceHandles);
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
            foreach (ObjectId id in space)
            {
                var br = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
                if (br == null) continue;
                var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                if (!btr.Name.StartsWith(SymbolPrefix)) continue;
                var xdata = br.GetXDataForApplication(XDataApp);
                var src = xdata == null ? null : xdata.AsArray()
                    .Where(v => v.TypeCode == (int)DxfCode.ExtendedDataAsciiString)
                    .Select(v => v.Value as string)
                    .FirstOrDefault();
                if (src != null && handles.Contains(src))
                {
                    br.UpgradeOpen();
                    br.Erase();
                }
            }
        }

        /// <summary>收集插座实例（全图或指定 ID），连线/统计共用。</summary>
        public static System.Collections.Generic.List<BlockReference> CollectSockets(
            Database db, Transaction tr,
            System.Collections.Generic.List<ObjectId> ids = null)
        {
            System.Collections.Generic.IEnumerable<ObjectId> source;
            if (ids != null)
            {
                source = ids;
            }
            else
            {
                var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
                source = space.Cast<ObjectId>().ToList();
            }
            var list = new System.Collections.Generic.List<BlockReference>();
            foreach (var id in source)
            {
                var br = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
                if (br == null) continue;
                var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                if (btr.Name.StartsWith(SymbolPrefix))
                    list.Add(br);
            }
            return list;
        }

        // ---------- 统计 ----------

        /// <summary>统计全图插座块：按 类型+高度 分组计数。</summary>
        public static Dictionary<string, int> Statistics(Database db, Transaction tr)
        {
            var stats = new Dictionary<string, int>();
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
            foreach (ObjectId id in space)
            {
                var br = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
                if (br == null) continue;
                var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                if (!btr.Name.StartsWith(SymbolPrefix)) continue;

                string typeName = btr.Name.Substring(SymbolPrefix.Length);
                string height = "", usage = "";
                foreach (ObjectId attId in br.AttributeCollection)
                {
                    var att = tr.GetObject(attId, OpenMode.ForRead) as AttributeReference;
                    if (att == null) continue;
                    if (att.Tag == "TYPE") typeName = att.TextString;
                    if (att.Tag == "H") height = att.TextString;
                    if (att.Tag == "USAGE") usage = att.TextString;
                }
                var key = (string.IsNullOrEmpty(usage) ? "" : usage + " · ") +
                          typeName +
                          (string.IsNullOrEmpty(height) ? "" : $"（{height}）");
                stats[key] = stats.TryGetValue(key, out var c) ? c + 1 : 1;
            }
            return stats;
        }
    }
}

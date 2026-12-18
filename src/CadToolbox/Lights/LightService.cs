using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using CadToolbox.Circuits;
using CadToolbox.Layers;

namespace CadToolbox.Lights
{
    /// <summary>
    /// 灯具服务：符号块、布置（两线中心线/区域网格/沿线）、统计。
    /// 灯具块 DD_LGT_&lt;代码&gt;，属性 TYPE/POWER/ZONE/CIRCUIT/SEQ，
    /// 落「天花灯具」层；连线走 CircuitService 落「灯具连线」层。
    /// </summary>
    public static class LightService
    {
        public const string SymbolPrefix = "DD_LGT_";

        /// <summary>确保灯具符号块存在。</summary>
        public static ObjectId EnsureSymbolBlock(Database db, Transaction tr, LightType type)
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            string name = SymbolPrefix + type.Code;
            if (bt.Has(name)) return bt[name];

            bt.UpgradeOpen();
            var btr = new BlockTableRecord { Name = name };
            var id = bt.Add(btr);
            tr.AddNewlyCreatedDBObject(btr, true);

            void Add(Entity e)
            {
                btr.AppendEntity(e);
                tr.AddNewlyCreatedDBObject(e, true);
            }

            // 按类型画平面符号（半径约 75~150）
            switch (type.Code)
            {
                case "RSPOT": // 内嵌射灯：小圆+十字
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 60));
                    Add(new Line(new Point3d(-60, 0, 0), new Point3d(60, 0, 0)));
                    Add(new Line(new Point3d(0, -60, 0), new Point3d(0, 60, 0)));
                    break;
                case "TSPOT": // 轨道射灯：轨道线+灯头圆
                    Add(new Line(new Point3d(-200, 0, 0), new Point3d(200, 0, 0)));
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 55));
                    break;
                case "SDOWN": // 明装筒灯：双圆
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 90));
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 55));
                    break;
                case "RDOWN": // 内嵌筒灯：圆+斜线
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 90));
                    Add(new Line(new Point3d(-64, -64, 0), new Point3d(64, 64, 0)));
                    break;
                case "PEND": // 吊灯：大圆+中心点
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 150));
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 25));
                    break;
                case "CEIL": // 吸顶灯：方+圆
                    Add(Rect(-110, -110, 110, 110));
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 70));
                    break;
                case "STRIP": // 灯带：长条（按 1000 长计功率基数，布置时缩放）
                    Add(Rect(-500, -40, 500, 40));
                    break;
                case "PANEL": // 面板灯：方+对角
                    Add(Rect(-150, -150, 150, 150));
                    Add(new Line(new Point3d(-150, -150, 0), new Point3d(150, 150, 0)));
                    Add(new Line(new Point3d(-150, 150, 0), new Point3d(150, -150, 0)));
                    break;
                default:
                    Add(new Circle(Point3d.Origin, Vector3d.ZAxis, 75));
                    break;
            }

            void AddAtt(string tag, string prompt, bool invisible)
            {
                Add(new AttributeDefinition
                {
                    Tag = tag,
                    Prompt = prompt,
                    Position = Point3d.Origin,
                    Height = 60,
                    Invisible = invisible,
                    TextString = ""
                });
            }
            AddAtt("TYPE", "灯具类型", true);
            AddAtt("POWER", "功率W", true);
            AddAtt("ZONE", "区域", true);
            AddAtt("CIRCUIT", "回路编号", true);
            AddAtt("SEQ", "线序", true);

            return id;
        }

        private static Polyline Rect(double x1, double y1, double x2, double y2)
        {
            var p = new Polyline();
            p.AddVertexAt(0, new Point2d(x1, y1), 0, 0, 0);
            p.AddVertexAt(1, new Point2d(x2, y1), 0, 0, 0);
            p.AddVertexAt(2, new Point2d(x2, y2), 0, 0, 0);
            p.AddVertexAt(3, new Point2d(x1, y2), 0, 0, 0);
            p.Closed = true;
            return p;
        }

        /// <summary>在指定点放一盏灯（带类型/功率/区域属性）。</summary>
        public static BlockReference PlaceLight(Database db, Transaction tr,
            LightType type, double powerW, string zone, Point3d position)
        {
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
            var br = new BlockReference(position, EnsureSymbolBlock(db, tr, type))
            {
                LayerId = LayerService.EnsureLayer(db, tr, type.Layer)
            };
            space.AppendEntity(br);
            tr.AddNewlyCreatedDBObject(br, true);

            var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
            foreach (ObjectId id in btr)
            {
                var attDef = tr.GetObject(id, OpenMode.ForRead) as AttributeDefinition;
                if (attDef == null || attDef.Constant) continue;
                var attRef = new AttributeReference();
                attRef.SetAttributeFromBlock(attDef, br.BlockTransform);
                switch (attDef.Tag)
                {
                    case "TYPE": attRef.TextString = type.Name; break;
                    case "POWER": attRef.TextString = powerW.ToString("0.#"); break;
                    case "ZONE": attRef.TextString = zone ?? ""; break;
                    default: attRef.TextString = ""; break;
                }
                br.AttributeCollection.AppendAttribute(attRef);
                tr.AddNewlyCreatedDBObject(attRef, true);
            }
            return br;
        }

        /// <summary>
        /// 沿线段等距布点：首尾各留 margin，间距 spacing 均分取整段数，
        /// 整体沿法线偏移 offsetMm（正=左侧）。
        /// </summary>
        public static List<Point3d> PointsAlongSegment(
            Point3d start, Point3d end, double spacing, double margin, double offsetMm)
        {
            var points = new List<Point3d>();
            double length = start.DistanceTo(end);
            if (length <= 0 || spacing <= 0) return points;

            var dir = (end - start).GetNormal();
            var normal = new Vector3d(-dir.Y, dir.X, 0);
            double usable = Math.Max(0, length - margin * 2);
            int segments = Math.Max(1, (int)Math.Round(usable / spacing));
            double step = usable / segments;

            for (int i = 0; i <= segments; i++)
            {
                var p = start + dir * (margin + step * i) + normal * offsetMm;
                points.Add(new Point3d(p.X, p.Y, 0));
            }
            return points;
        }

        /// <summary>
        /// 两条线段的中心线：端点按就近配对后取中点连线。
        /// 两线不平行时中心线为两中点连线（近似），偏移在此基础上加。
        /// </summary>
        public static (Point3d Start, Point3d End) CenterLine(
            Point3d a1, Point3d a2, Point3d b1, Point3d b2)
        {
            // 配对：a1 配离它近的 b 端
            if (a1.DistanceTo(b2) < a1.DistanceTo(b1))
            {
                var tmp = b1; b1 = b2; b2 = tmp;
            }
            var start = new Point3d((a1.X + b1.X) / 2, (a1.Y + b1.Y) / 2, 0);
            var end = new Point3d((a2.X + b2.X) / 2, (a2.Y + b2.Y) / 2, 0);
            return (start, end);
        }

        /// <summary>区域网格布点：矩形内按 X/Y 间距均分，边距 margin。</summary>
        public static List<Point3d> PointsInGrid(
            Point3d corner1, Point3d corner2,
            double spacingX, double spacingY, double margin)
        {
            double minX = Math.Min(corner1.X, corner2.X) + margin;
            double maxX = Math.Max(corner1.X, corner2.X) - margin;
            double minY = Math.Min(corner1.Y, corner2.Y) + margin;
            double maxY = Math.Max(corner1.Y, corner2.Y) - margin;
            var points = new List<Point3d>();
            if (maxX < minX || maxY < minY) return points;

            int nx = Math.Max(1, (int)Math.Round((maxX - minX) / spacingX));
            int ny = Math.Max(1, (int)Math.Round((maxY - minY) / spacingY));
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
            {
                double x = nx == 0 ? minX : minX + (maxX - minX) * i / nx;
                double y = ny == 0 ? minY : minY + (maxY - minY) * j / ny;
                points.Add(new Point3d(x, y, 0));
            }
            return points;
        }

        /// <summary>收集灯具实例（全图或指定 ID；可按区域过滤）。</summary>
        public static List<BlockReference> CollectLights(Database db, Transaction tr,
            List<ObjectId> ids = null, string zone = null)
        {
            IEnumerable<ObjectId> source;
            if (ids != null)
            {
                source = ids;
            }
            else
            {
                var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
                source = space.Cast<ObjectId>().ToList();
            }

            var list = new List<BlockReference>();
            foreach (var id in source)
            {
                var br = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
                if (br == null) continue;
                var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                if (!btr.Name.StartsWith(SymbolPrefix)) continue;
                if (!string.IsNullOrEmpty(zone) &&
                    CircuitService.GetAttribute(tr, br, "ZONE") != zone)
                    continue;
                list.Add(br);
            }
            return list;
        }

        public class LightStat
        {
            public string TypeName;
            public int Count;
            public double TotalPower;
        }

        /// <summary>灯具统计：按类型数量+功率，及总功率。</summary>
        public static List<LightStat> Statistics(Database db, Transaction tr)
        {
            var map = new Dictionary<string, LightStat>();
            foreach (var br in CollectLights(db, tr))
            {
                var typeName = CircuitService.GetAttribute(tr, br, "TYPE");
                double.TryParse(CircuitService.GetAttribute(tr, br, "POWER"),
                    out double power);
                if (!map.TryGetValue(typeName, out var stat))
                    map[typeName] = stat = new LightStat { TypeName = typeName };
                stat.Count++;
                stat.TotalPower += power;
            }
            return map.Values.OrderByDescending(s => s.Count).ToList();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using CadToolbox.Layers;

namespace CadToolbox.Circuits
{
    /// <summary>回路里的一个设备点（灯具/插座实例）。</summary>
    public class CircuitNode
    {
        public BlockReference Block { get; set; }
        public Point3d Position => Block.Position;
    }

    /// <summary>
    /// 回路连线服务（灯具/插座共用）：
    /// 就近串链 + 正交走线（横平竖直），每段在两种 L 形走法中
    /// 选与已画连线重叠/交叉最少的一条，平行重叠时自动错开通道，
    /// 避免连线压线重叠。无配电箱时线尾引出并标注「接配电箱 X」。
    /// 每台设备标回路编号 + 线序，回写块属性供统计。
    /// </summary>
    public static class CircuitService
    {
        /// <summary>平行走线错开的通道间距（mm）。</summary>
        public const double ChannelOffset = 150;

        public static List<CircuitNode> OrderByNearest(
            IEnumerable<BlockReference> blocks, Point3d? panelPoint)
        {
            var remaining = blocks.Select(b => new CircuitNode { Block = b }).ToList();
            var ordered = new List<CircuitNode>();
            if (remaining.Count == 0) return ordered;

            CircuitNode current = panelPoint.HasValue
                ? remaining.OrderBy(n => n.Position.DistanceTo(panelPoint.Value)).First()
                : remaining.OrderBy(n => n.Position.Y).ThenBy(n => n.Position.X).First();
            remaining.Remove(current);
            ordered.Add(current);

            while (remaining.Count > 0)
            {
                var next = remaining.OrderBy(
                    n => n.Position.DistanceTo(current.Position)).First();
                remaining.Remove(next);
                ordered.Add(next);
                current = next;
            }
            return ordered;
        }

        /// <summary>
        /// 画一条回路。panelPoint 为 null 时从链首引出线尾，
        /// 标注「接配电箱 {panelLabel}」（panelLabel 在插件参数里定义）。
        /// </summary>
        public static int WireCircuit(Database db, Transaction tr,
            List<CircuitNode> ordered, Point3d? panelPoint,
            string circuitId, string wireLayer, string labelLayer,
            string panelLabel = null)
        {
            if (ordered.Count == 0) return 0;
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
            var wireLayerId = LayerService.EnsureLayer(db, tr, wireLayer);
            var labelLayerId = LayerService.EnsureLayer(db, tr, labelLayer);

            // 路径点序列：配电箱/线尾引出点 → 设备1 → 设备2 …
            var waypoints = new List<Point3d>();
            Point3d tailEnd;
            if (panelPoint.HasValue)
            {
                waypoints.Add(panelPoint.Value);
                tailEnd = panelPoint.Value;
            }
            else
            {
                // 线尾：从链首向远离链的方向引出 900mm
                var first = ordered[0].Position;
                var second = ordered.Count > 1 ? ordered[1].Position : first;
                var dir = first - second;
                if (dir.Length < 1) dir = new Vector3d(-1, 0, 0);
                dir = dir.GetNormal();
                tailEnd = first + dir * 900;
                waypoints.Add(tailEnd);
            }
            waypoints.AddRange(ordered.Select(n => n.Position));

            // 正交走线：逐段选最优 L 形，避开已画线段
            var drawn = CollectExistingWireSegments(db, tr, wireLayer);
            var route = new List<Point3d> { waypoints[0] };
            for (int i = 1; i < waypoints.Count; i++)
            {
                var segmentPoints = RouteOrthogonal(
                    waypoints[i - 1], waypoints[i], drawn);
                foreach (var p in segmentPoints)
                {
                    if (route.Count == 0 ||
                        route[route.Count - 1].DistanceTo(p) > 1)
                        route.Add(p);
                }
                for (int j = 1; j < segmentPoints.Count; j++)
                    drawn.Add((segmentPoints[j - 1], segmentPoints[j]));
            }

            var pline = new Polyline { LayerId = wireLayerId };
            for (int i = 0; i < route.Count; i++)
                pline.AddVertexAt(i, new Point2d(route[i].X, route[i].Y), 0, 0, 0);
            space.AppendEntity(pline);
            tr.AddNewlyCreatedDBObject(pline, true);

            // 线序标注 + 属性回写
            for (int i = 0; i < ordered.Count; i++)
            {
                var node = ordered[i];
                int seq = i + 1;
                AddText(space, tr, $"{circuitId}-{seq}",
                    node.Position + new Vector3d(120, 120, 0), 90, labelLayerId);
                SetAttribute(tr, node.Block, "CIRCUIT", circuitId);
                SetAttribute(tr, node.Block, "SEQ", seq.ToString());
            }

            // 回路编号 + 线尾去向标注
            AddText(space, tr, circuitId,
                tailEnd + new Vector3d(150, 200, 0), 140, labelLayerId);
            if (!panelPoint.HasValue)
            {
                AddText(space, tr,
                    $"接配电箱 {(string.IsNullOrEmpty(panelLabel) ? "AL" : panelLabel)}",
                    tailEnd + new Vector3d(-100, -260, 0), 120, labelLayerId);
            }

            return ordered.Count;
        }

        /// <summary>
        /// 两点间正交走线：比较「先横后竖」与「先竖后横」，
        /// 按与已画线段的重叠长度 + 交叉数评分，选低分；
        /// 仍重叠则把中间通道错开 ChannelOffset 再试。
        /// </summary>
        private static List<Point3d> RouteOrthogonal(
            Point3d from, Point3d to, List<(Point3d, Point3d)> drawn)
        {
            if (Math.Abs(from.X - to.X) < 1 || Math.Abs(from.Y - to.Y) < 1)
                return new List<Point3d> { from, to }; // 已横平/竖直

            List<Point3d> best = null;
            double bestScore = double.MaxValue;
            foreach (double shift in new[] { 0, ChannelOffset, -ChannelOffset,
                                             ChannelOffset * 2, -ChannelOffset * 2 })
            {
                // 先横后竖（拐点 x 错开 shift）
                var cornerH = new Point3d(to.X + shift, from.Y, 0);
                var pathH = shift == 0
                    ? new List<Point3d> { from, cornerH, to }
                    : new List<Point3d> { from, cornerH,
                        new Point3d(to.X + shift, to.Y, 0), to };
                // 先竖后横（拐点 y 错开 shift）
                var cornerV = new Point3d(from.X, to.Y + shift, 0);
                var pathV = shift == 0
                    ? new List<Point3d> { from, cornerV, to }
                    : new List<Point3d> { from, cornerV,
                        new Point3d(to.X, to.Y + shift, 0), to };

                foreach (var path in new[] { pathH, pathV })
                {
                    double score = ScorePath(path, drawn) + Math.Abs(shift) * 0.01;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = path;
                    }
                }
                if (bestScore < 1) break; // 无重叠无交叉，直接用
            }
            return best;
        }

        /// <summary>评分：重叠长度×10 + 交叉次数×500（越低越好）。</summary>
        private static double ScorePath(List<Point3d> path,
            List<(Point3d, Point3d)> drawn)
        {
            double score = 0;
            for (int i = 1; i < path.Count; i++)
            {
                foreach (var (a, b) in drawn)
                {
                    score += OverlapLength(path[i - 1], path[i], a, b) * 10;
                    if (SegmentsCross(path[i - 1], path[i], a, b))
                        score += 500;
                }
            }
            return score;
        }

        /// <summary>两条轴对齐线段共线重叠的长度。</summary>
        private static double OverlapLength(Point3d p1, Point3d p2, Point3d q1, Point3d q2)
        {
            const double eps = 1;
            if (Math.Abs(p1.Y - p2.Y) < eps && Math.Abs(q1.Y - q2.Y) < eps &&
                Math.Abs(p1.Y - q1.Y) < eps)
            {
                double lo = Math.Max(Math.Min(p1.X, p2.X), Math.Min(q1.X, q2.X));
                double hi = Math.Min(Math.Max(p1.X, p2.X), Math.Max(q1.X, q2.X));
                return Math.Max(0, hi - lo);
            }
            if (Math.Abs(p1.X - p2.X) < eps && Math.Abs(q1.X - q2.X) < eps &&
                Math.Abs(p1.X - q1.X) < eps)
            {
                double lo = Math.Max(Math.Min(p1.Y, p2.Y), Math.Min(q1.Y, q2.Y));
                double hi = Math.Min(Math.Max(p1.Y, p2.Y), Math.Max(q1.Y, q2.Y));
                return Math.Max(0, hi - lo);
            }
            return 0;
        }

        /// <summary>两条轴对齐线段是否十字交叉（端点相接不算）。</summary>
        private static bool SegmentsCross(Point3d p1, Point3d p2, Point3d q1, Point3d q2)
        {
            const double eps = 1;
            bool pHoriz = Math.Abs(p1.Y - p2.Y) < eps;
            bool qHoriz = Math.Abs(q1.Y - q2.Y) < eps;
            if (pHoriz == qHoriz) return false;
            var h1 = pHoriz ? p1 : q1; var h2 = pHoriz ? p2 : q2;
            var v1 = pHoriz ? q1 : p1; var v2 = pHoriz ? q2 : p2;
            double x = v1.X, y = h1.Y;
            return x > Math.Min(h1.X, h2.X) + eps && x < Math.Max(h1.X, h2.X) - eps &&
                   y > Math.Min(v1.Y, v2.Y) + eps && y < Math.Max(v1.Y, v2.Y) - eps;
        }

        /// <summary>收集连线层已有线段（避让对象，含之前回路）。</summary>
        private static List<(Point3d, Point3d)> CollectExistingWireSegments(
            Database db, Transaction tr, string wireLayer)
        {
            var segments = new List<(Point3d, Point3d)>();
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
            foreach (ObjectId id in space)
            {
                var pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                if (pl == null || pl.Layer != wireLayer) continue;
                for (int i = 1; i < pl.NumberOfVertices; i++)
                    segments.Add((pl.GetPoint3dAt(i - 1), pl.GetPoint3dAt(i)));
            }
            return segments;
        }

        private static void AddText(BlockTableRecord space, Transaction tr,
            string text, Point3d position, double height, ObjectId layerId)
        {
            var label = new DBText
            {
                TextString = text,
                Position = position,
                Height = height,
                LayerId = layerId
            };
            space.AppendEntity(label);
            tr.AddNewlyCreatedDBObject(label, true);
        }

        public static void SetAttribute(Transaction tr, BlockReference br,
            string tag, string value)
        {
            foreach (ObjectId attId in br.AttributeCollection)
            {
                var att = tr.GetObject(attId, OpenMode.ForRead) as AttributeReference;
                if (att != null && att.Tag == tag)
                {
                    att.UpgradeOpen();
                    att.TextString = value;
                    return;
                }
            }
        }

        public static string GetAttribute(Transaction tr, BlockReference br, string tag)
        {
            foreach (ObjectId attId in br.AttributeCollection)
            {
                var att = tr.GetObject(attId, OpenMode.ForRead) as AttributeReference;
                if (att != null && att.Tag == tag) return att.TextString;
            }
            return "";
        }

        /// <summary>在当前空间找配电箱块（块名含配电箱或落 E-配电箱 层）。</summary>
        public static Point3d? FindPanelPoint(Database db, Transaction tr)
        {
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
            foreach (ObjectId id in space)
            {
                var br = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
                if (br == null) continue;
                var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                if (btr.Name.Contains("配电箱") || br.Layer == LayerNames.配电箱)
                    return br.Position;
            }
            return null;
        }
    }
}

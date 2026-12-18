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
    /// 按就近顺序把设备串成链，画连线多段线到配电箱，
    /// 给每个设备标回路编号 + 线序（WL1-1、WL1-2…），
    /// 并把回路/线序写回设备块属性，供统计与后续改线。
    /// </summary>
    public static class CircuitService
    {
        /// <summary>
        /// 就近排序：从离配电箱最近（无配电箱则最左下）的设备开始，
        /// 每次选离当前点最近的未连设备——得到不交叉回头的链式顺序。
        /// </summary>
        public static List<CircuitNode> OrderByNearest(
            IEnumerable<BlockReference> blocks, Point3d? panelPoint)
        {
            var remaining = blocks.Select(b => new CircuitNode { Block = b }).ToList();
            var ordered = new List<CircuitNode>();
            if (remaining.Count == 0) return ordered;

            CircuitNode current;
            if (panelPoint.HasValue)
            {
                current = remaining.OrderBy(
                    n => n.Position.DistanceTo(panelPoint.Value)).First();
            }
            else
            {
                current = remaining.OrderBy(n => n.Position.Y)
                    .ThenBy(n => n.Position.X).First();
            }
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
        /// 画一条回路：配电箱 → 设备1 → 设备2 → … 连线多段线，
        /// 每个设备旁标「回路-线序」，回路起点标回路编号。
        /// 返回实际连接的设备数。
        /// </summary>
        public static int WireCircuit(Database db, Transaction tr,
            List<CircuitNode> ordered, Point3d? panelPoint,
            string circuitId, string wireLayer, string labelLayer)
        {
            if (ordered.Count == 0) return 0;
            var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
            var wireLayerId = LayerService.EnsureLayer(db, tr, wireLayer);
            var labelLayerId = LayerService.EnsureLayer(db, tr, labelLayer);

            // 连线多段线
            var pline = new Polyline { LayerId = wireLayerId };
            int idx = 0;
            if (panelPoint.HasValue)
                pline.AddVertexAt(idx++, To2d(panelPoint.Value), 0, 0, 0);
            foreach (var node in ordered)
                pline.AddVertexAt(idx++, To2d(node.Position), 0, 0, 0);
            space.AppendEntity(pline);
            tr.AddNewlyCreatedDBObject(pline, true);

            // 线序标注 + 属性回写
            for (int i = 0; i < ordered.Count; i++)
            {
                var node = ordered[i];
                int seq = i + 1;
                var label = new DBText
                {
                    TextString = $"{circuitId}-{seq}",
                    Position = node.Position + new Vector3d(120, 120, 0),
                    Height = 90,
                    LayerId = labelLayerId
                };
                space.AppendEntity(label);
                tr.AddNewlyCreatedDBObject(label, true);
                SetAttribute(tr, node.Block, "CIRCUIT", circuitId);
                SetAttribute(tr, node.Block, "SEQ", seq.ToString());
            }

            // 回路编号标在链首（配电箱旁或第一个设备旁）
            var head = panelPoint ?? ordered[0].Position;
            var circuitLabel = new DBText
            {
                TextString = circuitId,
                Position = head + new Vector3d(150, 200, 0),
                Height = 140,
                LayerId = labelLayerId
            };
            space.AppendEntity(circuitLabel);
            tr.AddNewlyCreatedDBObject(circuitLabel, true);

            return ordered.Count;
        }

        /// <summary>给块参照写属性值（属性不存在则跳过）。</summary>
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

        /// <summary>读块参照属性值。</summary>
        public static string GetAttribute(Transaction tr, BlockReference br, string tag)
        {
            foreach (ObjectId attId in br.AttributeCollection)
            {
                var att = tr.GetObject(attId, OpenMode.ForRead) as AttributeReference;
                if (att != null && att.Tag == tag) return att.TextString;
            }
            return "";
        }

        /// <summary>在当前空间找配电箱块（落「配电箱」层或块名含配电箱），返回其位置。</summary>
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

        private static Point2d To2d(Point3d p) => new Point2d(p.X, p.Y);
    }
}

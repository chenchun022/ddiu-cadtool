using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;

namespace CadToolbox.Layers
{
    /// <summary>
    /// 图层服务：按预设建层/同步属性，模块绘图自动落层。
    /// 所有方法须在文档锁 + 事务内调用（ApplyPresets 自带事务）。
    /// </summary>
    public static class LayerService
    {
        /// <summary>
        /// 确保预设图层存在并返回其 ObjectId。
        /// 已存在时：syncExisting=true 则把颜色/线型/线宽/打印同步为预设值。
        /// </summary>
        public static ObjectId EnsureLayer(Database db, Transaction tr,
            LayerPreset preset, bool syncExisting = false)
        {
            var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(preset.Name))
            {
                var id = lt[preset.Name];
                if (syncExisting)
                {
                    var existing = (LayerTableRecord)tr.GetObject(id, OpenMode.ForWrite);
                    ApplyProperties(db, tr, existing, preset);
                }
                return id;
            }

            lt.UpgradeOpen();
            var layer = new LayerTableRecord { Name = preset.Name };
            ApplyProperties(db, tr, layer, preset);
            var newId = lt.Add(layer);
            tr.AddNewlyCreatedDBObject(layer, true);
            return newId;
        }

        /// <summary>按图层名确保存在（查预设表；不在表里则按默认属性建）。</summary>
        public static ObjectId EnsureLayer(Database db, Transaction tr, string name,
            bool syncExisting = false)
        {
            var preset = LayerPresets.Find(name)
                ?? new LayerPreset { Category = "自定义", Name = name, ColorIndex = 7 };
            return EnsureLayer(db, tr, preset, syncExisting);
        }

        /// <summary>
        /// 确保图层存在并设为当前层——模块绘图的统一入口。
        /// 例：灯具模块调用 EnsureAndSetCurrent(db, tr, LayerNames.天花灯具)，
        /// 之后画的实体自动落在天花灯具层。
        /// </summary>
        public static ObjectId EnsureAndSetCurrent(Database db, Transaction tr, string name)
        {
            var id = EnsureLayer(db, tr, name);
            db.Clayer = id;
            return id;
        }

        /// <summary>
        /// 批量应用预设（自带事务）。categories 为 null 表示全部。
        /// 返回 (新建数, 同步数)。
        /// </summary>
        public static (int Created, int Synced) ApplyPresets(Database db,
            ICollection<string> categories = null, bool syncExisting = true)
        {
            int created = 0, synced = 0;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                foreach (var preset in LayerPresets.All)
                {
                    if (categories != null && !categories.Contains(preset.Category))
                        continue;
                    bool exists = lt.Has(preset.Name);
                    EnsureLayer(db, tr, preset, syncExisting);
                    if (exists) { if (syncExisting) synced++; }
                    else created++;
                }
                tr.Commit();
            }
            return (created, synced);
        }

        private static void ApplyProperties(Database db, Transaction tr,
            LayerTableRecord layer, LayerPreset preset)
        {
            layer.Color = Color.FromColorIndex(ColorMethod.ByAci, preset.ColorIndex);
            layer.LineWeight = ToLineWeight(preset.LineWeightMm);
            layer.IsPlottable = preset.Plot;
            layer.IsLocked = preset.Locked;
            layer.LinetypeObjectId = EnsureLinetype(db, tr, preset.Linetype);
            if (!string.IsNullOrEmpty(preset.Note))
                layer.Description = preset.Note;
        }

        /// <summary>确保线型已加载（从 acadiso.lin / acad.lin 加载），失败退回 Continuous。</summary>
        public static ObjectId EnsureLinetype(Database db, Transaction tr, string name)
        {
            if (string.IsNullOrEmpty(name) ||
                name.Equals("Continuous", StringComparison.OrdinalIgnoreCase))
                return db.ContinuousLinetype;

            var ltt = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
            if (ltt.Has(name)) return ltt[name];

            foreach (var file in new[] { "acadiso.lin", "acad.lin" })
            {
                try
                {
                    db.LoadLineTypeFile(name, file);
                    ltt = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
                    if (ltt.Has(name)) return ltt[name];
                }
                catch { /* 换下一个线型文件再试 */ }
            }
            return db.ContinuousLinetype;
        }

        private static LineWeight ToLineWeight(double mm)
        {
            // LineWeight 枚举值 = mm×100，取最接近的档位
            int[] steps = { 0, 5, 9, 13, 15, 18, 20, 25, 30, 35, 40, 50, 53, 60, 70, 80, 90, 100 };
            int target = (int)Math.Round(mm * 100);
            int best = steps[0];
            foreach (var s in steps)
                if (Math.Abs(s - target) < Math.Abs(best - target)) best = s;
            return (LineWeight)best;
        }
    }
}

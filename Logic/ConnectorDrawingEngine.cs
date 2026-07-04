using System;
using System.Collections.Generic;
using System.Linq;
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.Colors;
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.EditorInput;
using ZwSoft.ZwCAD.Geometry;

namespace SystemDiagram_AddConnectorModule.Logic
{
    /// <summary>
    /// 接插件绘制引擎。
    /// 交互流程：
    /// 1. 反复框选端点区域 — 首次框选显示红色圆(选中)，再次框选已选端点则取消(删除圆)
    /// 2. 右键/回车确认选择，ESC 取消操作
    /// 3. 确认后在所有选中端点处插入接插件属性块(不旋转，rotation=0)
    /// 4. 删除所有标记圆
    /// </summary>
    public class ConnectorDrawingEngine
    {
        private readonly string _blockName;
        private const double MarkerCircleRadius = 2.0;
        private const double PointTolerance = 0.001;

        public ConnectorDrawingEngine(string blockName)
        {
            _blockName = blockName;
        }

        /// <summary>
        /// 执行完整的接插件绘制流程
        /// </summary>
        public bool Execute()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return false;

            Editor ed = doc.Editor;
            Database db = doc.Database;

            // 已选端点表：端点坐标 → (另一端坐标, 圆ObjectId)
            var selected = new Dictionary<Point3d, EndpointInfo>(new Point3dComparer());

            ed.WriteMessage("\n提示: 框选线段端点区域。右键/回车确认选择，ESC 取消操作。");

            // ========== Phase 1: 框选 + toggle 选择循环 ==========
            while (true)
            {
                // GetPoint: AllowNone=true 时，右键/回车返回 PromptStatus.None
                //                           ESC 返回 PromptStatus.Cancel
                PromptPointOptions ppOpts = new PromptPointOptions(
                    selected.Count == 0
                        ? "\n指定第一个角点: "
                        : $"\n已选 {selected.Count} 个端点 — 指定第一个角点: ");
                ppOpts.AllowNone = true;

                PromptPointResult ppRes = ed.GetPoint(ppOpts);

                // 右键/回车 → 确认选择
                if (ppRes.Status == PromptStatus.None)
                {
                    if (selected.Count == 0)
                    {
                        ed.WriteMessage("\n尚未选择任何端点，请先框选。");
                        continue;
                    }
                    break; // 确认，进入插入阶段
                }

                // ESC → 取消操作
                if (ppRes.Status == PromptStatus.Cancel)
                {
                    EraseAllCircles(selected, db);
                    ed.WriteMessage("\n操作已取消。");
                    return false;
                }

                if (ppRes.Status != PromptStatus.OK)
                    continue;

                Point3d firstCorner = ppRes.Value;

                // 第二个角点（GetCorner 不支持 AllowNone，ESC 取消本次框选）
                PromptCornerOptions pcOpts = new PromptCornerOptions(
                    "\n指定对角点: ", firstCorner);

                PromptPointResult pcRes = ed.GetCorner(pcOpts);
                if (pcRes.Status != PromptStatus.OK)
                {
                    ed.WriteMessage("\n取消本次框选，继续。");
                    continue;
                }

                // 在框选区域内查找端点并切换选择状态
                ToggleEndpointsInRectangle(firstCorner, pcRes.Value, ed, db, selected);

                ed.WriteMessage($"\n当前已选择 {selected.Count} 个端点。继续框选，或右键/回车确认。");
            }

            // ========== Phase 2: 插入块并删除圆圈 ==========
            using (DocumentLock dl = doc.LockDocument())
            {
                Transaction tr = db.TransactionManager.StartTransaction();
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord ms = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    int insertedCount = 0;

                    foreach (var kvp in selected)
                    {
                        Point3d endpoint = kvp.Key;
                        Point3d otherEndpoint = kvp.Value.OtherEndpoint;

                        // 计算插入位置(不旋转，rotation=0)
                        Point3d insertionPoint = CalculateInsertion(endpoint, otherEndpoint);

                        bool ok = InsertConnectorBlock(
                            insertionPoint, 0.0, tr, ms, db, ed, _blockName);
                        if (ok)
                            insertedCount++;

                        // 删除标记圆
                        if (kvp.Value.CircleId != ObjectId.Null && kvp.Value.CircleId.IsValid)
                        {
                            Circle circle = (Circle)tr.GetObject(
                                kvp.Value.CircleId, OpenMode.ForWrite, true);
                            circle.Erase();
                        }
                    }

                    tr.Commit();

                    if (insertedCount > 0)
                        ed.WriteMessage($"\n成功插入 {insertedCount} 个接插件，标记圆已清除。");
                    else
                        ed.WriteMessage("\n未插入任何接插件(块定义可能不存在)。");

                    ed.UpdateScreen();
                    ed.Regen();
                    return insertedCount > 0;
                }
                catch (Exception ex)
                {
                    ed.WriteMessage("\n错误: " + ex.Message);
                    tr.Abort();
                    return false;
                }
            }
        }

        /// <summary>
        /// 在框选区域内查找线段端点，并切换其选择状态。
        /// 未选中的端点 → 绘制红色圆(选中)
        /// 已选中的端点 → 删除圆(取消选择)
        /// </summary>
        /*
        修改方案（仅改动 ToggleEndpointsInRectangle 方法）
            现有代码基础上，针对 Polyline 分支增加遍历所有顶点的逻辑。对于每个顶点，如果它在框选矩形内，则获取它的相邻顶点（按多段线顺序，前一个或后一个），并存入 selected 字典。

            相邻顶点选择策略：

            若顶点是起点（索引0），相邻顶点取索引1。

            若顶点是终点（索引 NumberOfVertices-1），相邻顶点取索引 NumberOfVertices-2。

            若顶点是中间点，我们默认取后一个顶点（索引+1），因为这样块会沿着线段前进方向放置，保证块位于该线段的内侧（不会超出线段端点）。你也可以根据业务需求改为取前一个，或者选择两者中 X 方向变化较大的一个，但这里先按“向后取”实现，逻辑清晰。


        */
        private void ToggleEndpointsInRectangle(
            Point3d firstPt, Point3d secondPt,
            Editor ed, Database db,
            Dictionary<Point3d, EndpointInfo> selected)
        {
            double minX = Math.Min(firstPt.X, secondPt.X);
            double maxX = Math.Max(firstPt.X, secondPt.X);
            double minY = Math.Min(firstPt.Y, secondPt.Y);
            double maxY = Math.Max(firstPt.Y, secondPt.Y);

            PromptSelectionResult selRes = ed.SelectCrossingWindow(firstPt, secondPt);
            if (selRes.Status != PromptStatus.OK || selRes.Value == null)
            {
                ed.WriteMessage("\n未选中任何实体。");
                return;
            }

            var foundEndpoints = new Dictionary<Point3d, Point3d>(new Point3dComparer());

            Transaction tr = db.TransactionManager.StartTransaction();
            try
            {
                foreach (SelectedObject selObj in selRes.Value)
                {
                    if (selObj == null) continue;
                    Entity ent = (Entity)tr.GetObject(selObj.ObjectId, OpenMode.ForRead);

                    if (ent is Polyline pline)
                    {
                        // ===== 升级点：遍历所有顶点 =====
                        int count = pline.NumberOfVertices;
                        for (int i = 0; i < count; i++)
                        {
                            Point3d vertex = pline.GetPoint3dAt(i);
                            if (!IsPointInRect(vertex, minX, maxX, minY, maxY))
                                continue;

                            // 获取相邻顶点 (另一端)
                            Point3d adjacent;
                            if (i == 0)
                                adjacent = pline.GetPoint3dAt(1);
                            else if (i == count - 1)
                                adjacent = pline.GetPoint3dAt(i - 1);
                            else
                                adjacent = pline.GetPoint3dAt(i + 1); // 取后一个，保证方向连续性

                            // 如果该顶点还没被记录，则加入；若已存在则忽略（由后面toggle统一处理）
                            if (!foundEndpoints.ContainsKey(vertex))
                                foundEndpoints.Add(vertex, adjacent);
                        }
                    }
                    else if (ent is Line line)
                    {
                        // 原有Line处理保持不变
                        if (IsPointInRect(line.StartPoint, minX, maxX, minY, maxY))
                            foundEndpoints[line.StartPoint] = line.EndPoint;
                        if (IsPointInRect(line.EndPoint, minX, maxX, minY, maxY))
                            foundEndpoints[line.EndPoint] = line.StartPoint;
                    }
                    // 其他类型实体可忽略
                }

                // ----- 以下切换逻辑（选中/取消）完全不变 -----
                BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                BlockTableRecord ms = (BlockTableRecord)tr.GetObject(
                    bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                foreach (var kvp in foundEndpoints)
                {
                    Point3d ep = kvp.Key;
                    Point3d other = kvp.Value;

                    if (selected.ContainsKey(ep))
                    {
                        ObjectId circleId = selected[ep].CircleId;
                        if (circleId != ObjectId.Null && circleId.IsValid)
                        {
                            Circle c = (Circle)tr.GetObject(circleId, OpenMode.ForWrite, true);
                            c.Erase();
                        }
                        selected.Remove(ep);
                        ed.WriteMessage($"\n  - 取消选择端点: ({ep.X:F1},{ep.Y:F1})");
                    }
                    else
                    {
                        ObjectId circleId = DrawMarkerCircle(ep, tr, ms);
                        selected[ep] = new EndpointInfo
                        {
                            OtherEndpoint = other,
                            CircleId = circleId
                        };
                        ed.WriteMessage($"\n  + 选择端点: ({ep.X:F1},{ep.Y:F1})");
                    }
                }

                tr.Commit();
            }
            catch (Exception ex)
            {
                ed.WriteMessage("\n错误: " + ex.Message);
                tr.Abort();
            }
}

        /// <summary>
        /// 判断点是否在矩形内
        /// </summary>
        private static bool IsPointInRect(Point3d pt,
            double minX, double maxX, double minY, double maxY)
        {
            return pt.X >= minX && pt.X <= maxX && pt.Y >= minY && pt.Y <= maxY;
        }

        /// <summary>
        /// 绘制红色标记圆，返回其 ObjectId
        /// </summary>
        private ObjectId DrawMarkerCircle(Point3d center, Transaction tr, BlockTableRecord ms)
        {
            Circle circle = new Circle();
            circle.Center = center;
            circle.Radius = MarkerCircleRadius;
            circle.Color = Color.FromRgb(255, 0, 0);
            ms.AppendEntity(circle);
            tr.AddNewlyCreatedDBObject(circle, true);
            return circle.ObjectId;
        }

        /// <summary>
        /// 计算接插件块的插入位置（块不旋转，rotation=0）。
        /// 块基点[0,0]，向左延伸10个单位，即块在插入点处覆盖 [X-10, X]。
        /// 
        /// 核心规则：块必须完全落在线段内部，不能超出端点。
        /// - 方向 X>=0（线段从端点向右延伸）：插入点 = 端点 + 10，块覆盖 [端点X, 端点X+10]
        ///   例：端点(0,0), 另一端点(6000,0) → 插入(10,0)，块覆盖[0,10]
        /// - 方向 X<0（线段从端点向左延伸）：插入点 = 端点，块覆盖 [端点X-10, 端点X]
        ///   例：端点(6000,0), 另一端点(0,0) → 插入(6000,0)，块覆盖[5990,6000]
        /// </summary>
        private Point3d CalculateInsertion(
            Point3d selectedEndpoint,
            Point3d otherEndpoint)   // ← 还原为两个 Point3d
                {
                    Vector3d dir = otherEndpoint - selectedEndpoint;

                    if (dir.X >= 0)
                        // 线段向右/上延伸 → 块放在端点右侧（内侧）
                        return selectedEndpoint + new Vector3d(10, 0, 0);
                    else
                        // 线段向左/下延伸 → 块放在端点处（块向左延伸覆盖内侧）
                        return selectedEndpoint;
                }

        /// <summary>
        /// 插入接插件属性块
        /// </summary>
        private bool InsertConnectorBlock(
            Point3d insertionPoint,
            double rotation,
            Transaction tr,
            BlockTableRecord ms,
            Database db,
            Editor ed,
            string blockName)
        {
            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

            if (!bt.Has(blockName))
            {
                ed.WriteMessage($"\n警告: 块 '{blockName}' 在当前图形中不存在。");
                return false;
            }

            ObjectId blockId = bt[blockName];

            BlockReference br = new BlockReference(insertionPoint, blockId);
            try
            {
                br.Rotation = rotation; // rotation = 0，不旋转
                ms.AppendEntity(br);
                tr.AddNewlyCreatedDBObject(br, true);

                // 添加属性引用
                BlockTableRecord blockDef = (BlockTableRecord)tr.GetObject(blockId, OpenMode.ForRead);
                foreach (ObjectId id in blockDef)
                {
                    Entity defEnt = (Entity)tr.GetObject(id, OpenMode.ForRead);
                    if (defEnt is AttributeDefinition attDef)
                    {
                        AttributeReference attRef = new AttributeReference();
                        attRef.SetAttributeFromBlock(attDef, br.BlockTransform);
                        attRef.Position = attDef.Position.TransformBy(br.BlockTransform);
                        br.AttributeCollection.AppendAttribute(attRef);
                        tr.AddNewlyCreatedDBObject(attRef, true);
                    }
                }

                return true;
            }
            catch
            {
                br.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 删除所有标记圆(取消操作时调用)
        /// </summary>
        private void EraseAllCircles(Dictionary<Point3d, EndpointInfo> selected, Database db)
        {
            if (selected.Count == 0)
                return;

            Transaction tr = db.TransactionManager.StartTransaction();
            try
            {
                foreach (var kvp in selected)
                {
                    if (kvp.Value.CircleId != ObjectId.Null && kvp.Value.CircleId.IsValid)
                    {
                        Circle c = (Circle)tr.GetObject(kvp.Value.CircleId, OpenMode.ForWrite, true);
                        c.Erase();
                    }
                }
                tr.Commit();
            }
            catch
            {
                tr.Abort();
            }
        }

        // ========== 辅助类 ==========

        /// <summary>
        /// 已选端点信息
        /// </summary>
        private class EndpointInfo
        {
            public Point3d OtherEndpoint { get; set; }
            public ObjectId CircleId { get; set; }
        }

        /// <summary>
        /// Point3d 相等比较器(带容差)
        /// </summary>
        private class Point3dComparer : IEqualityComparer<Point3d>
        {
            public bool Equals(Point3d a, Point3d b)
            {
                return Math.Abs(a.X - b.X) < PointTolerance &&
                       Math.Abs(a.Y - b.Y) < PointTolerance &&
                       Math.Abs(a.Z - b.Z) < PointTolerance;
            }

            public int GetHashCode(Point3d pt)
            {
                int hx = Math.Round(pt.X, 3).GetHashCode();
                int hy = Math.Round(pt.Y, 3).GetHashCode();
                int hz = Math.Round(pt.Z, 3).GetHashCode();
                return hx ^ (hy * 397) ^ (hz * 397 * 397);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.Colors;
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.EditorInput;
using ZwSoft.ZwCAD.Geometry;

namespace SystemDiagram_AddConnectorModule.Logic
{
    /// <summary>
    /// 接插件绘制引擎。
    /// 负责完整的绘制流程：
    /// 1. 框选多线段/直线，自动识别端点
    /// 2. 用圆标记选中的端点
    /// 3. 在端点处插入接插件属性块
    /// </summary>
    public class ConnectorDrawingEngine
    {
        private readonly string _blockName;

        /// <summary>
        /// 标记圆的半径
        /// </summary>
        private const double MarkerCircleRadius = 2.0;

        public ConnectorDrawingEngine(string blockName)
        {
            _blockName = blockName;
        }

        /// <summary>
        /// 执行完整的接插件绘制流程
        /// </summary>
        /// <returns>绘制成功返回 true，用户取消返回 false</returns>
        public bool Execute()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return false;

            Editor ed = doc.Editor;
            Database db = doc.Database;

            // Step 1: 框选区域，识别多线段端点
            RectangleSelectJig rectJig = new RectangleSelectJig();
            string status = rectJig.SelectRectangle(
                "\n请框选需要插入接插件的线段端点区域: ");

            if (status != "OK")
            {
                ed.WriteMessage("\n操作已取消。");
                return false;
            }

            // Step 2: 在框选区域内查找多线段和直线
            Point3d firstPt = rectJig.FirstCorner;
            Point3d secondPt = rectJig.SecondCorner;

            using (DocumentLock dl = doc.LockDocument())
            {
                Transaction tr = db.TransactionManager.StartTransaction();
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord ms = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // 使用交叉窗口选择实体
                    PromptSelectionOptions selOpts = new PromptSelectionOptions();
                    PromptSelectionResult selRes = ed.SelectCrossingWindow(firstPt, secondPt);

                    if (selRes.Status != PromptStatus.OK || selRes.Value == null)
                    {
                        ed.WriteMessage("\n未选择到任何实体。操作终止。");
                        tr.Commit();
                        return false;
                    }

                    bool anyInserted = false;

                    foreach (SelectedObject selObj in selRes.Value)
                    {
                        if (selObj == null)
                            continue;

                        Entity ent = (Entity)tr.GetObject(selObj.ObjectId, OpenMode.ForRead);

                        Point3d? endpoint = null;
                        Point3d? otherEndpoint = null;

                        // 处理多线段
                        if (ent is Polyline pline)
                        {
                            endpoint = FindEndpointInRectangle(pline, rectJig, tr, out otherEndpoint);
                        }
                        // 处理直线
                        else if (ent is Line line)
                        {
                            endpoint = FindEndpointInRectangle(line, rectJig, out otherEndpoint);
                        }

                        if (endpoint.HasValue && otherEndpoint.HasValue)
                        {
                            // Step 3: 绘制标记圆
                            DrawMarkerCircle(endpoint.Value, tr, ms);

                            // Step 4: 计算插入位置和旋转角度
                            Point3d insertionPoint;
                            double rotation;
                            CalculateInsertion(
                                endpoint.Value,
                                otherEndpoint.Value,
                                out insertionPoint,
                                out rotation);

                            // Step 5: 插入接插件属性块
                            bool inserted = InsertConnectorBlock(
                                insertionPoint, rotation, tr, ms, db, ed);

                            if (inserted)
                                anyInserted = true;
                        }
                    }

                    tr.Commit();

                    if (anyInserted)
                    {
                        ed.WriteMessage("\n接插件插入完成。");
                    }
                    else
                    {
                        ed.WriteMessage("\n未找到合适的端点，或接插件块不存在。");
                    }

                    ed.UpdateScreen();
                    ed.Regen();
                    return anyInserted;
                }
                catch (Exception ex)
                {
                    ed.WriteMessage($"\n错误: {ex.Message}");
                    tr.Abort();
                    return false;
                }
            }
        }

        /// <summary>
        /// 在多线段中查找框选区域内的端点
        /// </summary>
        private Point3d? FindEndpointInRectangle(Polyline pline, RectangleSelectJig rectJig,
            Transaction tr, out Point3d? otherEndpoint)
        {
            otherEndpoint = null;

            Point3d startPoint = pline.StartPoint;
            Point3d endPoint = pline.EndPoint;

            bool startInside = rectJig.IsPointInside(startPoint);
            bool endInside = rectJig.IsPointInside(endPoint);

            if (startInside)
            {
                otherEndpoint = endPoint;
                return startPoint;
            }
            if (endInside)
            {
                otherEndpoint = startPoint;
                return endPoint;
            }

            return null;
        }

        /// <summary>
        /// 在直线中查找框选区域内的端点
        /// </summary>
        private Point3d? FindEndpointInRectangle(Line line, RectangleSelectJig rectJig,
            out Point3d? otherEndpoint)
        {
            otherEndpoint = null;

            Point3d startPoint = line.StartPoint;
            Point3d endPoint = line.EndPoint;

            bool startInside = rectJig.IsPointInside(startPoint);
            bool endInside = rectJig.IsPointInside(endPoint);

            if (startInside)
            {
                otherEndpoint = endPoint;
                return startPoint;
            }
            if (endInside)
            {
                otherEndpoint = startPoint;
                return endPoint;
            }

            return null;
        }

        /// <summary>
        /// 绘制标记圆，提醒用户选择了对应的端点
        /// </summary>
        private void DrawMarkerCircle(Point3d center, Transaction tr, BlockTableRecord ms)
        {
            Circle circle = new Circle();
            try
            {
                circle.Center = center;
                circle.Radius = MarkerCircleRadius;
                circle.Color = Color.FromRgb(255, 0, 0); // 红色标记
                ms.AppendEntity(circle);
                tr.AddNewlyCreatedDBObject(circle, true);
            }
            catch
            {
                circle.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 计算接插件块的插入位置和旋转角度。
        ///
        /// 块基点[0,0,0]，左上角[-10, 1.5]，右下角[0, -1.5]
        /// 块沿X轴负方向延伸10个单位。
        ///
        /// 规则：
        /// - 接插件应在线段上，不超出端点
        /// - 如果选中起点：插入位置 = 起点 + 10 * 方向(起点→终点)
        ///   块从起点延伸到起点+10*方向
        /// - 如果选中终点：插入位置 = 终点
        ///   块从终点-10*方向延伸到终点
        /// </summary>
        private void CalculateInsertion(
            Point3d selectedEndpoint,
            Point3d otherEndpoint,
            out Point3d insertionPoint,
            out double rotation)
        {
            // 计算线段方向（从选中端点指向另一端点）
            Vector3d direction = otherEndpoint - selectedEndpoint;
            double length = direction.Length;
            if (length < 0.0001)
            {
                insertionPoint = selectedEndpoint;
                rotation = 0;
                return;
            }
            direction = direction / length; // 归一化

            // 旋转角度 = 线段方向与X轴的夹角
            rotation = Math.Atan2(direction.Y, direction.X);

            // 插入位置 = 选中端点 + BlockWidth * 方向
            // 这样块从选中端点延伸到选中端点+BlockWidth*方向（即块不超出端点）
            insertionPoint = selectedEndpoint + direction * ConnectorTypes.BlockWidth;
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
            Editor ed)
        {
            // 检查块是否存在于块表中
            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

            if (!bt.Has(_blockName))
            {
                ed.WriteMessage($"\n警告: 块 '{_blockName}' 在当前图形中不存在。");
                return false;
            }

            ObjectId blockId = bt[_blockName];

            // 创建块引用
            BlockReference br = new BlockReference(insertionPoint, blockId);
            try
            {
                br.Rotation = rotation;
                ms.AppendEntity(br);
                tr.AddNewlyCreatedDBObject(br, true);

                // 添加属性引用（如果块定义中包含属性定义）
                BlockTableRecord blockDef = (BlockTableRecord)tr.GetObject(blockId, OpenMode.ForRead);
                foreach (ObjectId id in blockDef)
                {
                    Entity defEnt = (Entity)tr.GetObject(id, OpenMode.ForRead);
                    if (defEnt is AttributeDefinition attDef)
                    {
                        AttributeReference attRef = new AttributeReference();
                        try
                        {
                            attRef.SetAttributeFromBlock(attDef, br.BlockTransform);
                            attRef.Position = attDef.Position.TransformBy(br.BlockTransform);
                            br.AttributeCollection.AppendAttribute(attRef);
                            tr.AddNewlyCreatedDBObject(attRef, true);
                        }
                        catch
                        {
                            attRef.Dispose();
                            throw;
                        }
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
    }
}

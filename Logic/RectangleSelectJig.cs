using System;
using System.Collections.Generic;
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.EditorInput;
using ZwSoft.ZwCAD.Geometry;

namespace SystemDiagram_AddConnectorModule.Logic
{
    /// <summary>
    /// 矩形框选Jig，用于框选多线段并自动识别端点。
    /// 用户通过拾取两个角点来定义一个选择矩形，
    /// 系统自动识别矩形内多线段的端点。
    /// </summary>
    public class RectangleSelectJig
    {
        private Point3d _firstCorner;
        private Point3d _secondCorner;

        /// <summary>
        /// 获取用户框选的第一个角点
        /// </summary>
        public Point3d FirstCorner => _firstCorner;

        /// <summary>
        /// 获取用户框选的第二个角点
        /// </summary>
        public Point3d SecondCorner => _secondCorner;

        /// <summary>
        /// 启动矩形选择，让用户在图形界面中框选区域
        /// </summary>
        /// <param name="message">提示信息</param>
        /// <returns>"OK"=成功, "Cancel"=用户取消</returns>
        public string SelectRectangle(string message)
        {
            Editor ed = ZwSoft.ZwCAD.ApplicationServices.Application.DocumentManager
                .MdiActiveDocument.Editor;

            // 第一个角点
            PromptPointOptions ptOpts = new PromptPointOptions(message);
            ptOpts.AllowNone = false;
            PromptPointResult ptRes = ed.GetPoint(ptOpts);

            if (ptRes.Status != PromptStatus.OK)
                return "Cancel";

            _firstCorner = ptRes.Value;

            // 第二个角点（使用 GetCorner 提供橡皮筋矩形效果）
            PromptCornerOptions cornerOpts = new PromptCornerOptions(
                "\n指定对角点: ", _firstCorner);
            cornerOpts.AllowNone = false;
            PromptPointResult cornerRes = ed.GetCorner(cornerOpts);

            if (cornerRes.Status != PromptStatus.OK)
                return "Cancel";

            _secondCorner = cornerRes.Value;
            return "OK";
        }

        /// <summary>
        /// 获取框选区域的范围
        /// </summary>
        public Extents3d GetExtents()
        {
            double minX = Math.Min(_firstCorner.X, _secondCorner.X);
            double maxX = Math.Max(_firstCorner.X, _secondCorner.X);
            double minY = Math.Min(_firstCorner.Y, _secondCorner.Y);
            double maxY = Math.Max(_firstCorner.Y, _secondCorner.Y);
            return new Extents3d(
                new Point3d(minX, minY, 0),
                new Point3d(maxX, maxY, 0));
        }

        /// <summary>
        /// 判断点是否在框选区域内
        /// </summary>
        public bool IsPointInside(Point3d point)
        {
            Extents3d ext = GetExtents();
            return point.X >= ext.MinPoint.X &&
                   point.X <= ext.MaxPoint.X &&
                   point.Y >= ext.MinPoint.Y &&
                   point.Y <= ext.MaxPoint.Y;
        }
    }
}

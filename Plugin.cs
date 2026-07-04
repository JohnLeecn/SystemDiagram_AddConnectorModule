using ZwSoft.ZwCAD.Runtime;

namespace SystemDiagram_AddConnectorModule
{
    /// <summary>
    /// 插件入口点，实现 IExtensionApplication 接口。
    /// ZWCAD 加载 DLL 时自动调用 Initialize 方法。
    /// </summary>
    public class Plugin : IExtensionApplication
    {
        public void Initialize()
        {
            var doc = ZwSoft.ZwCAD.ApplicationServices.Application.DocumentManager
                .MdiActiveDocument;
            doc?.Editor.WriteMessage(
                "\n[系统图接插件模块] 已加载。输入 ADDCONNECTOR 打开界面。");
        }

        public void Terminate()
        {
        }
    }
}

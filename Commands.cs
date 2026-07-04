using SystemDiagram_AddConnectorModule.UI;
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.Runtime;

[assembly: ExtensionApplication(typeof(SystemDiagram_AddConnectorModule.Plugin))]
[assembly: CommandClass(typeof(SystemDiagram_AddConnectorModule.Commands))]

namespace SystemDiagram_AddConnectorModule
{
    /// <summary>
    /// 命令注册类。
    /// ADDCONNECTOR — 打开接插件选择对话框，完成后执行绘制。
    /// 
    /// 交互流程（Brief）：
    /// 1. ShowDialog() 模态显示选择窗口（短暂锁定，仅用于选择类型）
    /// 2. 用户点击"绘制" → Close() 关闭窗口 → CAD 立即恢复可交互
    /// 3. 执行绘制引擎（框选端点、插入块）—— 此阶段 CAD 完全可交互
    /// 4. 绘制完成后循环回第1步，可继续选择其他接插件
    /// 5. 用户点击"关闭" → 退出循环，命令结束
    /// </summary>
    public class Commands
    {
        [CommandMethod("ADDCONNECTOR")]
        public void ShowConnectorDialog()
        {
            // 确保 WPF Application 实例存在（WinForms 宿主下需要）
            if (System.Windows.Application.Current == null)
            {
                new System.Windows.Application
                {
                    ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown
                };
            }

            while (true)
            {
                ConnectorDialog dialog = new ConnectorDialog();

                // ShowDialog() 仅在选择类型时短暂锁定 CAD，关闭后立即恢复
                dialog.ShowDialog();

                if (!dialog.ShouldDraw)
                    break;

                Logic.ConnectorDrawingEngine engine =
                    new Logic.ConnectorDrawingEngine(dialog.SelectedBlockName);
                engine.Execute();
            }
        }
    }
}

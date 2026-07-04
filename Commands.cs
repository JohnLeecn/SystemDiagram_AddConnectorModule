using SystemDiagram_AddConnectorModule.UI;
using ZwSoft.ZwCAD.Runtime;

[assembly: ExtensionApplication(typeof(SystemDiagram_AddConnectorModule.Plugin))]
[assembly: CommandClass(typeof(SystemDiagram_AddConnectorModule.Commands))]

namespace SystemDiagram_AddConnectorModule
{
    /// <summary>
    /// 命令注册类。
    /// 在 ZWCAD 中输入 ADDCONNECTOR 即可打开接插件选择对话框。
    /// </summary>
    public class Commands
    {
        [CommandMethod("ADDCONNECTOR")]
        public void ShowConnectorDialog()
        {
            ConnectorDialog dialog = new ConnectorDialog();
            dialog.ShowDialog();
        }
    }
}

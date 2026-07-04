using System;
using System.Windows;
using System.Windows.Controls;
using SystemDiagram_AddConnectorModule.Logic;

namespace SystemDiagram_AddConnectorModule.UI
{
    /// <summary>
    /// 接插件选择对话框。
    /// 用户在此选择接插件类型，点击"绘制"后启动绘制流程。
    /// </summary>
    public partial class ConnectorDialog : Window
    {
        private string _selectedBlockName = "";

        public string SelectedBlockName => _selectedBlockName;

        public ConnectorDialog()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 窗口加载时动态生成接插件分类列表
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            foreach (var category in ConnectorTypes.Categories)
            {
                // 分类标题
                TextBlock header = new TextBlock();
                header.Text = "▶ " + category.Key;
                header.Style = (Style)FindResource("CategoryHeader");
                ConnectorListPanel.Children.Add(header);

                // 该分类下的接插件
                foreach (string blockName in category.Value)
                {
                    RadioButton rb = new RadioButton();
                    rb.Content = blockName;
                    rb.Style = (Style)FindResource("ConnectorItem");
                    rb.Tag = blockName;
                    rb.Checked += ConnectorRadioButton_Checked;
                    ConnectorListPanel.Children.Add(rb);
                }
            }
        }

        /// <summary>
        /// 接插件选择变更
        /// </summary>
        private void ConnectorRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string name)
            {
                _selectedBlockName = name;
                StatusText.Text = $"已选择: {name}";
            }
        }

        /// <summary>
        /// 绘制按钮：隐藏窗口，启动绘制流程，完成后恢复窗口
        /// </summary>
        private void BtnDraw_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedBlockName))
            {
                StatusText.Text = "请先选择一个接插件类型！";
                return;
            }

            try
            {
                // 隐藏窗口，让用户在CAD界面操作
                this.Visibility = Visibility.Hidden;

                ConnectorDrawingEngine engine = new ConnectorDrawingEngine(_selectedBlockName);
                bool success = engine.Execute();

                if (success)
                    StatusText.Text = $"接插件 {_selectedBlockName} 插入成功。";
                else
                    StatusText.Text = "操作未完成。";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"错误: {ex.Message}";
            }
            finally
            {
                // 恢复窗口
                this.Visibility = Visibility.Visible;
                this.Activate();
            }
        }

        /// <summary>
        /// 关闭按钮
        /// </summary>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

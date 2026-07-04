using System;
using System.Windows;
using System.Windows.Controls;
using SystemDiagram_AddConnectorModule.Logic;

namespace SystemDiagram_AddConnectorModule.UI
{
    /// <summary>
    /// 接插件选择对话框。
    /// 使用 ShowDialog() 模态显示，窗口关闭后 CAD 可交互。
    /// 用 Close() 关闭窗口（不用 DialogResult），通过 ShouldDraw 属性判断用户意图。
    /// </summary>
    public partial class ConnectorDialog : Window
    {
        private string _selectedBlockName = "";

        /// <summary>
        /// 用户选中的接插件块名
        /// </summary>
        public string SelectedBlockName => _selectedBlockName;

        /// <summary>
        /// 用户是否点击了"绘制"按钮。
        /// true=执行绘制流程, false=用户点击关闭
        /// </summary>
        public bool ShouldDraw { get; private set; }

        public ConnectorDialog()
        {
            InitializeComponent();
            ShouldDraw = false;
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
                header.Text = "  " + category.Key;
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
                StatusText.Text = "已选择: " + name;
            }
        }

        /// <summary>
        /// 绘制按钮：设置标志并关闭窗口。
        /// 窗口关闭后 Commands.cs 中的 while 循环会继续执行绘制引擎。
        /// </summary>
        private void BtnDraw_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedBlockName))
            {
                StatusText.Text = "请先选择一个接插件类型!";
                return;
            }

            ShouldDraw = true;
            this.Close();  // 关闭窗口，ShowDialog() 返回
        }

        /// <summary>
        /// 关闭按钮：关闭窗口，ShouldDraw=false。
        /// </summary>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            ShouldDraw = false;
            this.Close();  // 关闭窗口，ShowDialog() 返回
        }
    }
}

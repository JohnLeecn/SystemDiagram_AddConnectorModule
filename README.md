# 文档说明  
本工具是协助用户，绘制系统图中的接插件模块。

# 绘图流程

弹出对话框，让用户选择需要增加的接插件类型。
有一个绘制按钮，点击绘制按钮后，让用户选择对应的多线段或者直线，用户选择端点后，分插入对应的属性快（接插件）；


##  接插件属性快名称：
RU_8P8C_Plug
RU_LC_Plug
RU_2LC_Plug
RU_SC_Plug
RU_2SC_Plug
RU_FC_Plug
RU_2FC_Plug
RU_ST_Plug
RU_2ST_Plug
RU_BNC_Plug
RU_HDMI_Plug
RU_DP_Plug
RU_VGA_Plug
RU_DVI_Plug
RU_MiniDP_Plug
RU_X3m_Plug
RU_X4m_Plug
RU_X5m_Plug
RU_X6m_Plug
RU_X3f_Plug
RU_X4f_Plug
RU_X5f_Plug
RU_X6f_Plug
RU_PHX_Plug
RU_NL4m_Plug
RU_NL8m_Plug
RU_BNC75_Plug
RU_BNC50_Plug
RU_SMA_Plug
RU_TNC_Plug
RU_N-TYPE_Plug
RU_F-TYPE_Plug
RU_DB9m_Plug
RU_DB9f_Plug
RU_DB25m_Plug
RU_DB25f_Plug  

## 接插件属性块的尺寸
属性块基点坐标[X=0,Y=0,Z=0]。
左上角点坐标[ X = -10  Y = 1.5  Z = 0],右下角点坐标[ X = 0  Y = -1.5  Z = 0]

## 让用户选择端点。
当用户选择图形界面中选取端点按钮时启动 
1. `RectangleJig`，在用于框选多线段，自动识别其中的多线段的端点。如，用户框选了多线段的右侧，则选取右侧端点，并用'MyCircle.cs'方法，提醒用户选择了对应的端点。
2. `MyCircle.cs `，用于标记用户已经选择的多线段的端点。
3. 把接插件属性块，移动到选中的端点上，但是有一定的逻辑，比如，接插件属性快应该是在这根多线段上，不能超出端点。比如：多线段端点坐标： X = 0  Y = 0  Z = 0， X = 6000  Y = 0  Z = 0，如果用户选中了X = 0  Y = 0  Z = 0端点，那么属性快的端点坐标应该是 X = 10  Y = 0  Z = 0，如果用户选择了X = 6000  Y = 0  Z = 0，那么属性快的端点坐标应该是 X = 6000  Y = 0  Z = 0；


现在我已经完全理解了代码库、SDK 和需求。让我来创建项目。
现在让我来创建所有项目文件。从 .csproj 和核心 C# 文件开始：
现在让我来创建核心绘图引擎：
现在是 WPF XAML 对话框及其后台代码：
接下来是插件入口点和命令注册：
现在让我们尝试构建项目：
XAML 中的中文引号导致了问题。让我来修复它：
编译成功！0 错误 0 警告。让我验证输出文件：
编译成功，DLL 已生成。让我更新任务状态并记录工作日志：
项目已创建并编译成功。以下是完整概况：

## SystemDiagram_AddConnectorModule 项目

**编译状态：0 警告 0 错误** → `bin\Debug\SystemDiagram_AddConnectorModule.dll` (20KB)

### 项目结构

| 文件 | 说明 |
|---|---|
| `Plugin.cs` | IExtensionApplication 入口，ZWCAD 加载时提示 |
| `Commands.cs` | 注册命令 `ADDCONNECTOR`，打开 WPF 对话框 |
| `UI/ConnectorDialog.xaml` | WPF 对话框，按分类列出 36 种接插件，RadioButton 选择 + 绘制/关闭按钮 |
| `UI/ConnectorDialog.xaml.cs` | 事件驱动：动态生成分类列表、隐藏窗口→绘制→恢复 |
| `Logic/ConnectorTypes.cs` | 8 大分类 36 个接插件块名（网络/光纤/视频/USB/音频/同轴/射频/串口） |
| `Logic/RectangleSelectJig.cs` | 矩形框选工具，GetPoint + GetCorner 实现橡皮筋矩形 |
| `Logic/ConnectorDrawingEngine.cs` | 核心引擎：框选→识别端点→红色圆标记→计算偏移→插入属性块 |

### 绘制流程（按 README 要求实现）

1. **弹出对话框** → 用户选择接插件类型（如 `RU_8P8C_Plug`）
2. **点击"绘制"** → 隐藏对话框
3. **框选线段端点区域** → RectangleSelectJig 让用户框选
4. **自动识别端点** → 判断多线段/直线的起点或终点是否在框选区域内
5. **MyCircle 标记** → 在选中端点处绘制红色圆提醒用户
6. **插入属性块** → 按偏移规则放置：
   - 选中端点 → 插入位置 = 端点 + 10 × 方向（指向线段内部）
   - 旋转角度 = 线段方向与 X 轴夹角
   - 确保接插件在线段上不超出端点
7. **恢复对话框** → 显示状态

### 使用方法

在 ZWCAD 中 `NETLOAD` 加载 DLL，输入命令 `ADDCONNECTOR` 即可打开界面。
项目已全部就绪，可直接用 `dotnet build` 编译，或用 Visual Studio / ZWCAD 的 NETLOAD 加载使用。如需调整绘制逻辑（如支持多条线段批量插入、框选方向判断等），随时告诉我。
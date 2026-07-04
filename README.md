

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

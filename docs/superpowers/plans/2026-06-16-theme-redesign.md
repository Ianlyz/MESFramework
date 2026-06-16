# 白色科技风主题实施计划

> **Goal:** 将 MES Framework 从深色工业主题切换为锐利深蓝白色主题

**Architecture:** 以 Styles.xaml 新配色为单一真实来源，所有 XAML 引用主题资源。深色 L 框架 + 纯白内容区 + 硬边细线。

**Tech Stack:** WPF XAML, .NET 8

---

### Task 1: Styles.xaml — 全新配色 + 按钮样式

**Files:** `src/MESFramework.Plugin/Shell/Resources/Styles.xaml`

- 替换全部 Color/SolidColorBrush 为白色主题配色
- ComboBox 模板保持，颜色引用更新
- 新增按钮样式（PrimaryButton, DangerButton, SecondaryButton）
- 保持 TitleBarButtonStyle, CloseButtonStyle, MenuButtonStyle, ActionButtonStyle
- 保持 StatusTextBlock 样式

### Task 2: MainWindow.xaml — Shell 框架

**Files:** `src/MESFramework.Plugin/Shell/Views/MainWindow.xaml`

- 标题栏背景改 #0F172A，文字/图标白色
- 菜单栏背景改 #F8FAFC，边框 #E2E8F0
- 侧边栏背景改 #0F172A，选中项蓝色左边框
- 内容区背景改 #FFFFFF
- 状态栏背景改 #F8FAFC
- 按钮改用新样式引用

### Task 3: MainWindow.xaml.cs — 最大化图标

**Files:** `src/MESFramework.Plugin/Shell/Views/MainWindow.xaml.cs`

- 深色底图标字符可能需要调整（当前使用 Segoe MDL2 Assets）

### Task 4: 对话框和视图 — 颜色同步

**Files:**
- `src/MESFramework.Plugin/Modules/Module.Config/Views/ConfigDialog.xaml`
- `src/MESFramework.Plugin/Modules/Module.Login/Views/LoginDialog.xaml`
- `src/MESFramework.Host/Views/MonitorView.xaml`

- 背景、边框、文字颜色同步白色主题

### Task 5: 其余模块视图

**Files:**
- `LogView.xaml`, `TaskView.xaml`, `VisionView.xaml`, `ProductionView.xaml`
- `VisionDialog.xaml`, `NavigationOrderWindow.xaml`

- 颜色引用同步

### Task 6: 构建验证

```bash
dotnet build MESFramework.sln
```

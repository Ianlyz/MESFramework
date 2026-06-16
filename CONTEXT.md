# MES Framework — 项目上下文

> 最后更新: 2026-06-16 | 构建: ✅ 0 错误 0 警告

## 项目概述

WPF (.NET 8) 桌面 MES 框架应用。Prism 模块化架构，插件式宿主 + 模块系统。白色科技风主题（锐利深蓝 L 形框架）。CollectionEditorWindow 支持 List/Entity 双模式编辑，嵌套复杂类型，Bool/Enum/List/Complex 属性编辑。

## 架构

`
MESFramework/
├── MESFramework.Core/          # 核心共享模型、接口、枚举
├── MESFramework.Infrastructure/# 基础设施（日志、数据访问）
├── MESFramework.Shell/         # Shell 抽象接口
├── MESFramework.Host/          # 宿主进程 — Program.cs, App.cs, 任务引擎, MonitorView
├── MESFramework.Plugin/        # 主插件 — 全局资源、Shell 实现、所有模块实现
│   ├── Shell/                  # MainWindow, Styles.xaml, ViewModels
│   ├── Modules/
│   │   ├── Module.Config/      # 系统配置 + 导航顺序编辑 + ConfigDialog
│   │   ├── Module.Log/         # 系统日志 + 运行时日志 (双流)
│   │   ├── Module.Login/       # 登录认证
│   │   ├── Module.Production/  # 生产管理
│   │   ├── Module.TaskManagement/ # 任务管理
│   │   └── Module.Vision/      # 视觉检测
│   ├── Core/                   # Interfaces, Models (SystemConfig 等)
│   └── Infrastructure/         # Logging, Tasks 基类
└── src/Modules/                # 模块 csproj 包装（实际代码在 Plugin 内）
`

## 技术栈

- **运行时**: .NET 8 (Windows), WPF
- **MVVM**: Prism (Unity 容器), Region/Module 导航
- **日志**: Log4Net (Log4NetService)
- **任务引擎**: 基于 BackgroundService 的定时任务 (DataCollection, DeviceHeartbeat, ProductInspection)
- **主题**: 纯 XAML 资源样式，无第三方 UI 库

## 主题配色 (白色科技风)

| 区域 | 颜色 | 用途 |
|------|------|------|
| 框架区 | #0F172A (Deep Navy) | 标题栏、侧边栏背景 |
| 选中态 | #2563EB (Active Blue) | 侧边栏选中左边框、高亮 |
| 内容区 | #FFFFFF | 主内容背景 |
| 表面 | #F8FAFC (Light Gray) | 工具栏、面板头、状态栏 |
| 正文 | #1E293B | 标题、正文 |
| 辅助 | #64748B | 标签、次要信息 |
| 边框 | #E2E8F0 / #CBD5E1 | 默认/强调分割线 |
| 语义 | #16A34A / #DC2626 / #D97706 | 成功 / 错误 / 警告 |

## 关键文件

| 文件 | 作用 |
|------|------|
| MESFramework.Plugin/Shell/Resources/Styles.xaml | 全局配色、按钮样式、ComboBox 模板 |
| MESFramework.Plugin/Shell/Views/MainWindow.xaml | Shell 框架布局 |
| MESFramework.Plugin/Shell/ViewModels/MainWindowViewModel.cs | Shell 逻辑 |
| MESFramework.Plugin/FrameworkBootstrapper.cs | Prism 启动配置 |
| MESFramework.Host/Program.cs | 应用入口 |
| MESFramework.Plugin/Infrastructure/Logging/LogFileWriter.cs | 结构化日志文件写入 (Logs/{category}/yyyy-MM-dd/HH.log) |
| MESFramework.Plugin/Modules/Module.Log/ | 日志模块（系统事件 + 运行时双流） |
| docs/superpowers/specs/2026-06-16-theme-redesign.md | 主题重设计规格 |
| docs/superpowers/plans/2026-06-16-theme-redesign.md | 实施计划 |

## 最近提交 (2026-06-16)

`
12b0b3b feat: Permission default=Engineer, fix JSON Chinese encoding, add CollectionEditorWindow for List/Complex types
6a1f90b docs: update CONTEXT.md — reflect consolidated project structure
e509fee refactor: consolidate Core/Infrastructure/Shell/Modules into single Plugin project
a72821c feat: ConfigSectionBase property-driven — auto-reflect [ConfigItem] props, support Enum/List/Complex
c0790d0 refactor: ConfigSectionBase abstract class — Host Models/ inherit; 基本/系统 non-extensible
c8253c5 fix: TabControl header — explicit Header binding in ItemContainerStyle
509a71f fix: config dialog ? fix tab titles, remove add/delete/reset, clone-config revert-on-close
44cb714 feat: config page redesign ? tabs, extensible sections, Host entity integration
2af4458 fix: maximized window respects taskbar ? clamp WM_GETMINMAXINFO to working area
4f42a80 feat: structured log file storage ? System/Task folders, daily dirs, hourly files; remove copy button from LogView
029945b fix: restore UTF-8 encoding on RuntimeLogView.xaml, wrap clipboard copy in try-catch
54b8c05 refactor: runtime log — remove copy button, Ctrl+C copies selected rows
31636d3 fix: Host task logs tagged Task category; copy uses snapshot + try-catch
f1ccc71 feat: log filter tabs (All/Warn/Error), auto-scroll, copy to clipboard
58914bb fix: eager-init LogViewModel and RuntimeLogViewModel as singletons
ffe5433 fix: config change log uses Chinese display names
0f2f48d feat: split log streams — system events vs task runtime, sidebar beautification
d3cf5da fix: SecondaryButtonStyle hover Foreground — Color -> Brush
3b2f69f feat: white tech theme — crisp navy L-frame design
c8af286 docs: theme redesign spec
004bb84 Initial: MES Framework dark theme
`

## 会话约定

- 构建命令: dotnet build MESFramework/MESFramework.sln
- 上下文摘要写入此文件 (CONTEXT.md)，每次重要变更后更新
- **编码约定**: 此文件始终保持 UTF-8 编码，更新时使用 Python open(path, 'w', encoding='utf-8') 写入

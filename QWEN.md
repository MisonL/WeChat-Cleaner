# Qwen Code 上下文 - "定时清理IM聊天数据" 项目

## 项目概述

这是一个基于 **.NET 9** 的应用程序，名为 **微信聊天数据清理工具 (WeChat Cleaner)**。其主要目的是在 Windows 平台上清理旧的微信聊天数据文件，以释放磁盘空间。该项目提供了多种交互接口：

1.  **CLI (命令行界面):** 用于自动化或脚本化操作。
2.  **GUI (图形用户界面):** 用于交互式使用。
3.  **Windows 服务:** 用于计划的后台执行。
4.  **MCP 服务器 (模型上下文协议):** 允许 AI 助手与该服务进行交互。

核心功能是扫描指定的微信数据目录，识别早于配置保留期的文件，并将其删除，同时支持包含或排除特定账户或聊天室的选项。

## 关键技术

*   **语言/框架:** C#, .NET 9
*   **UI 框架:** WPF (用于 GUI)
*   **CLI 库:** `System.CommandLine`
*   **日志:** `Serilog` 与 `Microsoft.Extensions.Logging`
*   **配置:** `Microsoft.Extensions.Configuration.Json`
*   **打包:** 自包含的单文件可执行文件
*   **构建系统:** `dotnet` CLI
*   **MCP 服务器:** 基于 HTTP 的自定义服务器，实现了模型上下文协议

## 项目结构

该项目遵循分层架构：

*   `src/WeChatCleaner.App`: 主 CLI 应用程序入口点。
*   `src/WeChatCleaner.CliCore`: 命令行界面的核心逻辑。
*   `src/WeChatCleaner.GUI`: 基于 WPF 的图形用户界面应用程序。
*   `src/WeChatCleaner.ServiceHost`: Windows 服务宿主应用程序。
*   `src/WeChatCleaner.Service`: 清理操作和系统清理的核心业务逻辑。
*   `src/WeChatCleaner.Data`: 数据访问层（看起来比较轻量，可能是接口和模型）。
*   `src/WeChatCleaner.Contracts`: 在项目间共享的接口和模型。
*   `src/WeChatCleaner.Configuration`: 加载、保存和验证应用程序配置的逻辑。
*   `tests/`: 包含各个组件的单元测试和集成测试。
*   `test-assets/`: 包含各种测试文件和过时的测试项目。

## 配置 (`cleaner_config.json`)

应用程序通过一个 JSON 文件进行配置，通常是 `cleaner_config.json`。关键设置包括：

*   `WeChatDataPath`: 微信数据目录的路径。
*   `RetentionDays`: 保留数据的天数。
*   `MaxConcurrentFiles`: 控制文件操作期间的并行级别。
*   `AutoCleanupEnabled` / `CleanupTime`: 启用并安排自动清理。
*   `ExcludedAccountIds` / `IncludedAccountIds`: 要从清理中排除/包含的账户 ID 列表。
*   `ExcludedChatRoomIds` / `IncludedChatRoomIds`: 要从清理中排除/包含的聊天室 ID 列表。
*   `SystemCleanupEnabled` / `SystemCleanupOptions`: 启用并配置系统级清理任务（临时文件、日志等）。
*   `McpServer.Enabled` / `McpServer.Port`: 启用 MCP 服务器并设置其端口。

## 构建和运行

该项目使用标准的 .NET CLI 命令进行构建和发布。

### 先决条件

*   [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### 关键构建命令 (来自 `build.sh`)

这些命令用于为 Windows 构建和打包应用程序：

1.  **清理:**
    ```bash
    dotnet clean src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release
    dotnet clean src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release
    ```
2.  **构建:**
    ```bash
    dotnet build src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release
    dotnet build src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release
    ```
3.  **发布 CLI (Windows):**
    ```bash
    dotnet publish src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o output/...
    ```
4.  **发布 GUI (Windows):**
    ```bash
    dotnet publish src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o output/...
    ```
5.  **发布服务 (Windows):**
    ```bash
    dotnet publish src/WeChatCleaner.ServiceHost/WeChatCleaner.ServiceHost.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o output/...
    ```

### 运行测试

```bash
dotnet test
```

## MCP 服务器 (模型上下文协议)

该应用程序包含一个 MCP 服务器，允许 AI 助手与其交互。它作为 Windows 服务的一部分运行。

### 主要功能

*   **工具:**
    *   `clean`: 启动聊天数据清理过程。支持指定保留天数、账户 ID 和聊天室 ID。
    *   `getStatus`: 检索服务的当前状态。
    *   `getConfig`: 检索当前配置。
    *   `setConfig`: 更新服务配置。
    *   `getPerformance`: 检索性能统计数据（内存、线程、请求）。
    *   `systemClean`: 启动系统级清理（临时文件、日志等）。
*   **资源:**
    *   `file://config.json`: 当前配置。
    *   `file://status.json`: 当前服务状态。
    *   `file://logs/latest.log`: 最新的应用程序日志文件。
    *   `file://performance.json`: 性能统计数据。
*   **默认端口:** 33287 (可配置).

## 开发约定

*   **C#/.NET 标准:** 使用现代 C# 特性（可空引用类型、async/await）和 .NET 9。
*   **依赖注入:** 严重依赖 .NET 内置的 DI 容器，尤其是在服务和 GUI 项目中。
*   **日志:** 使用 `ILogger<T>` 和 `Serilog` 进行结构化日志记录。
*   **配置:** 通过 `IConfigurationService` 进行集中配置管理。
*   **接口:** 使用 `Contracts` 中定义的接口清晰地分离关注点。
*   **打包:** 应用程序发布为自包含的单文件可执行文件，以便在 Windows 上轻松分发。

## 上下文关键文件

*   `README.md`: 功能、用法和开发的主要文档。
*   `cleaner_config.json`: 默认配置模板。
*   `build.sh`: 主构建脚本。
*   `version.sh`: 定义应用程序版本。
*   `src/WeChatCleaner.Contracts/Models/CleanerConfiguration.cs`: 定义配置模型。
*   `src/WeChatCleaner.Contracts/Services/ICleanerService.cs`: 主清理逻辑的接口。
*   `src/WeChatCleaner.Service/CleanerService.cs`: 清理逻辑的实现。
*   `src/WeChatCleaner.Service/SystemCleanerService.cs`: 系统清理逻辑的实现。
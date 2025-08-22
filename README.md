<div align="center">

# 微信聊天数据清理工具 (WeChat Cleaner)

![.NET](https://img.shields.io/badge/.NET-9.0-blue)
![Platform](https://img.shields.io/badge/platform-Windows-blue)
![License](https://img.shields.io/badge/license-MIT-green)

</div>

这是一个现代化重构的微信聊天数据清理工具，专为 Windows 平台设计，使用 .NET 9 技术栈构建。

## 🌟 主要特性

- **现代化 .NET 9 架构**: 使用最新的 .NET 9 特性，性能高效
- **命令行界面 (CLI)**: 提供清晰、灵活的命令行参数进行操作
- **图形用户界面 (GUI)**: 提供直观易用的图形界面，包含完整的CLI功能
- **Windows服务支持**: 可以安装为Windows服务，常驻后台自动运行（可选）
- **MCP Server支持**: 集成大模型上下文协议（Model Context Protocol）服务器，支持AI助手交互
- **一体化应用**: 单个可执行文件同时支持GUI和CLI模式
- **分层架构**: 清晰的项目结构，便于维护和扩展
- **自包含部署**: 无需安装额外的运行时库，可直接运行
- **智能清理**: 支持按账户和聊天室进行精确清理
- **系统优化**: 包含系统垃圾清理功能
- **日志管理**: 自动轮转和清理日志文件
- **完善监控**: 提供详细的性能监控和统计信息

## 🚀 快速开始

## 🚀 快速开始

### 下载和安装

1. 从项目的 [Releases](https://github.com/your-repo/releases) 页面下载最新的 `WeChatCleaner-vX.X.X-windows-cli.zip` 或 `WeChatCleaner-vX.X.X-windows-gui.zip` 文件
2. 解压 ZIP 文件到您想要的目录

### 使用方法

#### 图形用户界面 (GUI)

双击 `WeChatCleaner.GUI.exe` 启动图形界面版本。

#### 命令行界面 (CLI)

```bash
# 基本用法
WeChatCleaner.GUI.exe clean --days 30 --path "C:\Users\YourName\Documents\WeChat Files"

# 查看帮助
WeChatCleaner.GUI.exe --help
WeChatCleaner.GUI.exe clean --help
```

#### Windows服务模式

```bash
# 安装为Windows服务
WeChatCleaner.ServiceHost.exe --install

# 启动服务
WeChatCleaner.ServiceHost.exe --start

# 停止服务
WeChatCleaner.ServiceHost.exe --stop

# 卸载服务
WeChatCleaner.ServiceHost.exe --uninstall
```

## 🤖 MCP Server (大模型上下文协议)

微信聊天数据清理工具集成了MCP Server，支持大模型上下文协议，允许AI助手与服务进行交互。

### 功能特性

#### 工具（Tools）

1. **clean** - 执行微信聊天数据清理
   - 参数：
     - `retentionDays` (integer): 保留天数（1-365）
     - `accountIds` (array): 指定要清理的账户ID列表
     - `chatRoomIds` (array): 指定要清理的聊天室ID列表

2. **getStatus** - 获取服务状态信息

3. **getConfig** - 获取当前配置信息

4. **setConfig** - 设置配置信息
   - 参数：
     - `weChatDataPath` (string): 微信数据路径
     - `retentionDays` (integer): 保留天数（1-365）
     - `maxConcurrentFiles` (integer): 最大并发文件数（1-20）
     - `autoCleanupEnabled` (boolean): 是否启用自动清理
     - `cleanupTime` (string): 清理时间（HH:mm:ss格式）
     - `systemCleanupEnabled` (boolean): 是否启用系统垃圾清理

5. **getPerformance** - 获取服务性能信息

6. **systemClean** - 执行系统垃圾清理
   - 参数：
     - `cleanTempFiles` (boolean): 清理临时文件
     - `cleanLogFiles` (boolean): 清理日志文件
     - `cleanSystemJunk` (boolean): 清理系统垃圾文件
     - `cleanUserTemp` (boolean): 清理用户临时文件
     - `cleanBrowserCache` (boolean): 清理浏览器缓存
     - `cleanRecentFiles` (boolean): 清理访问记录

#### 资源（Resources）

1. **file://config.json** - 当前服务配置信息
2. **file://status.json** - 当前服务运行状态
3. **file://logs/latest.log** - 服务最新日志内容
4. **file://performance.json** - 服务性能统计信息

### 启动MCP Server

MCP Server在Windows服务模式下自动启动，默认监听端口33287。

### 配置MCP Server

在配置文件中可以启用/禁用MCP Server并设置端口：

```json
{
  "McpServer": {
    "Enabled": true,
    "Port": 33287
  }
}
```

### API 示例

#### 初始化连接

```json
{
  "jsonrpc": "2.0",
  "id": "1",
  "method": "initialize",
  "params": {
    "protocolVersion": "2024-08-08",
    "capabilities": {},
    "clientInfo": {
      "name": "YourClient",
      "version": "1.0.0"
    }
  }
}
```

#### 列出可用工具

```json
{
  "jsonrpc": "2.0",
  "id": "2",
  "method": "listTools"
}
```

#### 调用工具

```json
{
  "jsonrpc": "2.0",
  "id": "3",
  "method": "callTool",
  "params": {
    "name": "clean",
    "arguments": {
      "retentionDays": 30
    }
  }
}
```

#### 列出资源

```json
{
  "jsonrpc": "2.0",
  "id": "4",
  "method": "listResources"
}
```

#### 读取资源

```json
{
  "jsonrpc": "2.0",
  "id": "5",
  "method": "readResource",
  "params": {
    "uri": "file://status.json"
  }
}
```

### 测试脚本

项目包含以下测试脚本：

- `test-mcp-client.py` - 基本功能测试
- `test-mcp-extended.py` - 扩展功能测试

运行测试：

```bash
python test-mcp-client.py
python test-mcp-extended.py
```

## 🛠️ MCP Server 优化说明

本次优化主要针对服务模式下的MCP Server（大模型上下文协议）功能进行了以下改进：

### 功能增强

#### 新增工具

- **setConfig**: 允许AI助手动态修改服务配置
- **getPerformance**: 提供服务性能统计信息，包括内存使用、线程数、请求统计等
- **systemClean**: 执行系统垃圾清理功能，包括临时文件、日志文件、浏览器缓存等

#### 扩展现有工具

- **clean**: 添加了accountIds和chatRoomIds参数，支持指定清理特定账户和聊天室
- **getStatus**: 增加了性能统计和下次清理时间信息
- **getConfig**: 提供更完整的配置信息展示

#### 新增资源

- **file://performance.json**: 提供详细的性能统计信息

#### 智能清理功能

- **精确清理**: 支持按账户和聊天室进行精确清理
- **包含/排除模式**: 可以指定要清理的账户和聊天室，或排除特定项目
- **文件锁定检测**: 自动检测并跳过被其他进程锁定的文件
- **权限检查**: 检查文件访问权限，避免因权限不足导致的错误

### 架构优化

#### 代码组织

- 将MCP数据模型移到独立的`McpModels.cs`文件中，提高代码可维护性
- 简化了MCP Server实现，移除了复杂的并发控制和速率限制

#### 依赖管理

- 移除了对System.Threading.RateLimiting的依赖，减少外部依赖
- 简化了请求处理流程，提高稳定性和可维护性

### 性能改进

#### 请求处理

- 简化了请求处理逻辑，直接处理HTTP请求而不需要队列机制
- 移除了复杂的并发控制，降低了系统复杂性
- 添加了详细的性能统计和监控信息

#### 资源管理

- 优化了资源读取逻辑
- 改进了内存使用效率
- 添加了日志文件轮转功能，自动压缩旧日志以节省磁盘空间

#### 文件处理

- 增强了文件访问权限检查
- 添加了文件锁定检测，避免删除被其他进程使用的文件
- 改进了错误处理机制，提供更详细的错误信息

### 可维护性提升

#### 错误处理

- 增强了错误处理机制，提供更详细的错误信息
- 改进了日志记录，包含更多调试信息
- 添加了全局异常处理，防止应用程序意外崩溃

#### 代码质量

- 修复了类型不匹配的问题
- 解决了潜在的空引用问题
- 移除了未使用的代码和字段
- 添加了更完善的单元测试和集成测试

#### 配置管理

- 改进了配置验证逻辑，防止无效配置
- 添加了配置冲突检测（包含列表和排除列表不能同时使用）
- 增强了配置默认值处理

### 测试完善

#### 测试脚本

- 创建了专门的测试脚本`test-mcp-optimized.py`用于验证优化后的功能
- 提供了并发请求测试功能
- 包含了所有新增功能的测试用例

#### 单元测试

- 添加了配置管理的单元测试
- 增加了MCP Server功能的单元测试
- 完善了系统清理功能的测试覆盖

#### 集成测试

- 添加了MCP Server的集成测试
- 验证了配置加载和保存功能
- 测试了性能监控和统计功能

### 部署和使用

优化后的MCP Server已完全集成到Windows服务模式中，无需额外配置即可使用。默认监听端口33287，可通过配置文件进行自定义。

## 👨‍💻 开发者指南

### 先决条件

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### 构建项目

```bash
# 构建整个解决方案
dotnet build

# 发布Windows CLI版本
dotnet publish src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true

# 发布Windows GUI版本
dotnet publish src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true

# 发布Windows Service版本
dotnet publish src/WeChatCleaner.ServiceHost/WeChatCleaner.ServiceHost.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

### 运行测试

```bash
dotnet test
```

## 🧪 测试资源

项目根目录下的`test-assets`目录包含了项目开发过程中使用的各种测试文件和过时的测试项目，仅供开发和测试参考。

### 目录结构

- `Program.cs` - 简单MCP Server测试程序的入口点
- `SimpleMcpServer.cs` - 简单MCP Server实现（过时版本）
- `test-config.cs` - 配置文件测试程序
- `test-mcp-client.py` - MCP Server基本功能测试脚本
- `test-mcp-extended.py` - MCP Server扩展功能测试脚本
- `test-mcp-optimized.py` - 优化后MCP Server功能测试脚本
- `TestConfig.csproj` - 配置测试项目的项目文件
- `TestMcpServer.csproj` - MCP Server测试项目的项目文件
- `TestMcpServer_New.csproj` - MCP Server新测试项目的项目文件
- `test-cli/` - 命令行界面测试项目

### 使用

如果需要测试MCP Server功能，请使用`test-mcp-optimized.py`脚本，它提供了最完整的测试功能。

## 📄 许可证

本项目采用 MIT 许可证 - 查看 [LICENSE](LICENSE) 文件了解详细信息。

Copyright (c) 2025 WeChatCleaner Team

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
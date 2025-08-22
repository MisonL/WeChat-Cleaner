# 测试资源目录

这个目录包含了项目开发过程中使用的各种测试文件和过时的测试项目。

## 目录结构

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

## 说明

这些文件仅供开发和测试参考，不是项目的主要组成部分。主要的MCP Server实现在`src/WeChatCleaner.ServiceHost/McpServer.cs`中。

## 使用

如果需要测试MCP Server功能，请使用`test-mcp-optimized.py`脚本，它提供了最完整的测试功能。
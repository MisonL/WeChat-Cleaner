using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WeChatCleaner.Contracts.Services;
using WeChatCleaner.Contracts.Models;
using System.Text.Json;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;

namespace WeChatCleaner.ServiceHost
{
    /// <summary>
    /// MCP Server 用于提供AI助手与服务的交互能力
    /// </summary>
    public class McpServer : IHostedService
    {
        private readonly ILogger<McpServer> _logger;
        private readonly ICleanerService _cleanerService;
        private readonly IConfigurationService _configurationService;
        private readonly ISystemCleanerService _systemCleanerService;
        private HttpListener? _httpListener;
        private Task? _listenerTask;
        private CancellationTokenSource? _cancellationTokenSource;
        private long _totalRequests = 0;
        private long _successfulRequests = 0;
        private long _failedRequests = 0;
        private readonly object _statsLock = new object(); // 用于保护统计计数器的锁
        private DateTime _lastRequestTime = DateTime.UtcNow;
        private readonly Dictionary<string, long> _methodCallCount = new Dictionary<string, long>();
        private readonly Dictionary<string, double> _methodAvgResponseTime = new Dictionary<string, double>();

        public McpServer(
            ILogger<McpServer> logger,
            ICleanerService cleanerService,
            IConfigurationService configurationService,
            ISystemCleanerService systemCleanerService)
        {
            _logger = logger;
            _cleanerService = cleanerService;
            _configurationService = configurationService;
            _systemCleanerService = systemCleanerService;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("正在启动MCP Server...");

            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            
            try
            {
                // 获取配置
                var config = await _configurationService.LoadConfigurationAsync();
                
                // 检查MCP Server是否启用
                if (!config.McpServer.Enabled)
                {
                    _logger.LogInformation("MCP Server已禁用，跳过启动");
                    return;
                }
                
                // 获取端口配置，如果配置无效则使用默认端口
                var port = config.McpServer.Port > 0 && config.McpServer.Port < 65536 ? config.McpServer.Port : 33287;
                
                // 初始化HTTP监听器，支持本地和网络访问
                _httpListener = new HttpListener();
                _httpListener.Prefixes.Add($"http://localhost:{port}/mcp/");
                _httpListener.Prefixes.Add($"http://127.0.0.1:{port}/mcp/");
                _httpListener.Prefixes.Add($"http://+:{port}/mcp/");
                
                _logger.LogInformation("正在启动HTTP监听器...");
                _httpListener.Start();
                _logger.LogInformation("MCP Server已启动，监听地址: http://localhost:{McpPort}/mcp/", port);
                
                // 启动监听任务
                _listenerTask = Task.Run(async () => await ListenForRequestsAsync(_cancellationTokenSource.Token), _cancellationTokenSource.Token);
                _logger.LogInformation("HTTP监听任务已启动");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "启动MCP Server时发生错误");
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("正在停止MCP Server... 总请求数: {TotalRequests}, 成功: {SuccessfulRequests}, 失败: {FailedRequests}", 
                _totalRequests, _successfulRequests, _failedRequests);

            _cancellationTokenSource?.Cancel();
            
            _httpListener?.Stop();
            _httpListener?.Close();

            return Task.CompletedTask;
        }

        private async Task ListenForRequestsAsync(CancellationToken cancellationToken)
        {
            if (_httpListener == null) return;

            try
            {
                while (!cancellationToken.IsCancellationRequested && _httpListener.IsListening)
                {
                    var context = await _httpListener.GetContextAsync();
                    // 直接处理请求而不是添加到队列
                    _ = Task.Run(async () =>
                    {
                        var requestStartTime = DateTime.UtcNow;
                        try
                        {
                            await HandleRequestAsync(context, cancellationToken);
                            var requestDuration = (DateTime.UtcNow - requestStartTime).TotalMilliseconds;
                            
                            lock (_statsLock)
                            {
                                _successfulRequests++;
                                _lastRequestTime = DateTime.UtcNow;
                                
                                // 更新方法调用统计
                                // 这里会在HandleRequestAsync中更新_methodCallCount和_methodAvgResponseTime
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "处理MCP请求时发生错误");
                            lock (_statsLock)
                            {
                                _failedRequests++;
                                _lastRequestTime = DateTime.UtcNow;
                            }
                        }
                    }, cancellationToken);
                    lock (_statsLock)
                    {
                        _totalRequests++;
                    }
                }
            }
            catch (HttpListenerException ex) when (ex.ErrorCode == 995) // 操作被取消
            {
                _logger.LogInformation("MCP Server监听已取消");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MCP Server监听时发生错误");
            }
        }

        private async Task HandleRequestAsync(HttpListenerContext context, CancellationToken cancellationToken)
        {
            var request = context.Request;
            var response = context.Response;
            var startTime = DateTime.UtcNow;
            string methodName = "unknown";

            try
            {
                _logger.LogDebug("收到MCP请求: {Method} {Url} 来自 {RemoteEndPoint}", 
                    request.HttpMethod, request.Url, request.RemoteEndPoint);

                // 读取请求体
                string requestBody;
                using (var reader = new StreamReader(request.InputStream, Encoding.UTF8))
                {
                    requestBody = await reader.ReadToEndAsync();
                }

                // 解析JSON-RPC请求
                var rpcRequest = JsonSerializer.Deserialize<JsonRpcRequest>(requestBody);
                
                if (rpcRequest == null)
                {
                    await SendErrorResponseAsync(response, null, -32700, "解析请求失败", cancellationToken);
                    return;
                }

                methodName = rpcRequest.Method;
                
                // 记录方法调用开始
                lock (_statsLock)
                {
                    if (!_methodCallCount.ContainsKey(methodName))
                    {
                        _methodCallCount[methodName] = 0;
                        _methodAvgResponseTime[methodName] = 0.0;
                    }
                }

                // 处理不同的MCP方法
                object? result = null;
                JsonRpcError? error = null;

                try
                {
                    switch (rpcRequest.Method)
                    {
                        case "initialize":
                            result = await HandleInitializeAsync(rpcRequest.Params?.Deserialize<InitializeParams>());
                            break;
                        case "ping":
                            result = new { status = "ok", timestamp = DateTime.UtcNow };
                            break;
                        case "listTools":
                            result = await HandleListToolsAsync();
                            break;
                        case "callTool":
                            var toolCallParams = rpcRequest.Params?.Deserialize<CallToolParams>();
                            result = await HandleCallToolAsync(toolCallParams);
                            break;
                        case "listResources":
                            result = await HandleListResourcesAsync();
                            break;
                        case "readResource":
                            var readResourceParams = rpcRequest.Params?.Deserialize<ReadResourceParams>();
                            result = await HandleReadResourceAsync(readResourceParams);
                            break;
                        case "setConfig":
                            var setConfigParams = rpcRequest.Params?.Deserialize<SetConfigParams>();
                            result = await HandleSetConfigToolAsync(setConfigParams);
                            break;
                        case "getPerformance":
                            result = await HandleGetPerformanceToolAsync();
                            break;
                        default:
                            error = new JsonRpcError { Code = -32601, Message = "方法未找到" };
                            break;
                    }
                }
                catch (ArgumentException ex)
                {
                    _logger.LogWarning(ex, "处理MCP方法 {Method} 时发生参数错误", rpcRequest.Method);
                    error = new JsonRpcError { Code = -32602, Message = "参数错误", Data = ex.Message };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "处理MCP方法 {Method} 时发生错误", rpcRequest.Method);
                    error = new JsonRpcError { Code = -32603, Message = "内部错误", Data = ex.Message };
                }

                // 发送响应
                if (error != null)
                {
                    await SendErrorResponseAsync(response, rpcRequest.Id, error.Code, error.Message, cancellationToken, error.Data);
                }
                else
                {
                    await SendSuccessResponseAsync(response, rpcRequest.Id, result, cancellationToken);
                }
                
                var duration = DateTime.UtcNow - startTime;
                _logger.LogDebug("MCP请求处理完成: {Method} 耗时 {Duration}ms", rpcRequest.Method, duration.TotalMilliseconds);
                
                // 更新性能统计
                UpdateMethodPerformanceStats(methodName, duration.TotalMilliseconds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理MCP请求时发生错误");
                await SendErrorResponseAsync(response, null, -32603, "内部服务器错误", cancellationToken, ex.Message);
            }
            finally
            {
                response.Close();
            }
        }

        private async Task<InitializeResult> HandleInitializeAsync(InitializeParams? parameters)
        {
            _logger.LogInformation("处理initialize请求");

            return new InitializeResult
            {
                ProtocolVersion = "2024-08-08",
                Capabilities = new ServerCapabilities
                {
                    Tools = new ToolsCapability(),
                    Resources = new ResourcesCapability()
                },
                ServerInfo = new Implementation
                {
                    Name = "WeChatCleaner MCP Server",
                    Version = "1.0.0"
                }
            };
        }

        private async Task<ToolList> HandleListToolsAsync()
        {
            _logger.LogInformation("处理listTools请求");

            var tools = new List<Tool>
            {
                new Tool
                {
                    Name = "clean",
                    Description = "执行微信聊天数据清理",
                    InputSchema = new ToolInput
                    {
                        Type = "object",
                        Properties = new Dictionary<string, object>
                        {
                            ["retentionDays"] = new { type = "integer", description = "保留天数", minimum = 1, maximum = 365 },
                            ["accountIds"] = new { type = "array", items = new { type = "string" }, description = "指定要清理的账户ID列表" },
                            ["chatRoomIds"] = new { type = "array", items = new { type = "string" }, description = "指定要清理的聊天室ID列表" }
                        }
                    }
                },
                new Tool
                {
                    Name = "getStatus",
                    Description = "获取服务状态信息",
                    InputSchema = new ToolInput
                    {
                        Type = "object"
                    }
                },
                new Tool
                {
                    Name = "getConfig",
                    Description = "获取当前配置信息",
                    InputSchema = new ToolInput
                    {
                        Type = "object"
                    }
                },
                new Tool
                {
                    Name = "setConfig",
                    Description = "设置配置信息",
                    InputSchema = new ToolInput
                    {
                        Type = "object",
                        Properties = new Dictionary<string, object>
                        {
                            ["weChatDataPath"] = new { type = "string", description = "微信数据路径" },
                            ["retentionDays"] = new { type = "integer", description = "保留天数", minimum = 1, maximum = 365 },
                            ["maxConcurrentFiles"] = new { type = "integer", description = "最大并发文件数", minimum = 1, maximum = 20 },
                            ["autoCleanupEnabled"] = new { type = "boolean", description = "是否启用自动清理" },
                            ["cleanupTime"] = new { type = "string", description = "清理时间 (HH:mm:ss格式)" },
                            ["systemCleanupEnabled"] = new { type = "boolean", description = "是否启用系统垃圾清理" }
                        }
                    }
                },
                new Tool
                {
                    Name = "getPerformance",
                    Description = "获取服务性能信息",
                    InputSchema = new ToolInput
                    {
                        Type = "object"
                    }
                },
                new Tool
                {
                    Name = "systemClean",
                    Description = "执行系统垃圾清理",
                    InputSchema = new ToolInput
                    {
                        Type = "object",
                        Properties = new Dictionary<string, object>
                        {
                            ["cleanTempFiles"] = new { type = "boolean", description = "清理临时文件" },
                            ["cleanLogFiles"] = new { type = "boolean", description = "清理日志文件" },
                            ["cleanSystemJunk"] = new { type = "boolean", description = "清理系统垃圾文件" },
                            ["cleanUserTemp"] = new { type = "boolean", description = "清理用户临时文件" },
                            ["cleanBrowserCache"] = new { type = "boolean", description = "清理浏览器缓存" },
                            ["cleanRecentFiles"] = new { type = "boolean", description = "清理访问记录" }
                        }
                    }
                }
            };

            return new ToolList { Tools = tools };
        }

        private async Task<object?> HandleCallToolAsync(CallToolParams? parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentException("工具调用参数不能为空");
            }

            _logger.LogInformation("处理callTool请求: {ToolName}", parameters.Name);

            try
            {
                switch (parameters.Name)
                {
                    case "clean":
                        return await HandleCleanToolAsync(parameters.Arguments?.Deserialize<CleanArguments>());
                    case "getStatus":
                        return await HandleGetStatusToolAsync();
                    case "getConfig":
                        return await HandleGetConfigToolAsync();
                    case "setConfig":
                        return await HandleSetConfigToolAsync(parameters.Arguments?.Deserialize<SetConfigParams>());
                    case "getPerformance":
                        return await HandleGetPerformanceToolAsync();
                    case "systemClean":
                        return await HandleSystemCleanToolAsync(parameters.Arguments?.Deserialize<SystemCleanArguments>());
                    default:
                        throw new ArgumentException($"未知的工具: {parameters.Name}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "执行工具 {ToolName} 时发生错误", parameters.Name);
                throw;
            }
        }

        private async Task<ToolResult> HandleCleanToolAsync(CleanArguments? arguments)
        {
            _logger.LogInformation("执行清理工具");

            // 获取配置
            var config = await _configurationService.LoadConfigurationAsync();
            
            // 如果提供了保留天数参数，使用该参数
            if (arguments?.RetentionDays.HasValue == true)
            {
                config.RetentionDays = arguments.RetentionDays.Value;
            }

            // 如果提供了账户ID列表，直接使用该列表作为清理目标
            if (arguments?.AccountIds != null)
            {
                // 保存要清理的账户ID列表
                config.IncludedAccountIds = arguments.AccountIds.ToList();
                // 清空排除列表，因为我们现在使用包含列表
                config.ExcludedAccountIds.Clear();
            }
            // 如果没有提供账户ID列表，但配置中已有包含列表，则保留它
            // 否则清空包含列表以使用排除列表逻辑

            // 如果提供了聊天室ID列表，直接使用该列表作为清理目标
            if (arguments?.ChatRoomIds != null)
            {
                // 保存要清理的聊天室ID列表
                config.IncludedChatRoomIds = arguments.ChatRoomIds.ToList();
                // 清空排除列表，因为我们现在使用包含列表
                config.ExcludedChatRoomIds.Clear();
            }
            // 如果没有提供聊天室ID列表，但配置中已有包含列表，则保留它
            // 否则清空包含列表以使用排除列表逻辑

            // 执行清理
            var progress = new Progress<CleanerStatus>(status =>
            {
                _logger.LogInformation("清理进度: {ProgressPercentage:F2}% - {CurrentOperation}",
                    status.ProgressPercentage, status.CurrentOperation);
            });

            using var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromHours(2)); // 设置2小时超时
            var result = await _cleanerService.ExecuteCleanupAsync(config, progress, cancellationTokenSource.Token);

            var output = $"清理任务已完成\n处理账户数: {result.ProcessedAccounts}/{result.TotalAccounts}\n删除文件数: {result.CleanedFilesCount}\n释放空间: {FormatBytes(result.CleanedSizeBytes)}";

            return new ToolResult
            {
                Content = new List<ToolResultContent>
                {
                    new TextContent { Type = "text", Text = output }
                },
                IsError = result.IsRunning // 如果任务未完成，标记为错误
            };
        }

        private async Task<ToolResult> HandleSystemCleanToolAsync(SystemCleanArguments? arguments)
        {
            _logger.LogInformation("执行系统清理工具");

            // 获取配置
            var config = await _configurationService.LoadConfigurationAsync();
            
            // 如果提供了参数，更新系统清理选项
            if (arguments != null)
            {
                if (arguments.CleanTempFiles.HasValue)
                    config.SystemCleanupOptions.CleanTempFiles = arguments.CleanTempFiles.Value;
                if (arguments.CleanLogFiles.HasValue)
                    config.SystemCleanupOptions.CleanLogFiles = arguments.CleanLogFiles.Value;
                if (arguments.CleanSystemJunk.HasValue)
                    config.SystemCleanupOptions.CleanSystemJunk = arguments.CleanSystemJunk.Value;
                if (arguments.CleanUserTemp.HasValue)
                    config.SystemCleanupOptions.CleanUserTemp = arguments.CleanUserTemp.Value;
                if (arguments.CleanBrowserCache.HasValue)
                    config.SystemCleanupOptions.CleanBrowserCache = arguments.CleanBrowserCache.Value;
                if (arguments.CleanRecentFiles.HasValue)
                    config.SystemCleanupOptions.CleanRecentFiles = arguments.CleanRecentFiles.Value;
            }

            // 执行系统清理
            var progress = new Progress<WeChatCleaner.Contracts.Services.SystemCleanProgress>(status =>
            {
                _logger.LogInformation("系统清理进度: {ProgressPercentage:F2}% - {CurrentOperation}",
                    status.ProgressPercentage, status.CurrentOperation);
            });

            using var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromHours(1)); // 设置1小时超时
            var result = await _systemCleanerService.ExecuteSystemCleanupAsync(
                config.SystemCleanupOptions, progress, cancellationTokenSource.Token);

            var output = $"系统清理任务已完成\n删除文件数: {result.CleanedFilesCount}\n释放空间: {FormatBytes(result.CleanedSizeBytes)}";

            return new ToolResult
            {
                Content = new List<ToolResultContent>
                {
                    new TextContent { Type = "text", Text = output }
                },
                IsError = false
            };
        }

        private async Task<ToolResult> HandleGetStatusToolAsync()
        {
            _logger.LogInformation("获取服务状态");

            // 获取配置
            var config = await _configurationService.LoadConfigurationAsync();

            // 计算下次清理时间
            var now = DateTime.Now;
            var cleanupTime = config.CleanupTime;
            var nextCleanup = new DateTime(now.Year, now.Month, now.Day, 
                cleanupTime.Hours, cleanupTime.Minutes, cleanupTime.Seconds);
            
            if (nextCleanup <= now)
            {
                nextCleanup = nextCleanup.AddDays(1);
            }

            var statusInfo = new
            {
                service = "WeChatCleaner Service",
                version = "1.0.0",
                autoCleanupEnabled = config.AutoCleanupEnabled,
                cleanupTime = config.CleanupTime.ToString(@"hh\:mm\:ss"),
                retentionDays = config.RetentionDays,
                status = "running",
                nextCleanupTime = nextCleanup.ToString("yyyy-MM-dd HH:mm:ss"),
                performance = new
                {
                    totalRequests = _totalRequests,
                    successfulRequests = _successfulRequests,
                    failedRequests = _failedRequests,
                    uptime = DateTime.UtcNow - Process.GetCurrentProcess().StartTime.ToUniversalTime()
                }
            };

            return new ToolResult
            {
                Content = new List<ToolResultContent>
                {
                    new TextContent { Type = "text", Text = JsonSerializer.Serialize(statusInfo, new JsonSerializerOptions { WriteIndented = true }) }
                }
            };
        }

        private async Task<ToolResult> HandleGetConfigToolAsync()
        {
            _logger.LogInformation("获取配置信息");

            // 获取配置
            var config = await _configurationService.LoadConfigurationAsync();

            var configInfo = new
            {
                weChatDataPath = config.WeChatDataPath,
                retentionDays = config.RetentionDays,
                maxConcurrentFiles = config.MaxConcurrentFiles,
                autoCleanupEnabled = config.AutoCleanupEnabled,
                cleanupTime = config.CleanupTime.ToString(@"hh\:mm\:ss"),
                systemCleanupEnabled = config.SystemCleanupEnabled,
                maxLogSizeInMB = config.MaxLogSizeInMB,
                excludedAccountIds = config.ExcludedAccountIds,
                excludedChatRoomIds = config.ExcludedChatRoomIds,
                mcpServer = new
                {
                    enabled = config.McpServer.Enabled,
                    port = config.McpServer.Port
                }
            };

            return new ToolResult
            {
                Content = new List<ToolResultContent>
                {
                    new TextContent { Type = "text", Text = JsonSerializer.Serialize(configInfo, new JsonSerializerOptions { WriteIndented = true }) }
                }
            };
        }

        private async Task<ToolResult> HandleSetConfigToolAsync(SetConfigParams? parameters)
        {
            _logger.LogInformation("设置配置信息");

            if (parameters == null)
            {
                throw new ArgumentException("配置参数不能为空");
            }

            // 获取当前配置
            var config = await _configurationService.LoadConfigurationAsync();

            // 更新配置
            if (!string.IsNullOrEmpty(parameters.WeChatDataPath))
                config.WeChatDataPath = parameters.WeChatDataPath;
                
            if (parameters.RetentionDays.HasValue)
                config.RetentionDays = parameters.RetentionDays.Value;
                
            if (parameters.MaxConcurrentFiles.HasValue)
                config.MaxConcurrentFiles = parameters.MaxConcurrentFiles.Value;
                
            if (parameters.AutoCleanupEnabled.HasValue)
                config.AutoCleanupEnabled = parameters.AutoCleanupEnabled.Value;
                
            if (!string.IsNullOrEmpty(parameters.CleanupTime))
            {
                if (TimeSpan.TryParse(parameters.CleanupTime, out var cleanupTime))
                    config.CleanupTime = cleanupTime;
                else
                    throw new ArgumentException("清理时间格式无效");
            }
                
            if (parameters.SystemCleanupEnabled.HasValue)
                config.SystemCleanupEnabled = parameters.SystemCleanupEnabled.Value;

            // 保存配置
            await _configurationService.SaveConfigurationAsync(config);

            var output = "配置已成功更新";

            return new ToolResult
            {
                Content = new List<ToolResultContent>
                {
                    new TextContent { Type = "text", Text = output }
                }
            };
        }

        private async Task<ToolResult> HandleGetPerformanceToolAsync()
        {
            _logger.LogInformation("获取性能信息");

            var process = Process.GetCurrentProcess();
            
            // 获取MCP Server统计信息
            long totalRequests, successfulRequests, failedRequests;
            DateTime lastRequestTime;
            Dictionary<string, long> methodCallCount;
            Dictionary<string, double> methodAvgResponseTime;
            
            lock (_statsLock)
            {
                totalRequests = _totalRequests;
                successfulRequests = _successfulRequests;
                failedRequests = _failedRequests;
                lastRequestTime = _lastRequestTime;
                methodCallCount = new Dictionary<string, long>(_methodCallCount);
                methodAvgResponseTime = new Dictionary<string, double>(_methodAvgResponseTime);
            }
            
            var performanceInfo = new
            {
                processId = process.Id,
                workingSet = FormatBytes(process.WorkingSet64),
                peakWorkingSet = FormatBytes(process.PeakWorkingSet64),
                privateMemory = FormatBytes(process.PrivateMemorySize64),
                threads = process.Threads.Count,
                handles = process.HandleCount,
                startTime = process.StartTime.ToString("yyyy-MM-dd HH:mm:ss"),
                uptime = DateTime.Now - process.StartTime,
                mcpServer = new
                {
                    totalRequests = totalRequests,
                    successfulRequests = successfulRequests,
                    failedRequests = failedRequests,
                    lastRequestTime = lastRequestTime.ToString("yyyy-MM-dd HH:mm:ss"),
                    successRate = totalRequests > 0 ? (double)successfulRequests / totalRequests * 100 : 0,
                    methodStats = methodCallCount.Select(kvp => new
                    {
                        method = kvp.Key,
                        callCount = kvp.Value,
                        avgResponseTimeMs = methodAvgResponseTime.ContainsKey(kvp.Key) ? methodAvgResponseTime[kvp.Key] : 0.0
                    }).ToList()
                }
            };

            return new ToolResult
            {
                Content = new List<ToolResultContent>
                {
                    new TextContent { Type = "text", Text = JsonSerializer.Serialize(performanceInfo, new JsonSerializerOptions { WriteIndented = true }) }
                }
            };
        }

        private async Task<ResourceList> HandleListResourcesAsync()
        {
            _logger.LogInformation("处理listResources请求");

            var resources = new List<Resource>
            {
                new Resource
                {
                    Uri = "file://config.json",
                    Name = "配置文件",
                    Description = "当前服务配置信息",
                    MimeType = "application/json"
                },
                new Resource
                {
                    Uri = "file://status.json",
                    Name = "服务状态",
                    Description = "当前服务运行状态",
                    MimeType = "application/json"
                },
                new Resource
                {
                    Uri = "file://logs/latest.log",
                    Name = "最新日志",
                    Description = "服务最新日志内容",
                    MimeType = "text/plain"
                },
                new Resource
                {
                    Uri = "file://performance.json",
                    Name = "性能信息",
                    Description = "服务性能统计信息",
                    MimeType = "application/json"
                }
            };

            return new ResourceList { Resources = resources };
        }

        private async Task<ResourceContent> HandleReadResourceAsync(ReadResourceParams? parameters)
        {
            if (parameters == null || string.IsNullOrEmpty(parameters.Uri))
            {
                throw new ArgumentException("资源URI不能为空");
            }

            _logger.LogInformation("读取资源: {Uri}", parameters.Uri);

            try
            {
                switch (parameters.Uri)
                {
                    case "file://config.json":
                        var config = await _configurationService.LoadConfigurationAsync();
                        return new ResourceContent
                        {
                            Uri = parameters.Uri,
                            MimeType = "application/json",
                            Text = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true })
                        };

                    case "file://status.json":
                        var statusConfig = await _configurationService.LoadConfigurationAsync();
                        var now = DateTime.Now;
                        var cleanupTime = statusConfig.CleanupTime;
                        var nextCleanup = new DateTime(now.Year, now.Month, now.Day, 
                            cleanupTime.Hours, cleanupTime.Minutes, cleanupTime.Seconds);
                        
                        if (nextCleanup <= now)
                        {
                            nextCleanup = nextCleanup.AddDays(1);
                        }
                        
                        var statusInfo = new
                        {
                            service = "WeChatCleaner Service",
                            version = "1.0.0",
                            autoCleanupEnabled = statusConfig.AutoCleanupEnabled,
                            cleanupTime = statusConfig.CleanupTime.ToString(@"hh\:mm\:ss"),
                            retentionDays = statusConfig.RetentionDays,
                            status = "running",
                            nextCleanupTime = nextCleanup.ToString("yyyy-MM-dd HH:mm:ss"),
                            performance = new
                            {
                                totalRequests = _totalRequests,
                                successfulRequests = _successfulRequests,
                                failedRequests = _failedRequests
                            }
                        };
                        return new ResourceContent
                        {
                            Uri = parameters.Uri,
                            MimeType = "application/json",
                            Text = JsonSerializer.Serialize(statusInfo, new JsonSerializerOptions { WriteIndented = true })
                        };

                    case "file://logs/latest.log":
                        var logDirectory = Path.Combine(AppContext.BaseDirectory, "logs");
                        var latestLog = Directory.GetFiles(logDirectory, "*.log")
                            .OrderByDescending(f => new FileInfo(f).CreationTime)
                            .FirstOrDefault();

                        if (latestLog != null && File.Exists(latestLog))
                        {
                            var logContent = await File.ReadAllTextAsync(latestLog);
                            return new ResourceContent
                            {
                                Uri = parameters.Uri,
                                MimeType = "text/plain",
                                Text = logContent
                            };
                        }
                        else
                        {
                            return new ResourceContent
                            {
                                Uri = parameters.Uri,
                                MimeType = "text/plain",
                                Text = "暂无日志文件"
                            };
                        }
                        
                    case "file://performance.json":
                        var process = Process.GetCurrentProcess();
                        var performanceInfo = new
                        {
                            processId = process.Id,
                            workingSet = FormatBytes(process.WorkingSet64),
                            peakWorkingSet = FormatBytes(process.PeakWorkingSet64),
                            privateMemory = FormatBytes(process.PrivateMemorySize64),
                            threads = process.Threads.Count,
                            handles = process.HandleCount,
                            startTime = process.StartTime.ToString("yyyy-MM-dd HH:mm:ss"),
                            uptime = DateTime.Now - process.StartTime,
                            mcpServer = new
                            {
                                totalRequests = _totalRequests,
                                successfulRequests = _successfulRequests,
                                failedRequests = _failedRequests
                            }
                        };
                        return new ResourceContent
                        {
                            Uri = parameters.Uri,
                            MimeType = "application/json",
                            Text = JsonSerializer.Serialize(performanceInfo, new JsonSerializerOptions { WriteIndented = true })
                        };

                    default:
                        throw new ArgumentException($"未知的资源: {parameters.Uri}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "读取资源 {Uri} 时发生错误", parameters.Uri);
                throw;
            }
        }

        private async Task SendSuccessResponseAsync(HttpListenerResponse response, string? id, object? result, CancellationToken cancellationToken)
        {
            var rpcResponse = new JsonRpcResponse
            {
                JsonRpc = "2.0",
                Id = id,
                Result = result
            };

            var jsonResponse = JsonSerializer.Serialize(rpcResponse, new JsonSerializerOptions { WriteIndented = true });
            var buffer = Encoding.UTF8.GetBytes(jsonResponse);

            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.StatusCode = 200;

            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length, cancellationToken);
        }

        private async Task SendErrorResponseAsync(
            HttpListenerResponse response, 
            string? id, 
            int code, 
            string message, 
            CancellationToken cancellationToken,
            object? data = null)
        {
            var rpcResponse = new JsonRpcResponse
            {
                JsonRpc = "2.0",
                Id = id,
                Error = new JsonRpcError
                {
                    Code = code,
                    Message = message,
                    Data = data
                }
            };

            var jsonResponse = JsonSerializer.Serialize(rpcResponse, new JsonSerializerOptions { WriteIndented = true });
            var buffer = Encoding.UTF8.GetBytes(jsonResponse);

            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.StatusCode = code switch
            {
                -32601 => 404, // 方法未找到
                -32602 => 400, // 参数错误
                -32700 => 400, // 解析错误
                _ => 500        // 其他错误
            };

            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length, cancellationToken);
        }

        private string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int counter = 0;
            decimal number = bytes;
            while (Math.Round(number / 1024) >= 1)
            {
                number = number / 1024;
                counter++;
            }
            return $"{number:n1} {suffixes[counter]}";
        }
        
        /// <summary>
        /// 更新方法性能统计信息
        /// </summary>
        /// <param name="methodName">方法名称</param>
        /// <param name="responseTimeMs">响应时间（毫秒）</param>
        private void UpdateMethodPerformanceStats(string methodName, double responseTimeMs)
        {
            lock (_statsLock)
            {
                _methodCallCount[methodName]++;
                var currentCount = _methodCallCount[methodName];
                var currentAvg = _methodAvgResponseTime[methodName];
                
                // 计算新的平均响应时间
                _methodAvgResponseTime[methodName] = ((currentAvg * (currentCount - 1)) + responseTimeMs) / currentCount;
            }
        }
    }
}
using System.Net;
using System.Text.Json;

// 简化的MCP Server实现
public class SimpleMcpServer
{
    private HttpListener? _httpListener;
    private bool _isRunning = false;

    public async Task StartAsync()
    {
        _httpListener = new HttpListener();
        _httpListener.Prefixes.Add("http://localhost:33287/mcp/");
        
        try
        {
            _httpListener.Start();
            _isRunning = true;
            Console.WriteLine("MCP Server已启动，监听地址: http://localhost:33287/mcp/");
            
            while (_isRunning)
            {
                var context = await _httpListener.GetContextAsync();
                _ = Task.Run(async () => await HandleRequestAsync(context));
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"启动MCP Server时发生错误: {ex.Message}");
        }
    }

    public void Stop()
    {
        _isRunning = false;
        _httpListener?.Stop();
        _httpListener?.Close();
        Console.WriteLine("MCP Server已停止");
    }

    private async Task HandleRequestAsync(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;
        
        try
        {
            Console.WriteLine($"收到请求: {request.HttpMethod} {request.Url}");
            
            // 读取请求体
            string requestBody;
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
            {
                requestBody = await reader.ReadToEndAsync();
            }
            
            Console.WriteLine($"请求体: {requestBody}");
            
            // 解析JSON-RPC请求
            var rpcRequest = JsonSerializer.Deserialize<JsonRpcRequest>(requestBody);
            
            if (rpcRequest == null)
            {
                await SendErrorResponseAsync(response, null, -32700, "解析请求失败");
                return;
            }
            
            // 处理不同的MCP方法
            object? result = null;
            JsonRpcError? error = null;
            
            switch (rpcRequest.Method)
            {
                case "initialize":
                    result = new InitializeResult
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
                    break;
                    
                case "ping":
                    result = new { status = "ok" };
                    break;
                    
                case "listTools":
                    result = new ToolList
                    {
                        Tools = new List<Tool>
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
                                        ["retentionDays"] = new { type = "integer", description = "保留天数", minimum = 1, maximum = 365 }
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
                            }
                        }
                    };
                    break;
                    
                case "callTool":
                    var toolCallParams = JsonSerializer.Deserialize<CallToolParams>(rpcRequest.Params?.ToString());
                    if (toolCallParams != null)
                    {
                        result = await HandleCallToolAsync(toolCallParams);
                    }
                    else
                    {
                        error = new JsonRpcError { Code = -32602, Message = "无效的工具调用参数" };
                    }
                    break;
                    
                default:
                    error = new JsonRpcError { Code = -32601, Message = "方法未找到" };
                    break;
            }
            
            // 发送响应
            if (error != null)
            {
                await SendErrorResponseAsync(response, rpcRequest.Id, error.Code, error.Message);
            }
            else
            {
                await SendSuccessResponseAsync(response, rpcRequest.Id, result);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"处理请求时发生错误: {ex.Message}");
            await SendErrorResponseAsync(response, null, -32603, "内部服务器错误");
        }
        finally
        {
            response.Close();
        }
    }

    private async Task<ToolResult> HandleCallToolAsync(CallToolParams parameters)
    {
        Console.WriteLine($"调用工具: {parameters.Name}");
        
        switch (parameters.Name)
        {
            case "clean":
                // 模拟清理操作
                return new ToolResult
                {
                    Content = new List<ToolResultContent>
                    {
                        new TextContent { Type = "text", Text = "清理任务已完成\n处理账户数: 5/5\n删除文件数: 1250\n释放空间: 2.3 GB" }
                    }
                };
                
            case "getStatus":
                return new ToolResult
                {
                    Content = new List<ToolResultContent>
                    {
                        new TextContent { Type = "text", Text = "服务状态: 运行中\n版本: 1.0.0\n自动清理: 已启用\n清理时间: 02:00:00\n保留天数: 30" }
                    }
                };
                
            default:
                return new ToolResult
                {
                    Content = new List<ToolResultContent>
                    {
                        new TextContent { Type = "text", Text = $"未知工具: {parameters.Name}" }
                    },
                    IsError = true
                };
        }
    }

    private async Task SendSuccessResponseAsync(HttpListenerResponse response, string? id, object? result)
    {
        var rpcResponse = new JsonRpcResponse
        {
            JsonRpc = "2.0",
            Id = id,
            Result = result
        };

        var jsonResponse = JsonSerializer.Serialize(rpcResponse, new JsonSerializerOptions { WriteIndented = true });
        var buffer = System.Text.Encoding.UTF8.GetBytes(jsonResponse);

        response.ContentType = "application/json";
        response.ContentLength64 = buffer.Length;
        response.StatusCode = 200;

        await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
    }

    private async Task SendErrorResponseAsync(HttpListenerResponse response, string? id, int code, string message)
    {
        var rpcResponse = new JsonRpcResponse
        {
            JsonRpc = "2.0",
            Id = id,
            Error = new JsonRpcError
            {
                Code = code,
                Message = message
            }
        };

        var jsonResponse = JsonSerializer.Serialize(rpcResponse, new JsonSerializerOptions { WriteIndented = true });
        var buffer = System.Text.Encoding.UTF8.GetBytes(jsonResponse);

        response.ContentType = "application/json";
        response.ContentLength64 = buffer.Length;
        response.StatusCode = code == -32601 ? 404 : 500;

        await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
    }
}

// MCP协议相关的数据模型
public class JsonRpcRequest
{
    public string JsonRpc { get; set; } = "2.0";
    public string? Id { get; set; }
    public string Method { get; set; } = string.Empty;
    public JsonElement? Params { get; set; }
}

public class JsonRpcResponse
{
    public string JsonRpc { get; set; } = "2.0";
    public string? Id { get; set; }
    public object? Result { get; set; }
    public JsonRpcError? Error { get; set; }
}

public class JsonRpcError
{
    public int Code { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
}

// Initialize相关模型
public class InitializeParams
{
    public string ProtocolVersion { get; set; } = string.Empty;
    public ClientCapabilities Capabilities { get; set; } = new();
    public Implementation ClientInfo { get; set; } = new();
}

public class ClientCapabilities
{
    public ToolsCapability? Tools { get; set; }
    public ResourcesCapability? Resources { get; set; }
}

public class Implementation
{
    public string Name { get; set; } = string.Empty;
    public string? Version { get; set; }
}

public class InitializeResult
{
    public string ProtocolVersion { get; set; } = string.Empty;
    public ServerCapabilities Capabilities { get; set; } = new();
    public Implementation ServerInfo { get; set; } = new();
}

public class ServerCapabilities
{
    public ToolsCapability? Tools { get; set; }
    public ResourcesCapability? Resources { get; set; }
}

public class ToolsCapability
{
    public bool ListChanged { get; set; } = true;
}

public class ResourcesCapability
{
    public bool Subscribe { get; set; } = false;
    public bool ListChanged { get; set; } = true;
}

// Tool相关模型
public class ToolList
{
    public List<Tool> Tools { get; set; } = new();
}

public class Tool
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ToolInput InputSchema { get; set; } = new();
}

public class ToolInput
{
    public string Type { get; set; } = "object";
    public Dictionary<string, object> Properties { get; set; } = new();
}

public class CallToolParams
{
    public string Name { get; set; } = string.Empty;
    public JsonElement? Arguments { get; set; }
}

public class ToolResult
{
    public List<ToolResultContent> Content { get; set; } = new();
    public bool IsError { get; set; } = false;
    public List<string>? Context { get; set; }
}

public class ToolResultContent
{
    public string Type { get; set; } = string.Empty;
}

public class TextContent : ToolResultContent
{
    public string Text { get; set; } = string.Empty;
}

// Resource相关模型
public class ResourceList
{
    public List<Resource> Resources { get; set; } = new();
}

public class Resource
{
    public string Uri { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? MimeType { get; set; }
}

public class ReadResourceParams
{
    public string Uri { get; set; } = string.Empty;
}

public class ResourceContent
{
    public string Uri { get; set; } = string.Empty;
    public string? MimeType { get; set; }
    public string? Text { get; set; }
}
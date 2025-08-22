using System.Text.Json;

namespace WeChatCleaner.ServiceHost
{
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

    // 工具参数模型
    public class CleanArguments
    {
        public int? RetentionDays { get; set; }
        public List<string>? AccountIds { get; set; }
        public List<string>? ChatRoomIds { get; set; }
    }

    public class SetConfigParams
    {
        public string? WeChatDataPath { get; set; }
        public int? RetentionDays { get; set; }
        public int? MaxConcurrentFiles { get; set; }
        public bool? AutoCleanupEnabled { get; set; }
        public string? CleanupTime { get; set; }
        public bool? SystemCleanupEnabled { get; set; }
    }

    public class SystemCleanArguments
    {
        public bool? CleanTempFiles { get; set; }
        public bool? CleanLogFiles { get; set; }
        public bool? CleanSystemJunk { get; set; }
        public bool? CleanUserTemp { get; set; }
        public bool? CleanBrowserCache { get; set; }
        public bool? CleanRecentFiles { get; set; }
    }

    public class SystemCleanProgress
    {
        public string CurrentOperation { get; set; } = string.Empty;
        public double ProgressPercentage { get; set; }
    }
}
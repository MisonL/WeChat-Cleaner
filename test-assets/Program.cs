using System.Text.Json;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("启动MCP Server测试...");
        
        var server = new SimpleMcpServer();
        
        // 启动服务器
        _ = server.StartAsync();
        
        Console.WriteLine("按任意键停止服务器...");
        Console.ReadKey();
        
        server.Stop();
        
        Console.WriteLine("服务器已停止，按任意键退出...");
        Console.ReadKey();
    }
}
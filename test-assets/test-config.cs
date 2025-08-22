using System.Text.Json;
using WeChatCleaner.Contracts.Models;

try
{
    Console.WriteLine("正在读取配置文件...");
    var json = File.ReadAllText("cleaner_config.json");
    Console.WriteLine($"配置文件内容: {json}");
    
    var config = JsonSerializer.Deserialize<CleanerConfiguration>(json);
    Console.WriteLine($"配置反序列化成功: {config?.WeChatDataPath}");
    Console.WriteLine($"保留天数: {config?.RetentionDays}");
    Console.WriteLine($"自动清理: {config?.AutoCleanupEnabled}");
}
catch (Exception ex)
{
    Console.WriteLine($"读取配置文件时出错: {ex.Message}");
    Console.WriteLine(ex.StackTrace);
}

// 文件：ConfigService.cs
// 作用：读取 appsettings.json，并允许用环境变量覆盖连接字符串。
// 说明：读取失败时不崩溃，自动退回 DbConfig 中的默认值。
using System.Text.Json;

namespace FarmApp.Core;

/// <summary>
/// 配置加载器。优先级：环境变量 FARMAPP_CONNECTION &gt; appsettings.json &gt; 默认值。
/// </summary>
public static class ConfigService
{
    /// <summary>
    /// 读取数据库配置。
    /// </summary>
    /// <param name="path">
    /// 配置文件路径；为空时使用程序目录下的 appsettings.json。
    /// </param>
    /// <returns>数据库配置对象，永远不为 null。</returns>
    public static DbConfig Load(string? path = null)
    {
        // 默认配置文件与 FarmApp.exe 在同一目录。
        path ??= Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        var cfg = new DbConfig();
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                // 属性名不区分大小写，方便手写 json 时使用 Host/host。
                var loaded = JsonSerializer.Deserialize<DbConfig>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (loaded != null) cfg = loaded;
            }
        }
        catch
        {
            // 配置文件损坏或没有权限时忽略错误，继续使用默认配置。
        }

        // 环境变量优先级最高，便于在不改文件的情况下切换测试数据库。
        var env = Environment.GetEnvironmentVariable("FARMAPP_CONNECTION");
        if (!string.IsNullOrWhiteSpace(env))
            cfg.RawConnectionString = env;
        return cfg;
    }
}

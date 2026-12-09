// ============================================================
// 文件：PasswordHasher.cs
// 作用：使用 PBKDF2-SHA256 生成盐、计算密码哈希、校验密码。
// 说明：数据库只保存 hash 和 salt，绝不保存明文密码。
// ============================================================
using System.Security.Cryptography;

namespace FarmApp.Core;

/// <summary>
/// 密码哈希工具。参数固定为 100000 次迭代、32 字节哈希、16 字节盐。
/// </summary>
public static class PasswordHasher
{
    /// <summary>PBKDF2 迭代次数；越大越慢，也越难暴力破解。</summary>
    public const int Iterations = 100_000;

    /// <summary>输出哈希长度（字节）。</summary>
    public const int HashBytes = 32;

    /// <summary>随机盐长度（字节）。</summary>
    public const int SaltBytes = 16;

    /// <summary>
    /// 生成随机盐，返回小写十六进制字符串（32 个字符）。
    /// </summary>
    public static string NewSalt() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(SaltBytes)).ToLowerInvariant();

    /// <summary>
    /// 计算 PBKDF2-SHA256 哈希。
    /// </summary>
    /// <param name="password">用户输入的明文密码。</param>
    /// <param name="saltHex">十六进制盐。</param>
    /// <returns>小写十六进制哈希。</returns>
    public static string Hash(string password, string saltHex)
    {
        var salt = Convert.FromHexString(saltHex);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, HashBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// 校验密码。使用 FixedTimeEquals 进行固定时间比较，降低时序攻击风险。
    /// </summary>
    public static bool Verify(string password, string saltHex, string expectedHash)
    {
        var actual = Hash(password, saltHex);
        return CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(actual), Convert.FromHexString(expectedHash));
    }
}

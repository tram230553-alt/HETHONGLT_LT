using Microsoft.Extensions.Configuration;
using Npgsql;

namespace OnlineExamSystem.Infrastructure.Persistence
{
    public static class PostgresConnectionHelper
    {
        /// <summary>
        /// Đọc chuỗi kết nối PostgreSQL từ ConnectionStrings:DefaultConnection hoặc DATABASE_URL.
        /// Tự động chuyển đổi nếu người dùng dán dạng URI (postgresql://user:pass@host/db?sslmode=require).
        /// </summary>
        public static string ResolveConnectionString(IConfiguration configuration)
        {
            var raw = configuration.GetConnectionString("DefaultConnection")
                ?? configuration["DATABASE_URL"]
                ?? Environment.GetEnvironmentVariable("DATABASE_URL");

            if (string.IsNullOrWhiteSpace(raw))
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình chuỗi kết nối PostgreSQL (ConnectionStrings:DefaultConnection hoặc DATABASE_URL).");
            }

            raw = raw.Trim();

            if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
                raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = new Uri(raw);
                var userInfo = uri.UserInfo.Split(':', 2);
                var username = Uri.UnescapeDataString(userInfo[0]);
                var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
                var database = uri.AbsolutePath.TrimStart('/');

                var builder = new NpgsqlConnectionStringBuilder
                {
                    Host = uri.Host,
                    Port = uri.Port > 0 ? uri.Port : 5432,
                    Database = database,
                    Username = username,
                    Password = password,
                    SslMode = SslMode.Require,
                };

                // Đọc thêm tham số query string nếu có (ví dụ sslmode=disable cho local)
                var query = uri.Query.TrimStart('?');
                if (!string.IsNullOrWhiteSpace(query))
                {
                    foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var kv = pair.Split('=', 2);
                        if (kv.Length != 2) continue;
                        var key = Uri.UnescapeDataString(kv[0]).Trim().ToLowerInvariant();
                        var val = Uri.UnescapeDataString(kv[1]).Trim();
                        if (key == "sslmode" && Enum.TryParse<SslMode>(val, true, out var sslMode))
                        {
                            builder.SslMode = sslMode;
                        }
                    }
                }

                return builder.ConnectionString;
            }

            return raw;
        }
    }
}

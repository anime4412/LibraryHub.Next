using System.Net;
using System.Net.Mail;
using LibraryHub.Application;
using LibraryHub.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace LibraryHub.Infrastructure;

public sealed class SystemClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }

public sealed class NotificationPublisher(LibraryDbContext db, IRealtimeGateway realtime) : INotificationPublisher
{
    public async Task PublishAsync(Guid accountId, NotificationType type, string title, string message,
        string? link, string? correlationId, CancellationToken cancellationToken)
    {
        var correlationKey = string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim();
        if (correlationKey is not null && await db.Notifications.AsNoTracking().AnyAsync(
                x => x.RecipientAccountId == accountId
                    && x.Type == type
                    && x.CorrelationKey == correlationKey,
                cancellationToken))
            return;

        var item = new Notification
        {
            RecipientAccountId = accountId,
            Type = type,
            Title = title,
            Message = message,
            Link = link,
            CorrelationKey = correlationKey
        };
        db.Notifications.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        await realtime.NotifyAccountAsync(accountId, item, cancellationToken);
    }
}

public sealed class SmtpOptions
{
    public const string Section = "Email:Smtp";
    public string Host { get; init; } = "";
    public int Port { get; init; } = 587;
    public string Username { get; init; } = "";
    public string Password { get; init; } = "";
    public string FromAddress { get; init; } = "";
    public string FromName { get; init; } = "LibraryHub";
}

public sealed class SmtpEmailSender(
    IOptions<SmtpOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task<EmailDeliveryResult> SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        var o = options.Value;
        var fromAddress = string.IsNullOrWhiteSpace(o.FromAddress) ? o.Username : o.FromAddress;
        var configured = !string.IsNullOrWhiteSpace(o.Host)
            && o.Port is > 0 and <= 65535
            && !string.IsNullOrWhiteSpace(o.Username)
            && !string.IsNullOrWhiteSpace(o.Password)
            && !string.IsNullOrWhiteSpace(fromAddress);
        if (!configured)
        {
            logger.LogWarning("SMTP chưa được cấu hình đầy đủ; thư không được gửi.");
            return new EmailDeliveryResult(false, false);
        }

        try
        {
            var from = new MailAddress(fromAddress, o.FromName);
            using var message = new MailMessage
            {
                From = from,
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(recipient);
            using var client = new SmtpClient(o.Host, o.Port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(o.Username, o.Password)
            };
            await client.SendMailAsync(message, cancellationToken);
            logger.LogInformation("SMTP đã chấp nhận một thư từ LibraryHub.");
            return new EmailDeliveryResult(true, true);
        }
        catch (SmtpException exception)
        {
            logger.LogWarning(
                "SMTP từ chối thư. Mã trạng thái: {StatusCode}.",
                exception.StatusCode);
            return new EmailDeliveryResult(true, false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(
                "Không thể gửi thư qua SMTP. Loại lỗi: {ExceptionType}.",
                exception.GetType().Name);
            return new EmailDeliveryResult(true, false);
        }
    }
}

public static class PostgresConnectionHelper
{
    public static string NormalizeConnectionString(string rawConnectionString)
    {
        if (string.IsNullOrWhiteSpace(rawConnectionString))
            throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối PostgreSQL.");

        var trimmed = rawConnectionString.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Pooling = true,
            KeepAlive = 30,
            Timeout = 30,
            CommandTimeout = 60
        };

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var sep = uri.UserInfo.IndexOf(':');
            if (sep >= 0)
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo[..sep]);
                builder.Password = Uri.UnescapeDataString(uri.UserInfo[(sep + 1)..]);
            }
            else
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo);
            }
        }

        var hasSslMode = false;
        if (!string.IsNullOrEmpty(uri.Query))
        {
            var pairs = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var pair in pairs)
            {
                var eq = pair.IndexOf('=');
                var key = (eq >= 0 ? Uri.UnescapeDataString(pair[..eq]) : Uri.UnescapeDataString(pair)).Trim().ToLowerInvariant();
                var value = eq >= 0 ? Uri.UnescapeDataString(pair[(eq + 1)..]).Trim() : string.Empty;
                switch (key)
                {
                    case "sslmode":
                        hasSslMode = true;
                        builder.SslMode = value.ToLowerInvariant() switch
                        {
                            "disable" => SslMode.Disable,
                            "allow" => SslMode.Allow,
                            "prefer" => SslMode.Prefer,
                            "require" => SslMode.Require,
                            "verify-ca" => SslMode.VerifyCA,
                            "verify-full" => SslMode.VerifyFull,
                            _ => SslMode.Require
                        };
                        break;
                    case "channel_binding":
                        builder.ChannelBinding = value.ToLowerInvariant() switch
                        {
                            "disable" => ChannelBinding.Disable,
                            "prefer" => ChannelBinding.Prefer,
                            "require" => ChannelBinding.Require,
                            _ => ChannelBinding.Prefer
                        };
                        break;
                    case "pooling":
                        if (bool.TryParse(value, out var pooling))
                            builder.Pooling = pooling;
                        break;
                    case "timeout":
                        if (int.TryParse(value, out var timeout) && timeout > 0)
                            builder.Timeout = timeout;
                        break;
                    case "commandtimeout":
                    case "command_timeout":
                        if (int.TryParse(value, out var cmdTimeout) && cmdTimeout > 0)
                            builder.CommandTimeout = cmdTimeout;
                        break;
                }
            }
        }

        if (!hasSslMode
            && !string.Equals(builder.Host, "localhost", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(builder.Host, "127.0.0.1", StringComparison.Ordinal))
        {
            builder.SslMode = SslMode.Require;
        }

        return builder.ConnectionString;
    }
}

public static class InfrastructureRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<LibraryDbContext>(options =>
        {
            var connection = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connection))
                connection = configuration["DATABASE_URL"];
            if (string.IsNullOrWhiteSpace(connection))
                throw new InvalidOperationException("Chưa cấu hình ConnectionStrings:DefaultConnection hoặc DATABASE_URL.");

            var normalized = PostgresConnectionHelper.NormalizeConnectionString(connection);
            options.UseNpgsql(normalized, npgsql =>
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null));
            options.ConfigureWarnings(w =>
                w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        });
        services.AddScoped<ILibraryStore>(x => x.GetRequiredService<LibraryDbContext>());
        services.AddScoped<IPermissionSeeder, PermissionSeeder>();
        services.AddScoped<INotificationPublisher, NotificationPublisher>();
        services.AddSingleton<IClock, SystemClock>();
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.Section));
        services.AddTransient<IEmailSender, SmtpEmailSender>();
        return services;
    }
}

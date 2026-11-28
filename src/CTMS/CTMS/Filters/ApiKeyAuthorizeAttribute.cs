using System.Security.Cryptography;
using System.Text;
using CTMS.DataModel.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace CTMS.Filters;

/// <summary>
/// 以 HTTP Header <c>X-Api-Key</c> 驗證呼叫者，金鑰清單來自 appsettings.json 的 ExportApi:Keys。
/// 刻意不走 ASP.NET Core 驗證中介軟體（Program.cs 的 UseAuthentication／UseAuthorization 目前停用），
/// 以免影響 Blazor 的 Cookie 登入流程。
/// </summary>
public sealed class ApiKeyAuthorizeAttribute : TypeFilterAttribute
{
    public const string HeaderName = "X-Api-Key";

    public ApiKeyAuthorizeAttribute() : base(typeof(ApiKeyAuthorizationFilter))
    {
    }
}

public sealed class ApiKeyAuthorizationFilter : IAuthorizationFilter
{
    private readonly IOptionsMonitor<ExportApiSettings> settings;
    private readonly ILogger<ApiKeyAuthorizationFilter> logger;

    public ApiKeyAuthorizationFilter(IOptionsMonitor<ExportApiSettings> settings,
        ILogger<ApiKeyAuthorizationFilter> logger)
    {
        this.settings = settings;
        this.logger = logger;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        HttpContext httpContext = context.HttpContext;
        string? providedKey = httpContext.Request.Headers[ApiKeyAuthorizeAttribute.HeaderName];
        string path = httpContext.Request.Path;
        string? remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();

        ApiKeyEntry? matched = string.IsNullOrEmpty(providedKey) ? null : FindKey(providedKey);
        if (matched is null)
        {
            // 絕不記錄金鑰值本身
            logger.LogWarning("匯出 API 金鑰驗證失敗：{Path}，來源 {RemoteIp}，原因：{Reason}",
                path, remoteIp, string.IsNullOrEmpty(providedKey) ? "未提供金鑰" : "金鑰不符或已停用");
            context.Result = new UnauthorizedObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = $"請在 HTTP Header {ApiKeyAuthorizeAttribute.HeaderName} 提供有效的 API Key。"
            });
            return;
        }

        logger.LogInformation("匯出 API 呼叫：{Path}，金鑰名稱 {KeyName}，來源 {RemoteIp}",
            path, matched.Name, remoteIp);
    }

    private ApiKeyEntry? FindKey(string providedKey)
    {
        // 先雜湊成固定長度再以固定時間比對，避免從回應時間推測金鑰內容或長度
        byte[] providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedKey));
        ApiKeyEntry? matched = null;
        foreach (ApiKeyEntry entry in settings.CurrentValue.Keys)
        {
            if (!entry.Enabled || string.IsNullOrEmpty(entry.Key))
            {
                continue;
            }

            byte[] entryHash = SHA256.HashData(Encoding.UTF8.GetBytes(entry.Key));
            if (CryptographicOperations.FixedTimeEquals(providedHash, entryHash))
            {
                matched ??= entry;
            }
        }
        return matched;
    }
}

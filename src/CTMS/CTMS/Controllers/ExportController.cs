using System.Security.Cryptography;
using System.Text.Json;
using CTMS.DataModel.Dtos.Export;
using CTMS.EntityModel;
using CTMS.EntityModel.Models;
using CTMS.Filters;
using CTMS.Share.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;

namespace CTMS.Controllers;

/// <summary>
/// 唯讀的資料匯出 API，以 X-Api-Key 保護。說明見 docs/02-架構/資料匯出API.md
/// </summary>
[ApiController]
[Route("api/v1/export")]
[ApiKeyAuthorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class ExportController : ControllerBase
{
    public const int DefaultPageSize = 100;
    public const int MaxPageSize = 1000;

    private static readonly FileExtensionContentTypeProvider contentTypeProvider = new();

    private readonly BackendDBContext context;
    private readonly IWebHostEnvironment environment;

    public ExportController(BackendDBContext context, IWebHostEnvironment environment)
    {
        this.context = context;
        this.environment = environment;
    }

    [HttpGet("patients")]
    [EndpointSummary("個案清單（分頁，可依醫院／癌別／組別／狀態篩選）")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExportPagedResult<ExportPatientDto>>> GetPatients(
        int page = 1, int pageSize = DefaultPageSize,
        string? hospital = null, string? cancerType = null, string? group = null, string? status = null,
        CancellationToken cancellationToken = default)
    {
        if (InvalidPaging(page, pageSize) is { } problem)
        {
            return problem;
        }

        IQueryable<Patient> query = context.Patient.AsNoTracking();
        if (!string.IsNullOrEmpty(hospital))
        {
            query = query.Where(x => x.醫院 == hospital);
        }
        if (!string.IsNullOrEmpty(cancerType))
        {
            query = query.Where(x => x.癌別 == cancerType);
        }
        if (!string.IsNullOrEmpty(group))
        {
            query = query.Where(x => x.組別 == group);
        }
        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(x => x.狀態 == status);
        }

        int totalCount = await query.CountAsync(cancellationToken);
        List<Patient> items = await query.OrderBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return new ExportPagedResult<ExportPatientDto>(page, pageSize, totalCount, items.Select(ToDto).ToList());
    }

    [HttpGet("patients/{id:int}")]
    [EndpointSummary("單筆個案（依 Id）")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExportPatientDto>> GetPatientById(int id, CancellationToken cancellationToken)
    {
        Patient? item = await context.Patient.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (item is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"找不到 Id = {id} 的個案。");
        }
        return ToDto(item);
    }

    [HttpGet("patients/by-code/{code}")]
    [EndpointSummary("單筆個案（依 Code）")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExportPatientDto>> GetPatientByCode(string code, CancellationToken cancellationToken)
    {
        // Code 在程式中被當成鍵值使用，但資料庫沒有唯一索引，所以要防範重複
        List<Patient> items = await context.Patient.AsNoTracking()
            .Where(x => x.Code == code).Take(2)
            .ToListAsync(cancellationToken);
        if (items.Count == 0)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"找不到 Code = {code} 的個案。");
        }
        if (items.Count > 1)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict,
                detail: $"Code = {code} 對應到多筆個案，請改用 patients/{{id}} 查詢。");
        }
        return ToDto(items[0]);
    }

    [HttpGet("patients/{id:int}/files")]
    [EndpointSummary("個案的檔案清單（DICOM 原檔、轉出圖片、目前版本的 AI 結果，含 SHA-256）")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExportPatientFilesDto>> GetPatientFiles(int id, CancellationToken cancellationToken)
    {
        Patient? item = await context.Patient.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (item is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"找不到 Id = {id} 的個案。");
        }

        (string? image, string? keyName) = ReadImageKeys(item.JsonData);
        List<ExportFileDto> files = new();
        foreach ((string path, string category) in ListPatientFiles(image, keyName))
        {
            string fullPath = Path.Combine(UploadRoot, path);
            await using FileStream stream = OpenShared(fullPath);
            byte[] hash = await SHA256.HashDataAsync(stream, cancellationToken);
            files.Add(new ExportFileDto(path, category, stream.Length,
                Convert.ToHexString(hash).ToLowerInvariant(), System.IO.File.GetLastWriteTimeUtc(fullPath)));
        }
        return new ExportPatientFilesDto(item.Id, image, keyName, files);
    }

    [HttpGet("patients/{id:int}/files/content")]
    [EndpointSummary("下載個案的單一檔案；path 必須是檔案清單中的 Path，支援 Range 續傳")]
    [Produces("application/octet-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientFileContent(int id, string path, CancellationToken cancellationToken)
    {
        Patient? item = await context.Patient.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (item is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"找不到 Id = {id} 的個案。");
        }

        // 只放行出現在該個案清單中的路徑，同時擋掉路徑穿越與其他個案的檔案
        (string? image, string? keyName) = ReadImageKeys(item.JsonData);
        if (!ListPatientFiles(image, keyName).Any(x => x.Path == path))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"個案 Id = {id} 沒有檔案 {path}。");
        }

        string contentType = path.EndsWith(".dcm", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".dicm", StringComparison.OrdinalIgnoreCase)
            ? "application/dicom"
            : contentTypeProvider.TryGetContentType(path, out string? type) ? type : "application/octet-stream";
        return File(OpenShared(Path.Combine(UploadRoot, path)), contentType,
            Path.GetFileName(path), enableRangeProcessing: true);
    }

    [HttpGet("projects")]
    [EndpointSummary("專案清單（分頁）")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExportPagedResult<ExportProjectDto>>> GetProjects(
        int page = 1, int pageSize = DefaultPageSize, CancellationToken cancellationToken = default)
    {
        if (InvalidPaging(page, pageSize) is { } problem)
        {
            return problem;
        }

        IQueryable<Project> query = context.Project.AsNoTracking();
        int totalCount = await query.CountAsync(cancellationToken);
        List<ExportProjectDto> items = await query.OrderBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new ExportProjectDto(x.Id, x.Name))
            .ToListAsync(cancellationToken);
        return new ExportPagedResult<ExportProjectDto>(page, pageSize, totalCount, items);
    }

    [HttpGet("operation-histories")]
    [EndpointSummary("操作紀錄（分頁）")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExportPagedResult<ExportOperationHistoryDto>>> GetOperationHistories(
        int page = 1, int pageSize = DefaultPageSize, CancellationToken cancellationToken = default)
    {
        if (InvalidPaging(page, pageSize) is { } problem)
        {
            return problem;
        }

        IQueryable<OperationHistoryTrace> query = context.OperationHistoryTrace.AsNoTracking();
        int totalCount = await query.CountAsync(cancellationToken);
        List<ExportOperationHistoryDto> items = await query.OrderBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new ExportOperationHistoryDto(x.Id, x.User, x.SubjectCode, x.Category, x.Name, x.Description, x.CreateAt))
            .ToListAsync(cancellationToken);
        return new ExportPagedResult<ExportOperationHistoryDto>(page, pageSize, totalCount, items);
    }

    [HttpGet("runtime-files/subject-no-generator")]
    [EndpointSummary("受試者編號產生器執行期檔（Data\\SubjectNoGenerator.json 原樣內容）")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetSubjectNoGenerator(CancellationToken cancellationToken)
        => ReadRuntimeFileAsync(MagicObjectHelper.SubjectNoGeneratorJsonFile, cancellationToken);

    [HttpGet("runtime-files/random-list-runtime")]
    [EndpointSummary("隨機分配執行期檔（Data\\RandomListRuntime.json 原樣內容）")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetRandomListRuntime(CancellationToken cancellationToken)
        => ReadRuntimeFileAsync(MagicObjectHelper.RandomListRuntimeJsonFile, cancellationToken);

    private ActionResult? InvalidPaging(int page, int pageSize)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                detail: $"page 必須 ≥ 1，pageSize 必須介於 1 到 {MaxPageSize} 之間。");
        }
        return null;
    }

    private async Task<IActionResult> ReadRuntimeFileAsync(string fileName, CancellationToken cancellationToken)
    {
        // 與 SubjectNoGeneratorService、RandomListModel 讀寫時使用相同的相對路徑
        string path = Path.Combine("Data", fileName);
        if (!System.IO.File.Exists(path))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"{fileName} 尚未產生。");
        }

        // 系統執行中可能正在寫入，以共用模式開啟避免鎖住檔案
        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using StreamReader reader = new(stream);
        string content = await reader.ReadToEndAsync(cancellationToken);
        return Content(content, "application/json; charset=utf-8");
    }

    // 與 Program.cs 中 /UploadFiles 靜態檔設定使用相同的根目錄
    private string UploadRoot => Path.Combine(environment.ContentRootPath, MagicObjectHelper.UploadFinalPath);

    // 系統執行中可能正在寫入，以共用模式開啟避免鎖住檔案
    private static FileStream OpenShared(string path)
        => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>
    /// 取出 臨床資訊.Image（受試者編號，DICOM 與圖片的檔名）與 臨床資訊.KeyName（目前版本的 AI 結果資料夾）
    /// </summary>
    private static (string? Image, string? KeyName) ReadImageKeys(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return (null, null);
        }
        try
        {
            using JsonDocument document = JsonDocument.Parse(raw);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("臨床資訊", out JsonElement info)
                || info.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }
            return (ReadString(info, "Image"), ReadString(info, "KeyName"));
        }
        catch (JsonException)
        {
            // 壞資料視為沒有檔案，不讓單筆個案回 500
            return (null, null);
        }
    }

    private static string? ReadString(JsonElement element, string name)
        => element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;

    /// <summary>
    /// 列出個案實際存在的檔案；Path 相對於 UploadFiles，以 / 分隔
    /// </summary>
    private List<(string Path, string Category)> ListPatientFiles(string? image, string? keyName)
    {
        string root = Path.GetFullPath(UploadRoot);
        List<(string, string)> result = new();
        if (image is not null)
        {
            AddIfExists(result, root, $"{image}.dicm", "dicom");
            AddIfExists(result, root, $"{image}.png", "image");
        }
        if (keyName is not null)
        {
            string folder = Path.GetFullPath(Path.Combine(root, keyName));
            if (IsUnder(root, folder) && Directory.Exists(folder))
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Order())
                {
                    result.Add((Path.GetRelativePath(root, file).Replace('\\', '/'), "ai-result"));
                }
            }
        }
        return result;
    }

    private static void AddIfExists(List<(string, string)> result, string root, string relativePath, string category)
    {
        string fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (IsUnder(root, fullPath) && System.IO.File.Exists(fullPath))
        {
            result.Add((Path.GetRelativePath(root, fullPath).Replace('\\', '/'), category));
        }
    }

    // 防範 JsonData 內的檔名含 ..，指到 UploadFiles 以外
    private static bool IsUnder(string root, string fullPath)
        => fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static ExportPatientDto ToDto(Patient x) => new(
        x.Id, x.Code, x.Name, x.醫院, x.癌別, x.組別, x.狀態, x.AI評估, x.AI處理, ParseJsonData(x.JsonData));

    private static JsonElement? ParseJsonData(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        try
        {
            using JsonDocument document = JsonDocument.Parse(raw);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            // 不是合法 JSON 時以字串原樣輸出，不讓單筆壞資料中斷整批匯出
            return JsonSerializer.SerializeToElement(raw);
        }
    }
}

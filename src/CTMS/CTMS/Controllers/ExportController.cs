using System.Text.Json;
using CTMS.DataModel.Dtos.Export;
using CTMS.EntityModel;
using CTMS.EntityModel.Models;
using CTMS.Filters;
using CTMS.Share.Helpers;
using Microsoft.AspNetCore.Mvc;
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

    private readonly BackendDBContext context;

    public ExportController(BackendDBContext context)
    {
        this.context = context;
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

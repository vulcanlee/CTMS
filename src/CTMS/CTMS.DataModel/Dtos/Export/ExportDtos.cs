using System.Text.Json;

namespace CTMS.DataModel.Dtos.Export;

/// <summary>
/// 匯出 API 的分頁回應
/// </summary>
public record ExportPagedResult<T>(int Page, int PageSize, int TotalCount, IReadOnlyList<T> Items);

/// <summary>
/// 匯出的個案資料；JsonData 以原始 JSON 物件輸出
/// </summary>
public record ExportPatientDto(
    int Id,
    string Code,
    string Name,
    string Hospital,
    string CancerType,
    string Group,
    string Status,
    string AiAssessment,
    string AiProcessing,
    JsonElement? JsonData);

/// <summary>
/// 匯出的專案資料
/// </summary>
public record ExportProjectDto(int Id, string Name);

/// <summary>
/// 匯出的操作紀錄
/// </summary>
public record ExportOperationHistoryDto(
    int Id,
    string User,
    string? SubjectCode,
    string Category,
    string Name,
    string Description,
    DateTime CreateAt);

namespace CTMS.DataModel.Models;

/// <summary>
/// 資料匯出 API 設定（appsettings.json 的 ExportApi 區段）
/// </summary>
public class ExportApiSettings
{
    /// <summary>
    /// 允許呼叫匯出 API 的金鑰清單；空清單代表拒絕所有呼叫
    /// </summary>
    public List<ApiKeyEntry> Keys { get; set; } = new();
}

/// <summary>
/// 一組具名的 API Key
/// </summary>
public class ApiKeyEntry
{
    /// <summary>
    /// 對接系統名稱，只用於紀錄檔辨識呼叫者
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 金鑰值（建議至少 32 字元的亂數）
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// 停用後立即失效，不需要刪除設定
    /// </summary>
    public bool Enabled { get; set; } = true;
}

# 資料匯出 API

- 文件用途：唯讀資料匯出 API 的端點、回應格式、API Key 設定與輪替方式
- 主要讀者：對接系統的開發者、維運人員
- 對應系統版本：1.1.240
- 最後核對日期：2026/11/28
- 編碼：UTF-8（繁體中文，含 BOM）

---

## 1. 概觀

- 程式：[ExportController.cs](../../src/CTMS/CTMS/Controllers/ExportController.cs)、[ApiKeyAuthorizeAttribute.cs](../../src/CTMS/CTMS/Filters/ApiKeyAuthorizeAttribute.cs)
- 路由前綴：`/api/v1/export`，**全部是 GET、唯讀、回傳 JSON**。
- 驗證：HTTP Header `X-Api-Key`。**不接受放在網址參數**，避免金鑰被寫進 IIS 紀錄檔。
- 這是系統唯一的對外 API。它不使用 Blazor 的 Cookie 登入，也不受 `[Authorize]` 影響（授權 middleware 被註解，見 [啟動與初始化](啟動與初始化.md)），保護完全靠 API Key filter。

## 2. 設定 API Key

在**各站台**的 `appsettings.json` 加入金鑰（repo 內的預設值是空陣列）：

```json
"ExportApi": {
  "Keys": [
    { "Name": "統計系統", "Key": "請填入至少 32 字元的亂數", "Enabled": true },
    { "Name": "舊版報表", "Key": "……", "Enabled": false }
  ]
}
```

| 欄位 | 說明 |
| --- | --- |
| `Name` | 對接系統名稱，只用來在紀錄檔辨識呼叫者 |
| `Key` | 金鑰值。啟動時若發現啟用中的金鑰短於 32 字元，NLog 會記一筆警告 |
| `Enabled` | `false` 立即失效，不必刪除設定 |

- ⚠️ `Keys` 為空陣列，或所有金鑰都停用時，**所有呼叫一律回 401**。這是預設值，不是故障。
- 修改設定檔後**不需要重啟站台**：filter 透過 `IOptionsMonitor` 讀取最新設定。
- 產生金鑰（PowerShell）：

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

**輪替步驟**：新增一組新金鑰 → 通知對接方改用新金鑰 → 確認紀錄檔中舊金鑰的 `Name` 不再出現 → 把舊金鑰設為 `Enabled: false` 或刪除。

## 3. 端點

| 端點 | 說明 |
| --- | --- |
| `GET patients?page=&pageSize=&hospital=&cancerType=&group=&status=` | 個案清單，分頁；四個篩選條件都可省略，可自由組合（完全相等比對） |
| `GET patients/{id}` | 單筆個案（依 Id） |
| `GET patients/by-code/{code}` | 單筆個案（依 Code）。Code 在程式中被當成鍵值使用，但**資料庫沒有唯一索引**，查到多筆時回 409 |
| `GET projects?page=&pageSize=` | 專案清單 |
| `GET operation-histories?page=&pageSize=` | 操作紀錄 |
| `GET runtime-files/subject-no-generator` | `Data\SubjectNoGenerator.json` 原樣內容（受試者編號計數器） |
| `GET runtime-files/random-list-runtime` | `Data\RandomListRuntime.json` 原樣內容（隨機分配執行期狀態） |

- 分頁：`page` 從 1 開始；`pageSize` 預設 100、上限 1000，超出範圍回 400。依 Id 遞增排序。
- 篩選參數對應的欄位：`hospital` → `醫院`、`cancerType` → `癌別`、`group` → `組別`、`status` → `狀態`。中文值要用 **UTF-8** 做 URL 編碼。
- 執行期檔案在系統還沒產生時回 404。

## 4. 回應格式

分頁回應：

```json
{
  "page": 1,
  "pageSize": 100,
  "totalCount": 5,
  "items": [
    {
      "id": 1, "code": "T001", "name": "王小明",
      "hospital": "…", "cancerType": "…", "group": "Control", "status": "…",
      "aiAssessment": "", "aiProcessing": "",
      "jsonData": { "…": "原始臨床表單 JSON" }
    }
  ]
}
```

- `jsonData` 是 `Patient.JsonData` **解析後的 JSON 物件**，不是字串。空白時為 `null`；若內容不是合法 JSON，則以**字串**原樣輸出，不會讓整批匯出失敗。
- 錯誤一律是 RFC 9110 ProblemDetails（`status`、`detail`）。

| 狀態碼 | 情況 |
| --- | --- |
| 401 | 沒帶 `X-Api-Key`、金鑰不符或已停用 |
| 400 | 分頁參數超出範圍 |
| 404 | 查無個案、執行期檔案尚未產生 |
| 409 | `by-code` 查到多筆 |

## 5. 呼叫範例

```powershell
$headers = @{ 'X-Api-Key' = '<金鑰>' }
Invoke-RestMethod 'https://<站台>/api/v1/export/patients?page=1&pageSize=100' -Headers $headers
```

```bash
curl -H "X-Api-Key: <金鑰>" "https://<站台>/api/v1/export/patients/by-code/T001"
```

## 6. Swagger

- 開發環境：`/swagger` 可以瀏覽並試打 API（按 Authorize 輸入金鑰）。
- 正式環境預設關閉（回 404）。必要時設定 `"Swagger": { "EnabledInProduction": true }`，用完請關回去。

## 7. 紀錄

- 驗證成功：NLog Info，記錄路徑、金鑰 `Name` 與來源 IP。
- 驗證失敗：NLog Warn，記錄路徑、來源 IP 與原因（未提供／不符或已停用）。
- **金鑰值本身永遠不寫進紀錄**。

資安面的風險說明見 [認證授權與權限機制 §五](../11-資安/認證授權與權限機制.md#五-已知風險與建議)。

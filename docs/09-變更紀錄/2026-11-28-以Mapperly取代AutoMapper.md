# 以 Mapperly 取代 AutoMapper（1.1.238 → 1.1.239）

- 變更日期：2026/11/28
- 版本：1.1.238 → **1.1.239**
- 性質：**套件替換**（AutoMapper 14.0.0 → Riok.Mapperly 4.3.1），對應結果維持不變
- 起因：AutoMapper 14.0.0 有 3 筆已知高風險弱點（NU1903），修補版只出現在改為商業授權的 15 版以後；作法參考 `NET10-Blazor-Starter` 專案
- 編碼：UTF-8（繁體中文，含 BOM）

---

## 一、做了什麼

- 刪除 `CTMS\Helper\AutoMapping.cs`（37 個 `CreateMap`）與 `Program.cs` 的 `AddAutoMapper`。
- 新增 `CTMS\Mappers\` 下 5 個 Mapperly 靜態類別：`PatientMapper`、`ProjectMapper`、`MyUserMapper`、`RoleViewMapper`、`OperationHistoryTraceMapper`。
- 16 個檔案移除 `IMapper` 注入（7 個 Service、6 個 ViewModel、`AuthenticationStateHelper`、2 個 Razor 元件），`Mapper.Map<X>(y)` 改為 `XMapper.ToModel(y)`／`ToEntity(y)`／`ToModels(y)`。
- `CTMS.Business` 原本參考 AutoMapper 但完全沒有使用，一併移除。
- 用法說明見 [資料流與分層 §6](../02-架構/資料流與分層.md#6-物件對應mapperly)。

## 二、為什麼這樣做

### 1. 只實作實際被呼叫的對應

`AutoMapping.cs` 宣告了 37 組對應，但逐一追查呼叫端後，實際用到的只有：

- Entity ↔ AdapterModel：Patient、Project、MyUser、RoleView、OperationHistoryTrace
- `Project → ProjectAdapterModel`（RoleViewDetailService 使用）
- `MyUserAdapterModel → CurrentUser`

**所有 Dto 相關的對應都沒有任何呼叫端**，包括疑似複製貼上錯誤的 `OperationHistoryTraceDto → ProjectAdapterModel`。這些對應沒有移植。

### 2. Mapper 放在主站而不是 CTMS.Business

計畫原本比照 Starter 放在 `CTMS.Business\Mappers`，但 AdapterModel 類別定義在主站專案（`CTMS\AdapterModels`），而 `CTMS.Business` 並沒有參考主站，所以改放在 `CTMS\Mappers`。

### 3. 怎麼確保行為與 AutoMapper 一致

AutoMapper 會**靜默略過**找不到來源的目標屬性。Mapperly 這裡設定為 `RequiredMappingStrategy.Target`，每個略過的欄位都必須用 `[MapperIgnoreTarget]` 寫出來，否則建置會出現警告。以 `EmitCompilerGeneratedFiles` 輸出產生的程式碼逐一核對過以下行為：

| 行為 | AutoMapper | Mapperly |
| --- | --- | --- |
| 來源為 null | 回傳 null | 回傳 null（方法簽章為 nullable，並加上 `NotNullIfNotNull`） |
| `MyUser.RoleView.Name` → `RoleViewName` | 自動攤平 | 自動攤平，`RoleView` 為 null 時不設定 |
| 巢狀的 `RoleView` | 一併轉換 | 透過 `[UseStaticMapper(typeof(RoleViewMapper))]` 一併轉換 |
| `PatientAdapterModel.收案日期／期別／組別中文／SubjectNo` | 維持預設值 | 明確標示略過，維持預設值 |
| 清單（含 `IQueryable`） | 執行查詢後逐筆轉換 | `ToModels(IEnumerable<T>)`，行為相同 |

## 三、驗證

- `dotnet build src/CTMS/CTMS.sln`：0 錯誤，沒有 Mapperly（RMG）警告，也不再出現 AutoMapper 的 NU1903 弱點警告。
- 產生的 5 個 `*.g.cs` 已逐行核對，結果見上表。

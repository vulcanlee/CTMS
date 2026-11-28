# 停用 NavigationException 轉址（1.1.241 → 1.1.242）

- 變更日期：2026/11/28
- 版本：1.1.241 → **1.1.242**
- 性質：**建置設定調整**（`CTMS.csproj` 加入 `BlazorDisableThrowNavigationException`），使用者可見行為不變
- 起因：在 Visual Studio 偵錯時登出，偵錯工具會停在 `Logout.razor` 的 `NavigationManager.NavigateTo` 並顯示「使用者未處理的例外狀況 NavigationException」
- 編碼：UTF-8（繁體中文，含 BOM）

---

## 一、問題

在 Visual Studio 偵錯時按登出，執行會中斷：

```text
Microsoft.AspNetCore.Components.NavigationException
  於 RemoteNavigationManager.NavigateToCore(...)
  於 CTMS.Components.Auths.Logout.OnInitializedAsync() 在 Logout.razor:行 25
```

## 二、根因

**這不是錯誤，是 Blazor 原本的轉址機制。**

`Logout.razor` 加了 `[ExcludeFromInteractiveRouting]`，以伺服器端靜態渲染（SSR）執行。在 SSR 或預先渲染期間，`NavigateTo` 沒有瀏覽器可以通知，Blazor 的做法是**拋出 `NavigationException` 來中斷渲染**，再由框架接住並改成 HTTP 302。不開偵錯工具時，使用者完全感覺不到，實測 `/Auths/Logout` 也正確回 `302 → /Auths/Login`。

偵錯工具會停下來，是因為 Visual Studio 的「Just My Code」：例外從我們的程式碼拋出，到了框架才被接住，偵錯工具會把它判定成「使用者未處理」。

.NET 10 起提供 `BlazorDisableThrowNavigationException` 開關（新專案範本預設開啟）。開啟後 `NavigateTo` 不再拋例外，改為通知框架直接轉址。

## 三、處置與影響評估

- `CTMS.csproj` 加入 `<BlazorDisableThrowNavigationException>true</BlazorDisableThrowNavigationException>`。建置後 `CTMS.runtimeconfig.json` 會出現 `Microsoft.AspNetCore.Components.Endpoints.NavigationManager.DisableThrowNavigationException: true`。
- ⚠️ **行為差異**：開啟後 `NavigateTo` **之後的程式碼會繼續執行**（以前會被例外中斷）。逐一檢查專案中所有 `NavigateTo` 呼叫：
  - 大多位於方法最後一行。
  - `AuthenticationStateHelper.Check` 在 `NavigateTo` 後會立即 `return false`，呼叫端也都有檢查回傳值。
  - 沒有發現依賴例外來中斷後續邏輯的寫法。
- **日後新增 `NavigateTo` 時**：如果後面還有不該執行的程式碼，要自己加 `return`，不能再依賴例外中斷。

## 四、驗證

- 建置 0 錯誤，runtimeconfig 已包含開關。
- `scripts/Run-E2E.ps1`：15 項全部通過，應用程式紀錄中沒有 `NavigationException`。
- `curl /Auths/Logout`：回 `302 Found`、`Location: /Auths/Login`，並清除驗證 Cookie。

## 五、附帶發現：Run-E2E.ps1 不會清除新產生的執行期檔

`Run-E2E.ps1` 只會還原**測試前就存在**的檔案。如果測試前 `Data\SubjectNoGenerator.json`、`Data\RandomListRuntime.json` 不存在，測試產生的這兩個檔案就會留在原地：受試者編號計數器會停在測試推進後的數字，與（已還原的）資料庫不一致。這次已手動清除；腳本已於 1.1.243 修正，見 [2026-11-28 修正 Run-E2E 還原邏輯](2026-11-28-修正Run-E2E還原邏輯.md)。

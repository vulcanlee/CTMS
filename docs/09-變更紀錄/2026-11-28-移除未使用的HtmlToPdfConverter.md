# 移除未使用的 HtmlToPdfConverter（1.1.245 → 1.1.246）

- 變更日期：2026/11/28
- 版本：1.1.245 → **1.1.246**
- 性質：**套件參考清理**，程式碼無異動
- 起因：統一 Syncfusion 版本時發現 `Syncfusion.HtmlToPdfConverter.Net.Windows` 在程式碼中沒有任何呼叫
- 編碼：UTF-8（繁體中文，含 BOM）

---

## 一、做了什麼

- 從主站 `CTMS.csproj` 與 `CTMS.Business.csproj` 移除 `Syncfusion.HtmlToPdfConverter.Net.Windows` 28.2.12。
- 一併刪除兩個 csproj 中被註解掉的替代方案參考（`HtmlToPdfConverter.QtWebKit.Net.Core`、`HtmlToPdfConverter.Cef.Net.Windows`）。

## 二、為什麼可以移除

- 全專案搜尋 `Syncfusion.Pdf`、`Syncfusion.HtmlConverter`、`HtmlToPdf`、`BlinkConverter`、`PdfDocument`、`HtmlConverter`，`.cs`／`.razor` 中**沒有任何使用**。
- 唯一相關的是 `CTMS.Business\Helpers\Icons.cs` 用到 `Syncfusion.Drawing.Color`。這個型別定義在 `Syncfusion.Compression.Net.Core`，而 `CTMS.Business` 已透過 `CTMS.ExcelUtility` → `Syncfusion.XlsIO.Net.Core` 間接取得這個套件（`dotnet nuget why` 已確認），不依賴 HtmlToPdf。
- 這個套件會連帶帶入 Blink 轉換引擎與 `Syncfusion.Pdf.Net.Core`。移除後，發佈內容變小，也少一個 Windows 專用的相依。

## 三、驗證

- `dotnet build src/CTMS/CTMS.sln`：0 錯誤（`Icons.cs` 正常編譯）。
- `scripts/Run-E2E.ps1`：15 項全部通過。

## 四、文件同步

- [技術棧](../02-架構/技術棧.md)：移除套件列，並更新第 8 節「執行環境傾向」。
- [部署與環境設定](../06-部署與維護/部署與環境設定.md)：「為何偏 Windows」不再列 PDF 轉換。

# 09-變更紀錄 — 每次有意義異動的紀錄

本目錄一次有意義的異動一份，檔名為 `YYYY-MM-DD-主題.md`。

**這裡要寫的是「為什麼」，不是「改了什麼」。** 只列改動項目的紀錄等同 `git log`，沒有存在必要；真正有價值的是**根因**那一節——說明為什麼看起來對的修法其實無效。

| 文件 | 說明 |
| --- | --- |
| [2026-08-10 建立文件防腐機制](2026-08-10-建立文件防腐機制.md) | 三層索引、文件標頭、易腐數字唯一出處與 `scripts/Test-Docs.ps1` 守門腳本的建立紀錄 |
| [2026-11-28 升級 .NET 11](2026-11-28-升級NET11.md) | net9.0 → net11.0 與套件弱點清除；NLog 6 會讓系統無法啟動，因此停在 5.5.0 |
| [2026-11-28 以 Mapperly 取代 AutoMapper](2026-11-28-以Mapperly取代AutoMapper.md) | AutoMapper 14 有已知弱點；37 組對應實際只用到 11 組，逐一核對產生的程式碼確保行為一致 |
| [2026-11-28 新增資料匯出 API](2026-11-28-新增資料匯出API.md) | 以 `X-Api-Key` 保護的唯讀 JSON 匯出 API；Swagger 的安全性參考傳 null 會被靜默序列化成空物件 |
| [2026-11-28 停用 NavigationException 轉址](2026-11-28-停用NavigationException轉址.md) | 偵錯時登出會中斷在 NavigationException；這是 SSR 轉址機制，改用 .NET 10+ 開關避免拋出 |
| [2026-11-28 修正 Run-E2E 還原邏輯](2026-11-28-修正Run-E2E還原邏輯.md) | 測試新產生的執行期檔不會被清除；備份失敗時還原會刪掉沒有備份的資料庫 |
| [2026-11-28 移除 NU1510 套件參考](2026-11-28-移除NU1510套件參考.md) | .NET 11 把 Options、Logging.Abstractions 併入基礎共用框架，明確參考只會產生警告 |
| [2026-11-28 Syncfusion 統一為 28.2.12](2026-11-28-Syncfusion統一28版.md) | 26／28 混用統一為 28；實際註冊的金鑰寫死在程式中，設定檔裡的金鑰從未被讀取 |
| [2026-11-28 移除未使用的 HtmlToPdfConverter](2026-11-28-移除未使用的HtmlToPdfConverter.md) | Windows 專用的 PDF 轉換套件從未被呼叫；`Syncfusion.Drawing` 改由 XlsIO 間接提供 |

> ⚠️ 新增一份 changelog 要**同時**更新兩處索引：本檔與 [docs/README.md](../README.md)。只漏一處不會有任何錯誤訊息——這是最容易發生的漂移，`scripts/Test-Docs.ps1` 的索引完整性檢查就是為了擋它。

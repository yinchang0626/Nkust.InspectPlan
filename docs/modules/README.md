# 模組

每個業務模組就是一個 ASP.NET MVC Area，放在 `Nkust.InspectPlan/Areas/<模組>/`，底下各有自己的 `Controllers/`、`Models/`、`Views/`。共用的資料庫存取放在專案的 `Data/`（EF Core `ApplicationDbContext`）。

| Area | 內容 | 狀態 | 文件 |
| --- | --- | --- | --- |
| `BasicData` 基本資料 | 缺失定義（Defect）、區域（Zone）選項的維護 | 實體已建立，頁面待實作 | [basic-data.md](basic-data.md) |
| `Inspection` 驗屋作業 | 案件（Project）、平面圖（PlanSheet）、標記點（InspectionPoint，含缺失與照片） | 實體已建立，頁面待實作 | [inspection.md](inspection.md) |

業務名詞見 [GLOSSARY.md](../GLOSSARY.md)，需求與使用案例見[系統分析書](../system-analysis.md)。

## 聚合根

| Area | 聚合根 | 子實體 | 程式 |
| --- | --- | --- | --- |
| BasicData | Defect 缺失定義 | 無 | `Areas/BasicData/Models/Defect.cs` |
| BasicData | Zone 區域 | 無 | `Areas/BasicData/Models/Zone.cs` |
| Inspection | Project 案件 | 無 | `Areas/Inspection/Models/Project.cs` |
| Inspection | PlanSheet 平面圖 | 無 | `Areas/Inspection/Models/PlanSheet.cs` |
| Inspection | InspectionPoint 標記點 | PointDefect、PointPhoto | `Areas/Inspection/Models/InspectionPoint.cs` |

- 聚合根之間只用 Id 參照，不用導覽屬性，外鍵一律不連帶刪除。
- 標記點獨立成根（2026-12-04 決定），每個點各自儲存、各自偵測並行衝突，方便離線逐點回傳。
- 標記點保存所選區域與缺失定義的代碼、名稱快照（2026-12-04 決定），選項改名後舊案件仍顯示原名稱。
- 驗屋廠商以 Identity 角色區分（2026-12-04 決定），不另建聚合根。案件的 `CompanyRoleId` 指向 `AspNetRoles`。
- 共同欄位在 `Domain/AggregateRoot.cs`；EF 設定在各 Area 的 `Data/` 資料夾，由 `ApplicationDbContext` 自動載入。
- 業務規則寫在各 Area 的 `Services/`，MVC Controller（`Controllers/`）與 Web API（`Api/`，見 [api.md](../api.md)）都呼叫同一個服務。
- 角色：`Admin` 管理基本資料；驗屋廠商角色名稱以 `Company:` 開頭，登入者必須剛好屬於一個才能使用驗屋作業。

## 資料歸屬

- 缺失定義與區域是所有驗屋廠商共用的選項清單。
- 案件、平面圖、標記點、照片屬於某一家驗屋廠商，彼此不可看到對方的資料。
- 一件案件可有多張平面圖；一張平面圖可有多個標記點。
- 標記點直接選一個區域，可選多個缺失定義，可附多張照片。照片屬於標記點，不和單一缺失配對。
- 同一住宅再次驗屋或改善後再驗收，另建一件案件。不另建「訂單」。

## 共同慣例

- 主鍵使用 `Guid`，由程式產生。
- 每筆資料記錄建立、修改、刪除的時間（UTC）及使用者 Id，由 `ApplicationDbContext.SaveChanges` 自動填入。
- 刪除採軟刪除（`IsDeleted`），查詢預設排除已刪除資料，需要時用 `IgnoreQueryFilters()`。
- 並行版本用 SQL Server `rowversion`（`RowVersion` 欄位），編輯表單需帶回此值。
- 畫面文字以繁體中文為主。是否提供英文、日文介面尚未決定。

## 尚未決定

以下影響多個模組，決定後再寫進對應文件：

- 使用者如何對應到驗屋廠商角色（一人只屬一家？平台管理者能否跨廠商）。
- 已被案件使用的選項能否刪除，或改為停用；選項改名後，舊案件顯示原名稱還是新名稱。
- 加入平面圖之後，刪除案件時平面圖與標記點如何處理（不預設一併刪除）。
- 多人離線修改同一張平面圖的合併規則。

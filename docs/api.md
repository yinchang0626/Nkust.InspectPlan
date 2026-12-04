# Web API

兩個模組都有 JSON API，與 MVC 頁面共用同一套服務（`Areas/*/Services`），所以驗證、重複代碼、並行衝突、軟刪除的規則完全一致。

## 共通規則

- **登入**：沿用網站的 Identity 登入 Cookie。未登入回 `401`，沒有權限回 `403`，不會轉到登入頁。
- **驗屋廠商**：以 Identity 角色表示，角色名稱以 `Company:` 開頭，例如 `Company:高雄驗屋`。使用者必須剛好屬於一個這類角色才能操作案件；沒有或超過一個回 `403`。別家廠商的資料一律回 `404`。
- **並行版本**：每筆資料回傳 `rowVersion`（Base64）。修改時放在 body，刪除時放在查詢參數 `?rowVersion=`。版本不符或沒帶回 `409`。
- **錯誤格式**：驗證錯誤（含代碼重複）回 `400` ValidationProblem，`errors` 以欄位名稱為鍵；`409`、`403` 回 ProblemDetails，訊息在 `detail`。
- **刪除**：一律軟刪除，成功回 `204`。

## BasicData

查詢開放給所有登入者；新增、修改、刪除需要 `Admin` 角色，否則回 `403`。

`{resource}` 為 `defects`（缺失定義）或 `zones`（區域）。

| 方法 | 路徑 | 說明 |
| --- | --- | --- |
| GET | `/api/basic-data/{resource}?search=&page=` | 依名稱搜尋，每頁 20 筆，依名稱排序 |
| GET | `/api/basic-data/{resource}/{id}` | 單筆 |
| POST | `/api/basic-data/{resource}` | 新增 `{ code, name }`，回 `201` |
| PUT | `/api/basic-data/{resource}/{id}` | 修改 `{ code, name, rowVersion }` |
| DELETE | `/api/basic-data/{resource}/{id}?rowVersion=` | 軟刪除 |

## Inspection

| 方法 | 路徑 | 說明 |
| --- | --- | --- |
| GET | `/api/inspection/projects?search=&page=` | 搜尋編號、名稱、地址，每頁 20 筆，最新的在前 |
| GET | `/api/inspection/projects/{id}` | 單筆 |
| POST | `/api/inspection/projects` | 新增 `{ code, name, address, inspectionDate, remark }` |
| PUT | `/api/inspection/projects/{id}` | 修改，另帶 `rowVersion` |
| DELETE | `/api/inspection/projects/{id}?rowVersion=` | 軟刪除；還有平面圖時回 `409` |
| GET | `/api/inspection/projects/{projectId}/plan-sheets` | 案件的平面圖 |
| POST | `/api/inspection/projects/{projectId}/plan-sheets` | 新增 `{ name, imagePath, imageWidth, imageHeight }` |
| GET | `/api/inspection/plan-sheets/{id}` | 單筆 |
| PUT | `/api/inspection/plan-sheets/{id}` | 改名 `{ name, rowVersion }`（不能換底圖） |
| DELETE | `/api/inspection/plan-sheets/{id}?rowVersion=` | 軟刪除；還有標記點時回 `409` |
| GET | `/api/inspection/plan-sheets/{planSheetId}/points` | 平面圖上的所有標記點，依編號排序，不分頁 |
| POST | `/api/inspection/plan-sheets/{planSheetId}/points` | 新增 `{ x, y, zoneId, defectIds, note }`，編號由系統給 |
| GET | `/api/inspection/points/{id}` | 單筆，含缺失與照片 |
| PUT | `/api/inspection/points/{id}` | 修改座標、區域、缺失（整組取代）、備註，另帶 `rowVersion` |
| DELETE | `/api/inspection/points/{id}?rowVersion=` | 軟刪除，缺失與照片資料保留 |
| POST | `/api/inspection/points/{id}/photos` | 登記照片 `{ fileName, storagePath }` |
| DELETE | `/api/inspection/points/{id}/photos/{photoId}` | 移除照片 |

標記點規則：

- 編號 = 該平面圖曾用過的最大編號 + 1（含已刪除），刪除後不重用。兩人同時新增可能拿到相同編號，尚未加唯一限制。
- 區域與缺失只有「新選取」時才讀取當下名稱存成快照；沒變的選取保留原快照。
- 只改缺失（子資料）也會更新標記點的 `rowVersion`，並行檢查涵蓋整個點。

## 尚未決定

- 平面圖與照片的**檔案上傳**：存放位置未定，目前 API 只登記呼叫端提供的路徑。
- 之後若有離線 App 或其他系統呼叫，可能需要改用 Token（例如 JWT）登入。
- 使用 Cookie 登入的 API 目前沒有 AntiForgery 驗證；因為只接受 JSON 請求，一般的跨站表單無法送出，但若之後開放 CORS 需要重新檢視。

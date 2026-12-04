# InspectPlan 圖面工作台（Angular 示範前端）

把舊專案 `Further.InspectPlan` 的「圖面演練」原型（`apps/Further.InspectPlan.Angular/tests/plan-workbench`）
改寫成獨立的 Angular App，改接本專案的 Web API（見 [docs/api.md](../docs/api.md)），用來示範前端驗屋流程：

1. 驗屋案件：搜尋、分頁、新增，點選進入工作台。
2. 平面圖：切換、加入（登記圖檔路徑，或使用內建示意圖）、平移縮放與符合畫面。
3. 標記點：新增模式下點擊圖面放置；點選既有標記編輯區域、缺失項目（多選）、備註與照片；
   編輯中可拖曳標記調整位置；刪除後編號不重用。
4. 驗屋紀錄：每張平面圖的標記位置與各點的區域、缺失、備註與照片。

寬螢幕時編輯面板在右側，窄螢幕（≤ 700px）改為底部面板。

## 執行

需要 Node.js 22 以上。

1. 先啟動 MVC 網站，使用 `http` profile（`http://localhost:5182`）：

   ```powershell
   dotnet run --project Nkust.InspectPlan --launch-profile http
   ```

2. 另開終端機啟動前端：

   ```powershell
   cd frontend
   npm install
   npm start
   ```

3. 開啟 <http://localhost:4200>，點「登入網站」用網站帳號登入（帳號需屬於一個 `Company:` 開頭的驗屋廠商角色），
   登入後會回到前端。

後端若不在 5182，設定 `BACKEND_URL` 再啟動，例如 `$env:BACKEND_URL = 'https://localhost:7132'`。

## 與後端的關係

- **不需要改後端、不需要 CORS。** 開發伺服器以 [proxy.conf.mjs](proxy.conf.mjs) 把 `/api`、`/Identity`
  （登入頁與它的靜態檔）和 wwwroot 的圖檔資料夾（`/samples/` 等）轉到網站，瀏覽器看到的是同一個來源，
  直接沿用網站的 Identity 登入 Cookie。
- 後端沒有「目前使用者」API，前端以 API 回 `401` 判斷未登入並顯示登入提示。
- 並行版本：修改與刪除都帶回 `rowVersion`；遇到 `409` 會顯示訊息並重新載入標記點。

## 已知限制

- **檔案上傳尚未決定**（docs/api.md「尚未決定」）。目前 API 只登記路徑：
  - 加入平面圖時填寫網址或網站上的路徑（例如 `/samples/plans/unit-2br.svg`），前端讀取圖片取得寬高。
    內建示意圖 `/sample-plans/*.svg` 由本 App 提供，只有經由前端才看得到。
  - 新增照片只登記檔名，路徑記為 `pending-upload/{guid}/{檔名}`；預覽只存在目前的瀏覽器分頁，
    重新整理或在後台頁面會顯示為檔名。
- 部署方式（由 MVC 網站提供靜態檔或另外架站）尚未決定；目前只提供開發模式。
- 刪除平面圖、修改案件等管理功能請使用 MVC 後台頁面。

## 建置

```powershell
npm run build
```

輸出在 `dist/frontend/browser`。

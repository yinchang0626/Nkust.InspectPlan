// 開發用 proxy：讓 Angular（localhost:4200）與 MVC 網站同源，沿用網站的登入 Cookie。
// 後端以 launchSettings 的 http profile 啟動（http://localhost:5182）；可用環境變數 BACKEND_URL 覆寫。
const target = process.env.BACKEND_URL ?? 'http://localhost:5182';
const backend = { target, secure: false };

export default {
  // Web API
  '/api': backend,
  // 網站的 Identity 登入頁與它用到的靜態檔
  '^/(Identity|lib|css|js|_content|_framework)/': backend,
  [String.raw`^/[^/]+\.styles\.css`]: backend,
  // 平面圖與照片：後端 wwwroot 下的圖檔資料夾（示範資料在 /samples/）。
  // 本 App 自己的示意圖在 /sample-plans/，不經過 proxy。
  '^/(samples|images|uploads|plans|photos)/': backend,
};

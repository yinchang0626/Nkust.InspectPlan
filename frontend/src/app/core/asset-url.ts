/**
 * 後端只登記圖檔與照片的「路徑」（上傳與存放方式尚未決定，見 docs/api.md）。
 * 這裡把路徑轉成瀏覽器能載入的網址：絕對網址照用；站台相對路徑（/xxx 或 ~/xxx）
 * 開發時由 proxy 轉到後端的 wwwroot，或由本 App 的 public/ 提供（例如 /sample-plans/）。
 * 其他字串（例如 pending-upload/…）視為尚未上傳，回傳 null。
 */
export function assetUrl(path: string | null | undefined): string | null {
  if (!path) return null;
  if (/^(https?:|data:|blob:)/i.test(path)) return path;
  if (path.startsWith('~/')) return path.slice(1);
  if (path.startsWith('/')) return path;
  return null;
}

/** 本 Demo 新增照片時登記的路徑前綴：檔案只留在瀏覽器，沒有真的上傳。 */
export const PENDING_UPLOAD_PREFIX = 'pending-upload/';

import { HttpErrorResponse } from '@angular/common/http';

/**
 * 把後端錯誤轉成可顯示的中文訊息。
 * 400 → ValidationProblem（errors 以欄位為鍵）；403、409 → ProblemDetails（detail）。
 */
export function describeError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return error instanceof Error ? error.message : String(error);
  }
  const body = error.error as {
    detail?: string;
    title?: string;
    errors?: Record<string, string[]>;
  } | null;
  switch (error.status) {
    case 0:
      return '無法連線到後端，請確認網站已啟動。';
    case 400: {
      const messages = Object.values(body?.errors ?? {}).flat();
      return messages.length ? messages.join(' ') : (body?.title ?? '輸入資料有誤。');
    }
    case 401:
      return '尚未登入，請先登入網站。';
    case 403:
      return body?.detail ?? '沒有權限。帳號需屬於一個「Company:」開頭的驗屋廠商角色。';
    case 404:
      return '找不到資料，可能已被刪除或屬於其他驗屋廠商。';
    case 409:
      return body?.detail ?? '資料已被其他人修改，請重新載入後再試。';
    default:
      return body?.detail ?? body?.title ?? `伺服器錯誤（${error.status}）`;
  }
}

export function isStatus(error: unknown, status: number): boolean {
  return error instanceof HttpErrorResponse && error.status === status;
}

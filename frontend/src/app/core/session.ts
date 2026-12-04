import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { tap } from 'rxjs';

/**
 * 登入狀態。後端沒有「目前使用者」API，所以由 API 回應推斷：
 * 收到 401 表示 Cookie 不存在或過期，畫面顯示登入提示。
 */
@Injectable({ providedIn: 'root' })
export class Session {
  readonly needsLogin = signal(false);

  /** 網站的 Identity 登入頁；開發時經由 proxy 與 Angular 同源，登入後回到目前頁面。 */
  loginUrl(): string {
    const returnUrl = location.pathname + location.search;
    return `/Identity/Account/Login?ReturnUrl=${encodeURIComponent(returnUrl)}`;
  }
}

export const sessionInterceptor: HttpInterceptorFn = (req, next) => {
  const session = inject(Session);
  return next(req).pipe(
    tap({
      next: () => session.needsLogin.set(false),
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          session.needsLogin.set(true);
        }
      },
    }),
  );
};

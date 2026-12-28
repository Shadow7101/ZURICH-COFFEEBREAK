import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { Auth } from './auth';
import { Csrf } from './csrf';

// Chamadas que funcionam sem usuário e tratam a própria recusa.
const ANONYMOUS = /^\/api\/auth\/(login|logout|forgot-password|verify-reset-code|reset-password)$/;

/** Sessão perdida (vencida, revogada ou encerrada em outra aba) leva ao login. */
export const sessionInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(Auth);
  const csrf = inject(Csrf);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.error?.code === 'CSRF_TOKEN_INVALID') {
        csrf.clear(); // a próxima tentativa busca o token atual
      }
      if (error.status === 401 && auth.user() && !ANONYMOUS.test(request.url)) {
        const returnUrl = router.url;
        auth.clear();
        router.navigate(['/login'], { queryParams: { returnUrl, expired: true } });
      }
      return throwError(() => error);
    }),
  );
};

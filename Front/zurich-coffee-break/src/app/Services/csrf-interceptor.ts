import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { switchMap } from 'rxjs';
import { Csrf } from './csrf';

const SAFE_METHODS = ['GET', 'HEAD', 'OPTIONS'];

/** Envia o token nas chamadas que alteram estado, e somente para a própria API (mesma origem). */
export const csrfInterceptor: HttpInterceptorFn = (request, next) => {
  const csrf = inject(Csrf);
  if (!request.url.startsWith('/api/') || SAFE_METHODS.includes(request.method)) {
    return next(request);
  }

  return csrf
    .token()
    .pipe(switchMap((token) => next(request.clone({ setHeaders: { 'X-CSRF-Token': token } }))));
};

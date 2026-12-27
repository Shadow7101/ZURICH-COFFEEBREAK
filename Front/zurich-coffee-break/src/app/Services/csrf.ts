import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { finalize, map, Observable, of, shareReplay, tap } from 'rxjs';

/** Token CSRF da sessão. Fica somente em memória: nunca em localStorage, sessionStorage, URL ou log. */
@Injectable({ providedIn: 'root' })
export class Csrf {
  private readonly http = inject(HttpClient);
  private value: string | null = null;
  private pending: Observable<string> | null = null;

  token(): Observable<string> {
    return this.value ? of(this.value) : this.refresh();
  }

  /** Pede o token à API. Chamadas simultâneas dividem o mesmo pedido, para não criar duas sessões. */
  refresh(): Observable<string> {
    this.value = null;
    return (this.pending ??= this.http.get<{ csrfToken: string }>('/api/security/csrf').pipe(
      map(({ csrfToken }) => {
        if (!csrfToken) {
          throw new Error('Token CSRF inválido');
        }
        return csrfToken;
      }),
      tap((token) => (this.value = token)),
      finalize(() => (this.pending = null)),
      shareReplay(1),
    ));
  }

  set(token: string): void {
    this.value = token;
  }

  clear(): void {
    this.value = null;
  }
}

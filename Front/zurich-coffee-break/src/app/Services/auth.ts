import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { catchError, map, Observable, of, switchMap, tap, throwError } from 'rxjs';
import { Access } from './access';
import { Csrf } from './csrf';

export interface AuthUser {
  id: string;
  firstName: string;
  fullName: string;
  email: string;
  mustChangePassword: boolean;
}

/** Dados que o próprio usuário altera. */
export interface Profile {
  firstName: string;
  lastName: string;
  position: string;
  mobilePhone: string | null;
  /** `aaaa-mm-dd`. */
  birthDate: string | null;
  /** Só os dígitos. */
  cpf: string | null;
  /** Versão lida: a alteração precisa devolvê-la. */
  version: string;
}

interface AuthResponse {
  csrfToken: string;
  expiresAt: string;
  user: AuthUser;
}

/** A sessão vive no cookie HttpOnly, que o navegador envia sozinho. Aqui fica só o usuário. */
@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly csrf = inject(Csrf);
  private readonly access = inject(Access);
  private readonly current = signal<AuthUser | null>(null);

  readonly user = this.current.asReadonly();

  login(email: string, password: string): Observable<AuthUser> {
    return this.withFreshToken(() =>
      this.http.post<AuthResponse>('/api/auth/login', { email, password }),
    ).pipe(
      tap((response) => this.start(response)),
      map((response) => response.user),
    );
  }

  logout(): Observable<void> {
    return this.withFreshToken(() => this.http.post<void>('/api/auth/logout', {})).pipe(
      tap(() => this.clear()),
    );
  }

  /** O usuário da sessão do cookie, se houver: é o que mantém o login ao recarregar a página. */
  restore(): Observable<AuthUser | null> {
    const user = this.current();
    if (user) {
      return of(user);
    }
    return this.http.get<AuthUser>('/api/auth/me').pipe(
      tap((restored) => this.current.set(restored)),
      catchError(() => of(null)),
    );
  }

  /** Relê os dados do usuário logado. */
  reload(): void {
    this.http.get<AuthUser>('/api/auth/me').subscribe({
      next: (user) => this.current.set(user),
      error: () => {},
    });
  }

  profile(): Observable<Profile> {
    return this.http.get<Profile>('/api/auth/profile');
  }

  updateProfile(data: Profile): Observable<void> {
    return this.http.put<void>('/api/auth/profile', data);
  }

  /** Sem repetição automática: é uma operação sensível. A API encerra as sessões e abre outra. */
  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http
      .post<AuthResponse>('/api/auth/change-password', { currentPassword, newPassword })
      .pipe(
        tap((response) => this.start(response)),
        map(() => undefined),
      );
  }

  /** Esquece o usuário neste navegador. */
  clear(): void {
    this.csrf.clear();
    this.access.clear();
    this.current.set(null);
  }

  private start(response: AuthResponse): void {
    this.csrf.set(response.csrfToken);
    this.access.clear();
    this.current.set(response.user);
  }

  /** Pede o código por e-mail. A resposta é a mesma, exista ou não o endereço. */
  forgotPassword(email: string): Observable<void> {
    return this.post('forgot-password', { email });
  }

  verifyResetCode(email: string, code: string): Observable<void> {
    return this.post('verify-reset-code', { email, code });
  }

  resetPassword(email: string, code: string, newPassword: string): Observable<void> {
    return this.post('reset-password', { email, code, newPassword });
  }

  private post(action: string, body: object): Observable<void> {
    return this.withFreshToken(() => this.http.post(`/api/auth/${action}`, body)).pipe(
      map(() => undefined),
    );
  }

  /**
   * Repete uma única vez quando a sessão venceu ou o token mudou (outra aba). A API recusa essas
   * requisições antes de executá-las, por isso repetir os passos de autenticação é seguro. Não usar em outras
   * operações sem essa análise.
   */
  private withFreshToken<T>(send: () => Observable<T>): Observable<T> {
    return send().pipe(
      catchError((error: HttpErrorResponse) =>
        ['SESSION_EXPIRED', 'CSRF_TOKEN_INVALID'].includes(error.error?.code)
          ? this.csrf.refresh().pipe(switchMap(send))
          : throwError(() => error),
      ),
    );
  }
}

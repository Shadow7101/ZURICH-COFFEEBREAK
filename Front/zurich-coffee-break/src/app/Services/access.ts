import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Observable, of, shareReplay, tap } from 'rxjs';

export interface MenuItem {
  id: string;
  parentId: string | null;
  module: string;
  resource: string;
  url: string;
}

export interface UserAccess {
  isAdministrator: boolean;
  /** Usuário vinculado a um fornecedor. */
  isSupplier?: boolean;
  menu: MenuItem[];
  permissions: { url: string; securityActionId: number; scopeId: number }[];
}

const LIST = 1;

/** Menu e permissões do usuário. Servem só para mostrar e esconder: quem autoriza é a API. */
@Injectable({ providedIn: 'root' })
export class Access {
  private readonly http = inject(HttpClient);
  private readonly current = signal<UserAccess | null>(null);
  private pending: Observable<UserAccess> | null = null;

  private readonly error = signal(false);

  readonly data = this.current.asReadonly();
  /** A última carga falhou: não há o que esperar. */
  readonly failed = this.error.asReadonly();

  load(): Observable<UserAccess> {
    const loaded = this.current();
    if (loaded) {
      return of(loaded);
    }
    this.error.set(false);
    return (this.pending ??= this.http.get<UserAccess>('/api/security/access').pipe(
      tap({
        next: (access) => this.current.set(access),
        error: () => this.error.set(true),
        finalize: () => (this.pending = null),
      }),
      shareReplay(1),
    ));
  }

  /** Busca de novo, mantendo o que está na tela até a resposta chegar. */
  reload(): void {
    this.http
      .get<UserAccess>('/api/security/access')
      .subscribe((access) => this.current.set(access));
  }

  /** O endereço pertence a um recurso que o usuário pode listar? Vale também para os subcaminhos. */
  canOpen(access: UserAccess, url: string): boolean {
    const path = url.split(/[?#;]/)[0].toLowerCase();
    return access.permissions.some(
      (p) =>
        p.securityActionId === LIST &&
        (path === p.url.toLowerCase() || path.startsWith(`${p.url.toLowerCase()}/`)),
    );
  }

  clear(): void {
    this.pending = null;
    this.current.set(null);
  }
}

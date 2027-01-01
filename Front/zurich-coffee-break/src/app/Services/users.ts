import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface UserItem {
  id: string;
  name: string;
  email: string;
  position: string;
  isAdmin: boolean;
  /** Falso quando a conta está bloqueada. */
  isActive: boolean;
}

export interface UserDetail {
  firstName: string;
  lastName: string;
  email: string;
  position: string;
  /** Opcional: a API devolve nulo quando não informado. */
  mobilePhone: string | null;
  /** `aaaa-mm-dd`. */
  birthDate: string | null;
  /** Só os dígitos. */
  cpf: string | null;
  mustChangePassword: boolean;
  isAdmin: boolean;
  /** Versão lida: a alteração precisa devolvê-la. */
  version: string;
  roles: { id: string; name: string }[];
  units: { id: string; name: string }[];
  teams: { id: string; name: string }[];
}

export interface UserData extends Omit<UserDetail, 'version' | 'roles' | 'units' | 'teams'> {
  /** Em branco na alteração mantém a atual. */
  password: string | null;
  version?: string;
}

/** Valores dos campos monitorados, pelo nome do campo. */
export type Snapshot = Record<string, string | null>;

export interface HistoryEntry {
  /** Versão criada pela alteração; a 1 é o cadastro antes da primeira. */
  version: number;
  changedAt: string;
  changedByName: string;
  previousData: Snapshot;
  newData: Snapshot;
  changedFields: string[];
}

export interface Page<T> {
  items: T[];
  page: number;
  totalCount: number;
  totalPages: number;
}

export interface UserQuery {
  page: number;
  search: string;
  sort: 'name' | 'email' | 'position';
  descending: boolean;
  /** Sem valor, a API usa 20; o máximo é 100. */
  pageSize?: number;
}

/** O usuário Admin do sistema (ProtectedAccounts.AdminUserId na API). */
export const PROTECTED_USER_ID = 'da304dc7-e3fd-49e2-81c6-697a414ede45';

@Injectable({ providedIn: 'root' })
export class Users {
  private readonly http = inject(HttpClient);

  /** Da alteração mais recente para a mais antiga. */
  history(id: string): Observable<HistoryEntry[]> {
    return this.http.get<HistoryEntry[]>(`/api/users/${id}/history`);
  }

  list({ page, search, sort, descending, pageSize }: UserQuery): Observable<Page<UserItem>> {
    let params = new HttpParams({ fromObject: { page, sort, descending } });
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    return this.http.get<Page<UserItem>>('/api/users', { params });
  }

  get(id: string): Observable<UserDetail> {
    return this.http.get<UserDetail>(`/api/users/${id}`);
  }

  create(data: UserData): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/users', data);
  }

  update(id: string, data: UserData): Observable<void> {
    return this.http.put<void>(`/api/users/${id}`, data);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/users/${id}`);
  }

  setBlocked(id: string, blocked: boolean): Observable<void> {
    return this.http.post<void>(`/api/users/${id}/${blocked ? 'block' : 'unblock'}`, {});
  }
}

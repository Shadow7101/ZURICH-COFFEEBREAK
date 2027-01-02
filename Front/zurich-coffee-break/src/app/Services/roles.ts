import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { RoleTag } from './role-tags';
import { Page } from './users';

export interface RoleItem {
  isActive: boolean;
  isSystem: boolean;
  id: string;
  name: string;
  description: string | null;
  tags: RoleTag[];
  createdAt: string;
  createdByName: string;
}

export interface RoleData {
  name: string;
  description: string | null;
  isSystem: boolean;
  roleTagIds?: string[];
  /** Versão lida: a alteração precisa devolvê-la. */
  version?: string;
}

export interface RolePrivilege {
  id: string;
  resourceId: string;
  securityActionId: number;
  scopeId: number;
  /** Exigida para alterar o escopo. */
  version: string;
}

export interface RoleDetail extends RoleData {
  version: string;
  privileges: RolePrivilege[];
  tags: RoleTag[];
}

export interface RoleQuery {
  page: number;
  search: string;
  sort: 'name' | 'description' | 'createdAt';
  descending: boolean;
  /** Sem valor, a API usa 20; o máximo é 100. */
  pageSize?: number;
  /** Só os perfis com alguma destas tags. */
  roleTagIds?: string[];
}

/** O perfil Administrador (ProtectedAccounts na API) não se altera nem se exclui. */
export const ADMINISTRATOR_ROLE_ID = '7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a01';

@Injectable({ providedIn: 'root' })
export class Roles {
  private readonly http = inject(HttpClient);

  list({ page, search, sort, descending, pageSize, roleTagIds }: RoleQuery): Observable<Page<RoleItem>> {
    let params = new HttpParams({ fromObject: { page, sort, descending } });
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    for (const id of roleTagIds ?? []) {
      params = params.append('roleTagId', id);
    }
    return this.http.get<Page<RoleItem>>('/api/roles', { params });
  }

  get(id: string): Observable<RoleDetail> {
    return this.http.get<RoleDetail>(`/api/roles/${id}`);
  }

  create(data: RoleData): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/roles', data);
  }

  update(id: string, data: RoleData): Observable<void> {
    return this.http.put<void>(`/api/roles/${id}`, data);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/roles/${id}`);
  }
}

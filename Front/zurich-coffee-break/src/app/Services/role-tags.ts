import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { Page } from './users';

export const TAG_COLORS = [
  { value: 'primary', label: 'Azul' },
  { value: 'secondary', label: 'Cinza' },
  { value: 'success', label: 'Verde' },
  { value: 'warning', label: 'Laranja' },
  { value: 'error', label: 'Vermelho' },
  { value: 'info', label: 'Ciano' },
] as const;

export type TagColor = (typeof TAG_COLORS)[number]['value'];

/** Tag de perfil, mostrada na tela como chip. */
export interface RoleTag {
  id: string;
  name: string;
  color: TagColor;
}

@Injectable({ providedIn: 'root' })
export class RoleTags {
  private readonly http = inject(HttpClient);

  /** Todas de uma vez: são poucas, e a API devolve no máximo 100 por página. */
  list(): Observable<RoleTag[]> {
    return this.http
      .get<Page<RoleTag>>('/api/role-tags', { params: { pageSize: 100 } })
      .pipe(map((page) => page.items));
  }

  /** A listagem não traz a versão, exigida na alteração. */
  get(id: string): Observable<RoleTag & { version: string }> {
    return this.http.get<RoleTag & { version: string }>(`/api/role-tags/${id}`);
  }

  update(id: string, data: Omit<RoleTag, 'id'> & { version: string }): Observable<void> {
    return this.http.put<void>(`/api/role-tags/${id}`, data);
  }

  create(data: Omit<RoleTag, 'id'>): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/role-tags', data);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/role-tags/${id}`);
  }
}

import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { Page } from './users';

export interface LinkOption {
  id: string;
  name: string;
  isActive?: boolean;
}

/** Os vínculos de um usuário. O perfil Administrador é tratado pelo próprio cadastro (isAdmin). */
export const LINKS = [
  { key: 'roles', title: 'Perfis', url: '/user-roles', field: 'roleId' },
  { key: 'units', title: 'Unidades', url: '/user-units', field: 'unitId' },
  { key: 'teams', title: 'Equipes', url: '/user-teams', field: 'teamId' },
] as const;

export type Link = (typeof LINKS)[number];

@Injectable({ providedIn: 'root' })
export class UserLinks {
  private readonly http = inject(HttpClient);

  /** No máximo 100, o limite de uma página da API. */
  options(link: Link): Observable<LinkOption[]> {
    return this.http
      .get<Page<LinkOption>>(`/api/${link.key}`, { params: { pageSize: 100 } })
      .pipe(map((page) => page.items.map(({ id, name, isActive }) => ({ id, name, isActive }))));
  }

  add(link: Link, userId: string, id: string): Observable<unknown> {
    return this.http.post(`/api${link.url}`, { userId, [link.field]: id });
  }

  remove(link: Link, userId: string, id: string): Observable<unknown> {
    return this.http.delete(`/api${link.url}/${userId}/${id}`);
  }
}

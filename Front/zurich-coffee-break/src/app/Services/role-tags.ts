import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { Page } from './users';

/** Tag de perfil, mostrada na tela como chip. */
export interface RoleTag {
  id: string;
  name: string;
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

  create(name: string): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/role-tags', { name });
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/role-tags/${id}`);
  }
}

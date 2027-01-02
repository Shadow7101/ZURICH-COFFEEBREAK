import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Page } from './users';

export interface ResourceItem {
  isActive: boolean;
  id: string;
  name: string;
  url: string;
  moduleId: string;
  moduleName: string;
  parentId: string | null;
  /** Recurso do seed: não se exclui, a Url é fixa e só o Administrador altera. */
  isSystem: boolean;
}

export interface ResourceData {
  moduleId: string;
  parentId: string | null;
  name: string;
  url: string;
  icon: string | null;
  displayOrder: number;
  isMenu: boolean;
  isFeatureEnabled: boolean;
  /** Versão lida: a alteração precisa devolvê-la. */
  version?: string;
}

export interface ResourceDetail extends ResourceData {
  isSystem: boolean;
  moduleName: string;
  parentName: string | null;
  version: string;
}

export interface ResourceQuery {
  page: number;
  search: string;
  sort: 'moduleName' | 'name' | 'url' | '';
  descending: boolean;
  /** Sem valor, recursos de todos os módulos. */
  moduleId?: string;
  /** Sem valor, a API usa 20; o máximo é 100. */
  pageSize?: number;
}

@Injectable({ providedIn: 'root' })
export class Resources {
  private readonly http = inject(HttpClient);

  list({ page, search, sort, descending, moduleId, pageSize }: ResourceQuery): Observable<Page<ResourceItem>> {
    let params = new HttpParams({ fromObject: { page, descending } });
    // Sem ordenação escolhida, a API segue a ordem do menu.
    if (sort) {
      params = params.set('sort', sort);
    }
    if (moduleId) {
      params = params.set('moduleId', moduleId);
    }
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    return this.http.get<Page<ResourceItem>>('/api/resources', { params });
  }

  get(id: string): Observable<ResourceDetail> {
    return this.http.get<ResourceDetail>(`/api/resources/${id}`);
  }

  create(data: ResourceData): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/resources', data);
  }

  update(id: string, data: ResourceData): Observable<void> {
    return this.http.put<void>(`/api/resources/${id}`, data);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/resources/${id}`);
  }
}

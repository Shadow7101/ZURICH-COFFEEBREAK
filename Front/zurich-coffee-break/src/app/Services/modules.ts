import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Page } from './users';

export interface ModuleItem {
  isActive: boolean;
  id: string;
  name: string;
  icon: string | null;
  displayOrder: number;
}

export interface ModuleData {
  name: string;
  description: string | null;
  icon: string | null;
  displayOrder: number;
  /** Versão lida: a alteração precisa devolvê-la. */
  version?: string;
}

export interface ModuleDetail extends ModuleData {
  version: string;
}

export interface ModuleQuery {
  page: number;
  search: string;
  sort: 'displayOrder' | 'name';
  descending: boolean;
  /** Sem valor, a API usa 20; o máximo é 100. */
  pageSize?: number;
}

/** Módulos do seed (SystemCatalog na API): só o Administrador os altera. */
export const SYSTEM_MODULE_IDS = [
  '7a1f0c52-3b9d-4e6a-8c41-4d4f44550001',
  '7a1f0c52-3b9d-4e6a-8c41-4d4f44550002',
  '7a1f0c52-3b9d-4e6a-8c41-4d4f44550004',
];

@Injectable({ providedIn: 'root' })
export class Modules {
  private readonly http = inject(HttpClient);

  list({ page, search, sort, descending, pageSize }: ModuleQuery): Observable<Page<ModuleItem>> {
    let params = new HttpParams({ fromObject: { page, sort, descending } });
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    return this.http.get<Page<ModuleItem>>('/api/modules', { params });
  }

  get(id: string): Observable<ModuleDetail> {
    return this.http.get<ModuleDetail>(`/api/modules/${id}`);
  }

  create(data: ModuleData): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/modules', data);
  }

  update(id: string, data: ModuleData): Observable<void> {
    return this.http.put<void>(`/api/modules/${id}`, data);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/modules/${id}`);
  }
}

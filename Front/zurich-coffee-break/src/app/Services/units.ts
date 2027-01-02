import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Page } from './users';

export interface UnitItem {
  isActive: boolean;
  id: string;
  name: string;
  code: string | null;
  city: string | null;
  stateCode: string | null;
  managerName: string | null;
}

export interface UnitData {
  name: string;
  description: string | null;
  code: string | null;
  city: string | null;
  countryId: number | null;
  stateId: number | null;
  managerId: string | null;
  /** Versão lida: a alteração precisa devolvê-la. */
  version?: string;
}

export interface UnitDetail extends UnitData {
  managerName: string | null;
  version: string;
}

export interface UnitQuery {
  page: number;
  search: string;
  sort: 'name' | 'code' | 'city';
  descending: boolean;
  /** Sem valor, a API usa 20; o máximo é 100. */
  pageSize?: number;
}

@Injectable({ providedIn: 'root' })
export class Units {
  private readonly http = inject(HttpClient);

  list({ page, search, sort, descending, pageSize }: UnitQuery): Observable<Page<UnitItem>> {
    let params = new HttpParams({ fromObject: { page, sort, descending } });
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    return this.http.get<Page<UnitItem>>('/api/units', { params });
  }

  get(id: string): Observable<UnitDetail> {
    return this.http.get<UnitDetail>(`/api/units/${id}`);
  }

  create(data: UnitData): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/units', data);
  }

  update(id: string, data: UnitData): Observable<void> {
    return this.http.put<void>(`/api/units/${id}`, data);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/units/${id}`);
  }
}

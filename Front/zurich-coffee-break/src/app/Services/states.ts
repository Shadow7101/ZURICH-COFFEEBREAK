import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Page } from './users';

/** O `id` é o código numérico, informado no cadastro. */
export interface StateData {
  id: number;
  name: string;
  code: string;
  countryId: number;
}

export interface StateItem extends StateData {
  isActive: boolean;
  countryName: string;
}

export interface StateQuery {
  page: number;
  search: string;
  sort: 'countryName' | 'name' | 'code' | '';
  descending: boolean;
  /** Sem valor, estados de todos os países. */
  countryId?: number;
  /** Sem valor, a API usa 20; o máximo é 100. */
  pageSize?: number;
}

@Injectable({ providedIn: 'root' })
export class States {
  private readonly http = inject(HttpClient);

  list({ page, search, sort, descending, countryId, pageSize }: StateQuery): Observable<Page<StateItem>> {
    let params = new HttpParams({ fromObject: { page, sort, descending } });
    if (countryId) {
      params = params.set('countryId', countryId);
    }
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    return this.http.get<Page<StateItem>>('/api/states', { params });
  }

  get(id: number): Observable<StateItem> {
    return this.http.get<StateItem>(`/api/states/${id}`);
  }

  create(data: StateData): Observable<unknown> {
    return this.http.post('/api/states', data);
  }

  update(id: number, data: StateData): Observable<unknown> {
    return this.http.put(`/api/states/${id}`, data);
  }

  delete(id: number): Observable<unknown> {
    return this.http.delete(`/api/states/${id}`);
  }
}

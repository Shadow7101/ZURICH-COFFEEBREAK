import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Page } from './users';

/** O `id` é o código numérico, informado no cadastro. */
export interface CountryData {
  id: number;
  name: string;
  code: string;
}

export interface CountryItem extends CountryData {
  isActive: boolean;
}

export interface CountryQuery {
  page: number;
  search: string;
  sort: 'name' | 'code' | 'id';
  descending: boolean;
  /** Sem valor, a API usa 20; o máximo é 100. */
  pageSize?: number;
}

@Injectable({ providedIn: 'root' })
export class Countries {
  private readonly http = inject(HttpClient);

  list({ page, search, sort, descending, pageSize }: CountryQuery): Observable<Page<CountryItem>> {
    let params = new HttpParams({ fromObject: { page, sort, descending } });
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    return this.http.get<Page<CountryItem>>('/api/countries', { params });
  }

  get(id: number): Observable<CountryItem> {
    return this.http.get<CountryItem>(`/api/countries/${id}`);
  }

  create(data: CountryData): Observable<unknown> {
    return this.http.post('/api/countries', data);
  }

  update(id: number, data: CountryData): Observable<unknown> {
    return this.http.put(`/api/countries/${id}`, data);
  }

  delete(id: number): Observable<unknown> {
    return this.http.delete(`/api/countries/${id}`);
  }
}

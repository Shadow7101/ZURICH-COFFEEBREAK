import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { Option } from '../Pages/authenticated/catalog/catalog-config';
import { Page } from './users';

export type Row = Record<string, unknown> & { id: string };

/** Chamadas dos cadastros do Coffee Break, que seguem o mesmo formato. */
@Injectable({ providedIn: 'root' })
export class Catalog {
  private readonly http = inject(HttpClient);

  list(url: string, query: Record<string, string | number | boolean>): Observable<Page<Row>> {
    const params = Object.fromEntries(Object.entries(query).filter(([, value]) => value !== ''));
    return this.http.get<Page<Row>>(`/api${url}`, {
      params: new HttpParams({ fromObject: params }),
    });
  }

  get(url: string, id: string): Observable<Record<string, unknown>> {
    return this.http.get<Record<string, unknown>>(`/api${url}/${id}`);
  }

  create(url: string, data: object): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(`/api${url}`, data);
  }

  update(url: string, id: string, data: object): Observable<void> {
    return this.http.put<void>(`/api${url}/${id}`, data);
  }

  delete(url: string, id: string): Observable<void> {
    return this.http.delete<void>(`/api${url}/${id}`);
  }

  /** Listas de seleção: aceita a resposta simples ou paginada (até 100 itens). */
  options(url: string): Observable<Option[]> {
    const params =
      url.startsWith('/api/lookups') || url.includes('/options/') ? '' : '?pageSize=100';
    return this.http
      .get<Option[] | Page<Option>>(url.startsWith('/api') ? url + params : `/api${url}${params}`)
      .pipe(map((result) => (Array.isArray(result) ? result : result.items)));
  }
}

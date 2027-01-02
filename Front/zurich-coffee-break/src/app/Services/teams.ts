import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Page } from './users';

export interface TeamItem {
  isActive: boolean;
  id: string;
  name: string;
  unitName: string;
  createdByName: string;
}

export interface TeamData {
  name: string;
  description: string | null;
  unitId: string;
  /** Versão lida: a alteração precisa devolvê-la. */
  version?: string;
}

export interface TeamDetail extends TeamData {
  unitName: string;
  version: string;
}

export interface TeamQuery {
  page: number;
  pageSize?: number;
  search: string;
  sort: 'name' | 'unitName';
  descending: boolean;
}

@Injectable({ providedIn: 'root' })
export class Teams {
  private readonly http = inject(HttpClient);

  list({ page, search, sort, descending, pageSize }: TeamQuery): Observable<Page<TeamItem>> {
    let params = new HttpParams({ fromObject: { page, sort, descending } });
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    return this.http.get<Page<TeamItem>>('/api/teams', { params });
  }

  get(id: string): Observable<TeamDetail> {
    return this.http.get<TeamDetail>(`/api/teams/${id}`);
  }

  create(data: TeamData): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/teams', data);
  }

  update(id: string, data: TeamData): Observable<void> {
    return this.http.put<void>(`/api/teams/${id}`, data);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/teams/${id}`);
  }
}

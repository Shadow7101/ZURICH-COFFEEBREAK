import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface Country {
  id: number;
  name: string;
  code: string;
  isActive?: boolean;
}

export interface State extends Country {
  countryId: number;
}

@Injectable({ providedIn: 'root' })
export class Locations {
  private readonly http = inject(HttpClient);

  countries(): Observable<Country[]> {
    return this.http.get<Country[]>('/api/lookups/countries');
  }

  states(): Observable<State[]> {
    return this.http.get<State[]>('/api/lookups/states');
  }
}

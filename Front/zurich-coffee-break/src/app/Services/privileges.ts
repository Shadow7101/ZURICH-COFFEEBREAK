import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface PrivilegeData {
  roleId: string;
  resourceId: string;
  securityActionId: number;
  scopeId: number;
  /** Versão lida: a alteração precisa devolvê-la. */
  version?: string;
}

export const ACTIONS = [
  { id: 1, name: 'Listar' },
  { id: 2, name: 'Consultar' },
  { id: 3, name: 'Criar' },
  { id: 4, name: 'Alterar' },
  { id: 5, name: 'Excluir' },
  { id: 6, name: 'Aprovar' },
  { id: 7, name: 'Receber' },
];

export const SCOPES = [
  { id: 1, name: 'Próprios' },
  { id: 2, name: 'Equipe' },
  { id: 3, name: 'Unidade' },
  { id: 4, name: 'Todos' },
];

@Injectable({ providedIn: 'root' })
export class Privileges {
  private readonly http = inject(HttpClient);

  create(data: PrivilegeData): Observable<unknown> {
    return this.http.post('/api/privileges', data);
  }

  update(id: string, data: PrivilegeData): Observable<unknown> {
    return this.http.put(`/api/privileges/${id}`, data);
  }

  delete(id: string): Observable<unknown> {
    return this.http.delete(`/api/privileges/${id}`);
  }
}

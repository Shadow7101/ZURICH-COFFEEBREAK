import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Page } from './users';

export const ORDER_STATUS = [
  { id: 1, name: 'Rascunho' },
  { id: 2, name: 'Aguardando CECO' },
  { id: 3, name: 'Aguardando fornecedor' },
  { id: 5, name: 'Aprovado' },
  { id: 6, name: 'Rejeitado' },
  { id: 7, name: 'Recebido' },
  { id: 9, name: 'Cancelado' },
];

export const APPROVAL_ACTIONS: Record<number, string> = {
  1: 'Submissão',
  2: 'Aprovação CECO',
  3: 'Aprovação do fornecedor',
  4: 'Rejeição',
  5: 'Cancelamento',
  6: 'Recebimento',
};

export interface OrderItemView {
  id: string;
  productId: string;
  productName: string;
  quantity: number;
  maximumQuantity: number | null;
  unitPrice: number;
  totalPrice: number;
  issue: string | null;
}

export interface OrderData {
  title: string;
  description: string | null;
  unitId: string;
  teamId: string | null;
  eventLocationId: string | null;
  supplierId: string | null;
  eventDate: string | null;
  eventStartTime: string | null;
  quantityOfPerson: number | null;
  version?: string;
}

export interface Order extends OrderData {
  id: string;
  number: string;
  status: number;
  unitName: string;
  teamName: string | null;
  eventLocationName: string | null;
  eventAddress: string | null;
  supplierName: string | null;
  totalAmount: number;
  cancellationReason: string | null;
  createdByName: string;
  createdAt: string;
  items: OrderItemView[];
  issues: string[];
  allowedActions: string[];
  version: string;
}

export interface OrderItem {
  id: string;
  number: string;
  title: string;
  status: number;
  eventDate: string | null;
  unitName: string;
  supplierName: string | null;
  itemCount: number;
  totalAmount: number;
  createdByName: string;
  /** Em UTC: a criação, no rascunho; depois, o envio. */
  requestedAt: string;
  version: string;
  /** Só `edit`, `submit` e `cancel`. */
  allowedActions: string[];
}

export interface OrderHistory {
  action: number;
  actorName: string;
  reason: string | null;
  onBehalfOfSupplier: boolean;
  occurredAt: string;
}

export interface OrderOption {
  isActive?: boolean;
  id: string;
  name: string;
  address?: string;
  maxPeople?: number;
  unitPrice?: number;
  quantityPerPerson?: number;
  /** Só nos produtos: vazio quando não há imagem. */
  imageVersion?: string | null;
}

export interface OrderQuery {
  page: number;
  pageSize?: number;
  search: string;
  status: string;
  pendingMyApproval: boolean;
  /** Período pela data do evento (`aaaa-mm-dd`); vazio não filtra. */
  eventFrom: string;
  eventTo: string;
  /** Campo do item. Vazio: ordem padrão da API (sem data primeiro, depois os eventos mais distantes). */
  sort: '' | 'number' | 'title' | 'eventDate' | 'unitName' | 'supplierName' | 'itemCount' | 'totalAmount' | 'status' | 'createdByName' | 'requestedAt';
  descending: boolean;
}

export const money = (value: number) =>
  value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

/** `aaaa-mm-dd` para `dd/mm/aaaa`, sem passar por fuso. */
export const shortDate = (value: string | null) => value?.split('-').reverse().join('/') ?? '';

@Injectable({ providedIn: 'root' })
export class Orders {
  private readonly http = inject(HttpClient);

  list(query: OrderQuery): Observable<Page<OrderItem>> {
    const { page, pageSize, search, status, pendingMyApproval } = query;
    const { eventFrom, eventTo, sort, descending } = query;
    let params = new HttpParams({ fromObject: { page } });
    if (pageSize) {
      params = params.set('pageSize', pageSize);
    }
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    if (status) {
      params = params.set('status', status);
    }
    if (pendingMyApproval) {
      params = params.set('pendingMyApproval', true);
    }
    if (eventFrom) {
      params = params.set('eventFrom', eventFrom);
    }
    if (eventTo) {
      params = params.set('eventTo', eventTo);
    }
    if (sort) {
      params = params.set('sort', sort).set('descending', descending);
    }
    return this.http.get<Page<OrderItem>>('/api/orders', { params });
  }

  get(id: string): Observable<Order> {
    return this.http.get<Order>(`/api/orders/${id}`);
  }

  history(id: string): Observable<OrderHistory[]> {
    return this.http.get<OrderHistory[]>(`/api/orders/${id}/history`);
  }

  pdf(id: string): Observable<Blob> {
    return this.http.get(`/api/orders/${id}/pdf`, { responseType: 'blob' });
  }

  create(data: OrderData): Observable<{ id: string }> {
    return this.http.post<{ id: string }>('/api/orders', data);
  }

  update(id: string, data: OrderData): Observable<void> {
    return this.http.put<void>(`/api/orders/${id}`, data);
  }

  addItem(id: string, productId: string, quantity: number, version: string): Observable<Order> {
    return this.http.post<Order>(`/api/orders/${id}/items`, { productId, quantity, version });
  }

  changeItem(id: string, itemId: string, quantity: number, version: string): Observable<Order> {
    return this.http.put<Order>(`/api/orders/${id}/items/${itemId}`, { quantity, version });
  }

  removeItem(id: string, itemId: string, version: string): Observable<Order> {
    return this.http.delete<Order>(`/api/orders/${id}/items/${itemId}`, { body: { version } });
  }

  act(id: string, action: string, version: string, reason?: string): Observable<void> {
    return this.http.post<void>(`/api/orders/${id}/${action}`, { version, reason });
  }

  clone(id: string): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(`/api/orders/${id}/clone`, {});
  }

  options(list: string, query: Record<string, string> = {}): Observable<OrderOption[]> {
    return this.http.get<OrderOption[]>(`/api/orders/options/${list}`, {
      params: new HttpParams({ fromObject: query }),
    });
  }
}

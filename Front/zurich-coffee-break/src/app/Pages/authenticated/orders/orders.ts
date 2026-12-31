import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounce, EMPTY, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { errorMessage } from '../../../Services/error-message';
import {
  money,
  ORDER_STATUS,
  OrderItem,
  OrderQuery,
  Orders,
  shortDate,
} from '../../../Services/orders';
import { Page } from '../../../Services/users';
import { OrderForm } from './order-form';
import { recordUrl } from '../record-url';
import { TableSkeleton } from '../skeleton/skeleton';

const CREATE = 3;

/**
 * Listagem de pedidos. O endereço diz o que aparece: `/orders` é a listagem, `/orders/new` um pedido
 * novo e `/orders/:id` um pedido (também é o link dos e-mails).
 */
@Component({
  imports: [OrderForm, TableSkeleton],
  selector: 'app-orders',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './orders.html',
})
export class OrdersPage {
  private readonly orders = inject(Orders);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();
  private readonly url = recordUrl();

  protected readonly statuses = ORDER_STATUS;
  protected readonly money = money;
  protected readonly shortDate = shortDate;
  protected readonly query = signal<OrderQuery>({
    page: 1,
    search: '',
    status: '',
    pendingMyApproval: false,
    sort: '',
    descending: false,
  });
  protected readonly columns = [
    { key: 'number', label: 'Número' },
    { key: 'title', label: 'Título' },
    { key: 'eventDate', label: 'Evento' },
    { key: 'unitName', label: 'Unidade' },
    { key: 'supplierName', label: 'Fornecedor' },
    { key: 'itemCount', label: 'Itens' },
    { key: 'totalAmount', label: 'Total' },
    { key: 'status', label: 'Status' },
  ] as const;
  protected readonly result = signal<Page<OrderItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly notice = signal('');
  /** `null`: listagem. Vazio: pedido novo. Um id: pedido aberto. */
  protected readonly editing = signal<string | null>(null);
  protected readonly canCreate = computed(
    () =>
      !this.access.data()?.isSupplier &&
      !!this.access
        .data()
        ?.permissions.some((p) => p.url === '/orders' && p.securityActionId === CREATE),
  );

  constructor() {
    this.reload
      .pipe(
        tap(() => this.loading.set(true)),
        debounce((delay) => timer(delay)),
        switchMap(() =>
          this.orders.list(this.query()).pipe(
            catchError((error: HttpErrorResponse) => {
              this.notice.set(errorMessage(error));
              this.loading.set(false);
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.result.set(result);
        this.loading.set(false);
      });
    // Carrega a listagem sempre que o endereço volta a ela.
    this.url.watch((id) => {
      this.editing.set(id);
      if (id === null) {
        this.reload.next(0);
      }
    });
  }

  protected statusName(status: number): string {
    return ORDER_STATUS.find((item) => item.id === status)?.name ?? '';
  }

  protected change(part: Partial<OrderQuery>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, page: 1, ...part }));
    this.reload.next(delay);
  }

  protected sortBy(sort: OrderQuery['sort']): void {
    const current = this.query();
    this.change({ sort, descending: current.sort === sort && !current.descending });
  }

  /** Busca de novo a página atual, com a mesma busca e os mesmos filtros. */
  protected refresh(): void {
    this.notice.set('');
    this.reload.next(0);
  }

  protected open(id: string): void {
    this.notice.set('');
    this.url.open('/orders', id);
  }

  /** Um pedido foi criado ou clonado. */
  protected opened(id: string): void {
    // O formulário novo sai do histórico: voltar a ele criaria outro pedido.
    this.url.open('/orders', id, this.editing() === '');
  }

  protected close(): void {
    this.url.close('/orders', this.editing() === '');
  }
}

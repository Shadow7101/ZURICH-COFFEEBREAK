import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounce, EMPTY, finalize, Subject, switchMap, tap, timer } from 'rxjs';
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
import { Snackbar } from '../../../Services/snackbar';
import { Page } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { ReasonDialog } from '../reason-dialog/reason-dialog';
import { OrderForm } from './order-form';
import { recordUrl } from '../record-url';
import { TableSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

const CREATE = 3;

/**
 * Listagem de pedidos. O endereço diz o que aparece: `/orders` é a listagem, `/orders/new` um pedido
 * novo e `/orders/:id` um pedido (também é o link dos e-mails).
 */
@Component({
  imports: [PageIcon, ConfirmDialog, DatePipe, OrderForm, ReasonDialog, TableSkeleton],
  selector: 'app-orders',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './orders.html',
})
export class OrdersPage {
  private readonly orders = inject(Orders);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();
  private readonly url = recordUrl();
  private readonly snackbar = inject(Snackbar);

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
    { key: 'createdByName', label: 'Criado por' },
    { key: 'requestedAt', label: 'Criado/enviado em' },
  ] as const;
  protected readonly result = signal<Page<OrderItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly notice = signal('');
  /** Ação pedida numa linha, esperando a confirmação. */
  protected readonly asking = signal<{ action: 'submit' | 'cancel'; order: OrderItem } | null>(null);
  protected readonly pending = signal('');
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

  protected can(order: OrderItem, action: string): boolean {
    return order.allowedActions?.includes(action) ?? false;
  }

  /** Aprovados, rejeitados, recebidos e cancelados só são abertos pela listagem. */
  protected cancellable(order: OrderItem): boolean {
    return [1, 2, 3].includes(order.status) && this.can(order, 'cancel');
  }

  protected ask(action: 'submit' | 'cancel', order: OrderItem): void {
    if (!this.pending()) {
      this.notice.set('');
      this.asking.set({ action, order });
    }
  }

  protected act(reason?: string): void {
    const request = this.asking();
    if (!request) {
      return;
    }
    const { action, order } = request;
    this.asking.set(null);
    this.pending.set(order.id);
    this.orders
      .act(order.id, action, order.version, reason)
      .pipe(finalize(() => this.pending.set('')))
      .subscribe({
        next: () => {
          this.snackbar.show(
            action === 'submit' ? 'Pedido enviado para aprovação.' : 'Pedido cancelado.',
          );
          this.reload.next(0);
        },
        // A linha pode estar desatualizada: relê, mantendo o motivo da recusa na tela.
        error: (error: HttpErrorResponse) => {
          this.notice.set(errorMessage(error));
          this.reload.next(0);
        },
      });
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

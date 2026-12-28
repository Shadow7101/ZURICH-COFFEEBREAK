import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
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

const CREATE = 3;

/** Listagem de pedidos. `/orders/:id` abre direto o pedido (link dos e-mails). */
@Component({
  imports: [OrderForm],
  selector: 'app-orders',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './orders.html',
})
export class OrdersPage {
  private readonly orders = inject(Orders);
  private readonly access = inject(Access);
  private readonly router = inject(Router);
  private readonly reload = new Subject<number>();

  protected readonly statuses = ORDER_STATUS;
  protected readonly money = money;
  protected readonly shortDate = shortDate;
  protected readonly query = signal<OrderQuery>({
    page: 1,
    search: '',
    status: '',
    pendingMyApproval: false,
  });
  protected readonly result = signal<Page<OrderItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly notice = signal('');
  /** `null`: listagem. Vazio: pedido novo. Um id: pedido aberto. */
  protected readonly editing = signal<string | null>(
    inject(ActivatedRoute).snapshot.paramMap.get('id'),
  );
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
    this.reload.next(0);
  }

  protected statusName(status: number): string {
    return ORDER_STATUS.find((item) => item.id === status)?.name ?? '';
  }

  protected change(part: Partial<OrderQuery>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, page: 1, ...part }));
    this.reload.next(delay);
  }

  /** Busca de novo a página atual, com a mesma busca e os mesmos filtros. */
  protected refresh(): void {
    this.notice.set('');
    this.reload.next(0);
  }

  protected open(id: string): void {
    this.notice.set('');
    this.editing.set(id);
  }

  protected close(): void {
    this.editing.set(null);
    this.router.navigateByUrl('/orders');
    this.reload.next(0);
  }
}

import { NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, map, Observable, of, switchMap } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import {
  APPROVAL_ACTIONS,
  money,
  Order,
  OrderData,
  OrderHistory,
  OrderItemView,
  OrderOption,
  ORDER_STATUS,
  Orders,
  shortDate,
} from '../../../Services/orders';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { MenuButton, MenuOption } from '../menu-button/menu-button';
import { ReasonDialog } from '../reason-dialog/reason-dialog';
import { SplitButton } from '../split-button/split-button';
import { ItemChoice, ItemDialog } from './item-dialog';
import { MaskedField } from './masked-field';
import { OrderSteps } from './order-steps';
import { Snackbar } from '../../../Services/snackbar';
import { FormSkeleton, Skeleton, TableSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

type Ask = 'discard' | 'submit' | 'approve' | 'reject' | 'receive' | 'cancel' | 'clone' | null;

/** Um pedido: edição do rascunho, itens, decisões e histórico. */
@Component({
  imports: [
    PageIcon, NgTemplateOutlet,
    ReactiveFormsModule,
    ConfirmDialog,
    ReasonDialog,
    ItemDialog,
    MaskedField,
    SplitButton,
    MenuButton,
    OrderSteps,
    FormSkeleton,
    Skeleton,
    TableSkeleton,
  ],
  selector: 'app-order-form',
  styleUrls: ['../content.css', '../list.css', '../form.css'],
  styles: `
    .lado-a-lado {
      grid-column: 1 / -1;
      display: flex;
      flex-wrap: wrap;
      gap: 0 1rem;
    }
    .lado-a-lado .campo {
      flex: 1 1 7rem;
    }
    .titulo .comandos {
      flex-wrap: wrap;
    }
    /* Detalhes em 2/3 e histórico em 1/3; em telas estreitas, um sob o outro. */
    .resumo {
      display: grid;
      grid-template-columns: minmax(0, 2fr) minmax(0, 1fr);
      gap: 1rem;
    }
    @media (max-width: 60rem) {
      .resumo {
        grid-template-columns: minmax(0, 1fr);
      }
    }
    .cartao {
      padding: 1.5rem;
      background: var(--cor-cartao);
      border: 1px solid var(--cor-borda);
      border-radius: var(--raio-controle);
    }
    .cartao h2 {
      margin: 0 0 0.25rem;
      font-size: 1.125rem;
    }
    .cartao p {
      margin: 0;
    }
    dl {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(12rem, 1fr));
      gap: 1.25rem;
      margin: 1.25rem 0 0;
    }
    dt {
      font-size: 0.8125rem;
      color: var(--cor-texto-suave);
    }
    dd {
      margin: 0.125rem 0 0;
      font-weight: 500;
    }
    dd.suave {
      font-size: 0.875rem;
      font-weight: 400;
    }
    .destaque {
      font-size: 1.25rem;
      font-weight: 700;
    }
    .largo {
      grid-column: span 2;
    }
    .inteiro {
      grid-column: 1 / -1;
    }
    @media (max-width: 30rem) {
      .largo {
        grid-column: auto;
      }
    }
    .linha-do-tempo {
      margin: 1rem 0 0;
      padding: 0;
      list-style: none;
    }
    .linha-do-tempo li {
      position: relative;
      display: grid;
      padding: 0 0 1.25rem 1.5rem;
    }
    .linha-do-tempo li::before {
      position: absolute;
      top: 0.35rem;
      left: 0;
      width: 0.625rem;
      height: 0.625rem;
      content: '';
      background: var(--cor-primaria);
      border-radius: 50%;
    }
    .linha-do-tempo li:not(:last-child)::after {
      position: absolute;
      top: 1.2rem;
      bottom: 0.1rem;
      left: 0.28rem;
      width: 1px;
      content: '';
      background: var(--cor-borda);
    }
    input[readonly] {
      background: var(--cor-fundo);
      color: var(--cor-texto-suave);
    }
    .botoes {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem;
      margin-top: 1.5rem;
    }
  `,
  templateUrl: './order-form.html',
})
export class OrderForm implements OnInit {
  private readonly orders = inject(Orders);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Vazio para um pedido novo. */
  readonly orderId = input('');
  /** Um pedido foi criado ou clonado: a tela passa a mostrá-lo. */
  readonly opened = output<string>();
  readonly closed = output<void>();

  protected readonly money = money;
  protected readonly shortDate = shortDate;
  protected readonly approvalActions = APPROVAL_ACTIONS;

  protected readonly form = this.formBuilder.group({
    title: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(120)]],
    description: ['', Validators.maxLength(2000)],
    unitId: ['', Validators.required],
    teamId: [''],
    eventLocationId: [''],
    supplierId: [''],
    eventDate: [''],
    eventStartTime: [''],
    quantityOfPerson: this.formBuilder.control<number | null>(null, [
      Validators.min(1),
      Validators.max(100000),
    ]),
  });

  protected readonly order = signal<Order | null>(null);
  protected readonly history = signal<OrderHistory[]>([]);
  protected readonly historyLoaded = signal(false);
  protected readonly units = signal<OrderOption[]>([]);
  protected readonly teams = signal<OrderOption[]>([]);
  protected readonly locations = signal<OrderOption[]>([]);
  protected readonly suppliers = signal<OrderOption[]>([]);
  protected readonly products = signal<OrderOption[]>([]);
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly downloading = signal(false);
  protected readonly asking = signal<Ask>(null);
  /** Modal de item aberto: `item` nulo para incluir um novo. */
  protected readonly itemDialog = signal<{ item: OrderItemView | null } | null>(null);
  protected readonly removing = signal<OrderItemView | null>(null);
  protected readonly notice = signal('');
  private readonly snackbar = inject(Snackbar);

  ngOnInit(): void {
    const id = this.orderId();
    if (id) {
      this.load(id);
    } else {
      this.loadOptions('units').subscribe((units) => this.units.set(units));
      this.ready.set(true);
    }
  }

  protected can(action: string): boolean {
    return !!this.order()?.allowedActions.includes(action);
  }

  protected editable(): boolean {
    return !this.orderId() || this.can('edit');
  }

  /** Ações do menu "Mais" do rascunho: só as que o usuário pode usar. */
  protected moreOptions(): MenuOption[] {
    const options: (MenuOption & { id: NonNullable<Ask> })[] = [
      { id: 'submit', label: 'Enviar para aprovação' },
      { id: 'cancel', label: 'Cancelar', danger: true },
      { id: 'clone', label: 'Clonar' },
    ];
    return options.filter((option) => this.can(option.id));
  }

  protected ask(action: string): void {
    this.asking.set(action as Ask);
  }

  protected statusName(status: number): string {
    return ORDER_STATUS.find((item) => item.id === status)?.name ?? '';
  }

  protected when(value: string): string {
    // A API grava em UTC e devolve sem o sufixo.
    return new Date(value.endsWith('Z') ? value : `${value}Z`).toLocaleString('pt-BR');
  }

  protected location(): OrderOption | undefined {
    return this.locations().find((x) => x.id === this.form.controls.eventLocationId.value);
  }

  /** Trocar de unidade descarta equipe e local, que pertencem a ela. */
  protected unitChanged(): void {
    this.form.patchValue({ teamId: '', eventLocationId: '' });
    this.loadUnitLists(this.form.controls.unitId.value);
  }

  /** Os itens só podem ser mexidos com o fornecedor escolhido e já salvo. */
  protected itemsReady(): boolean {
    const order = this.order();
    return !!order?.supplierId && order.supplierId === this.form.controls.supplierId.value;
  }

  /** Se o salvamento em andamento deve voltar à lista; vale também após a confirmação de troca. */
  private closeAfterSave = false;

  protected save(close = false): void {
    this.closeAfterSave = close;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.notice.set('Confira o título, a unidade, a data, a hora e os participantes.');
      return;
    }
    const order = this.order();
    const value = this.data();
    // Trocar de fornecedor apaga os itens: pede confirmação.
    if (order?.items.length && order.supplierId !== value.supplierId) {
      this.asking.set('discard');
      return;
    }
    this.persist();
  }

  protected persist(): void {
    this.asking.set(null);
    const id = this.orderId();
    if (!id) {
      this.run(this.orders.create(this.data()), (result) => {
        this.snackbar.show('Pedido criado.');
        if (this.closeAfterSave) {
          this.closed.emit();
        } else {
          this.opened.emit(result.id);
        }
      });
      return;
    }
    this.run(this.orders.update(id, this.data()), () => {
      this.snackbar.show('Rascunho salvo.');
      if (this.closeAfterSave) {
        this.closed.emit();
        return;
      }
      this.load(id);
    });
  }

  protected submit(): void {
    this.asking.set(null);
    if (this.form.dirty && this.form.invalid) {
      this.form.markAllAsTouched();
      this.notice.set('Confira o título, a unidade, a data, a hora e os participantes.');
      return;
    }
    const id = this.orderId();
    // Grava o que está na tela e submete a versão resultante.
    const saved: Observable<string> = this.form.dirty
      ? this.orders.update(id, this.data()).pipe(
          switchMap(() => this.orders.get(id)),
          map((order) => order.version),
        )
      : of(this.order()!.version);
    this.run(
      saved.pipe(switchMap((version) => this.orders.act(id, 'submit', version))),
      () => {
        this.snackbar.show('Pedido enviado para aprovação.');
        this.load(id);
      },
      () => this.load(id),
    );
  }

  protected decide(action: 'approve' | 'reject' | 'receive' | 'cancel', reason?: string): void {
    this.asking.set(null);
    const id = this.orderId();
    this.run(this.orders.act(id, action, this.order()!.version, reason), () => {
      this.snackbar.show(
        {
          approve: 'Pedido aprovado.',
          reject: 'Pedido rejeitado.',
          receive: 'Recebimento confirmado.',
          cancel: 'Pedido cancelado.',
        }[action],
      );
      this.load(id);
    });
  }

  protected downloadPdf(): void {
    const { id, number } = this.order()!;
    this.notice.set('');
    this.downloading.set(true);
    this.orders
      .pdf(id)
      .pipe(finalize(() => this.downloading.set(false)))
      .subscribe({
        next: (file) => {
          const url = URL.createObjectURL(file);
          const link = document.createElement('a');
          link.href = url;
          link.download = `${number}.pdf`;
          link.click();
          // Revogar no mesmo instante pode cancelar o download em alguns navegadores.
          setTimeout(() => URL.revokeObjectURL(url), 1000);
        },
        // Com resposta em blob o corpo do erro não é legível: mensagem própria.
        error: () => this.notice.set('Não foi possível gerar o PDF. Tente novamente.'),
      });
  }

  protected clone(): void {
    this.asking.set(null);
    this.run(this.orders.clone(this.orderId()), (result) => {
      this.snackbar.show('Pedido clonado.');
      this.opened.emit(result.id);
    });
  }

  protected openItem(item: OrderItemView | null): void {
    this.notice.set('');
    this.itemDialog.set({ item });
  }

  protected closeItem(): void {
    this.notice.set('');
    this.itemDialog.set(null);
  }

  protected saveItem({ productId, quantity }: ItemChoice): void {
    const item = this.itemDialog()?.item;
    if (item && item.quantity === quantity) {
      this.closeItem();
      return;
    }
    const { version } = this.order()!;
    const call = item
      ? this.orders.changeItem(this.orderId(), item.id, quantity, version)
      : this.orders.addItem(this.orderId(), productId, quantity, version);
    this.run(call, (order) => {
      this.order.set(order);
      this.itemDialog.set(null);
      this.snackbar.show(item ? 'Item atualizado.' : 'Item adicionado.');
    });
  }

  protected askRemove(item: OrderItemView): void {
    this.notice.set('');
    this.removing.set(item);
  }

  protected removeItem(item: OrderItemView): void {
    this.removing.set(null);
    this.run(this.orders.removeItem(this.orderId(), item.id, this.order()!.version), (order) => {
      this.order.set(order);
      this.snackbar.show('Item removido.');
    });
  }

  private data(): OrderData {
    const value = this.form.getRawValue();
    return {
      title: value.title,
      description: value.description || null,
      unitId: value.unitId,
      teamId: value.teamId || null,
      eventLocationId: value.eventLocationId || null,
      supplierId: value.supplierId || null,
      eventDate: value.eventDate || null,
      eventStartTime: value.eventStartTime ? `${value.eventStartTime}:00` : null,
      quantityOfPerson: value.quantityOfPerson || null,
      version: this.order()?.version,
    };
  }

  private run<T>(call: Observable<T>, next: (result: T) => void, failed?: () => void): void {
    if (this.pending()) {
      return;
    }
    this.notice.set('');
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next,
      error: (error: HttpErrorResponse) => {
        this.notice.set(errorMessage(error));
        failed?.();
      },
    });
  }

  private load(id: string): void {
    this.orders.get(id).subscribe({
      next: (order) => {
        this.order.set(order);
        this.form.reset({
          title: order.title,
          description: order.description ?? '',
          unitId: order.unitId,
          teamId: order.teamId ?? '',
          eventLocationId: order.eventLocationId ?? '',
          supplierId: order.supplierId ?? '',
          eventDate: order.eventDate ?? '',
          eventStartTime: order.eventStartTime?.slice(0, 5) ?? '',
          quantityOfPerson: order.quantityOfPerson,
        });
        if (order.allowedActions.includes('edit')) {
          this.loadOptions('units').subscribe((units) => this.units.set(units));
          this.loadUnitLists(order.unitId);
          if (order.supplierId) {
            this.loadOptions('products', { supplierId: order.supplierId }).subscribe((products) =>
              this.products.set(products),
            );
          }
        }
        this.ready.set(true);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
    this.orders
      .history(id)
      .pipe(catchError(() => of<OrderHistory[]>([])))
      .subscribe((history) => {
        this.history.set(history);
        this.historyLoaded.set(true);
      });
  }

  private loadUnitLists(unitId: string): void {
    this.teams.set([]);
    this.locations.set([]);
    this.suppliers.set([]);
    if (!unitId) {
      return;
    }
    this.loadOptions('teams', { unitId }).subscribe((list) => this.teams.set(list));
    this.loadOptions('event-locations', { unitId }).subscribe((list) => this.locations.set(list));
    this.loadOptions('suppliers', { unitId }).subscribe((list) => this.suppliers.set(list));
  }

  private loadOptions(list: string, query: Record<string, string> = {}): Observable<OrderOption[]> {
    return this.orders.options(list, query).pipe(
      catchError((error: HttpErrorResponse) => {
        this.notice.set(errorMessage(error));
        return of<OrderOption[]>([]);
      }),
    );
  }
}

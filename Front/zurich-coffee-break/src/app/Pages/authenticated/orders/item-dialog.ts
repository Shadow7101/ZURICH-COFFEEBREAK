import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  input,
  linkedSignal,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { money, OrderItemView, OrderOption } from '../../../Services/orders';

export interface ItemChoice {
  productId: string;
  quantity: number;
}

/** Modal para incluir um item no pedido ou alterar a quantidade de um que já está nele. */
@Component({
  selector: 'app-item-dialog',
  styleUrls: ['../confirm-dialog/confirm-dialog.css'],
  styles: `
    dialog.item {
      width: min(100% - 2rem, 42rem);
    }
    /* Campos à esquerda e a imagem do produto à direita. */
    .corpo {
      display: grid;
      grid-template-columns: minmax(0, 1fr) 15rem;
      align-items: start;
      gap: 1.5rem;
    }
    figure {
      display: grid;
      place-items: center;
      aspect-ratio: 1;
      margin: 0 0 1rem;
      overflow: hidden;
      text-align: center;
      color: var(--cor-texto-suave);
      border: 1px dashed var(--cor-borda-campo);
      border-radius: var(--raio-controle);
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: contain;
    }
    @media (max-width: 36rem) {
      .corpo {
        grid-template-columns: minmax(0, 1fr);
      }
      figure {
        width: min(100%, 12rem);
        justify-self: center;
      }
    }
    .campo {
      display: grid;
      gap: 0.375rem;
      margin-bottom: 1rem;
    }
    label {
      font-weight: 500;
    }
    select,
    input {
      width: 100%;
      padding: 0.5rem 0.75rem;
      font: inherit;
      color: inherit;
      background: var(--cor-cartao);
      border: 1px solid var(--cor-borda-campo);
      border-radius: var(--raio-controle);
    }
    dl {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem 2rem;
      margin: 0 0 1rem;
    }
    dt {
      font-size: 0.875rem;
      color: var(--cor-texto-suave);
    }
    dd {
      margin: 0;
      font-weight: 600;
    }
    small {
      color: var(--cor-texto-suave);
    }
    .erro {
      color: var(--cor-erro);
    }
    .confirmar:disabled {
      opacity: 0.5;
      cursor: default;
    }
  `,
  template: `
    <dialog #dialog class="item" aria-labelledby="item-titulo" (cancel)="dismiss($event)">
      <h2 id="item-titulo">{{ item() ? 'Editar quantidade' : 'Adicionar item' }}</h2>
      <form (submit)="confirm($event)" novalidate>
        <div class="corpo">
          <div>
            @if (item(); as current) {
              <p>{{ current.productName }}</p>
            } @else {
              <div class="campo">
                <label for="item-produto">Produto</label>
                <select id="item-produto" autofocus (change)="productId.set($any($event.target).value)">
                  <option value="">Selecione o produto</option>
                  @for (option of products(); track option.id) {
                    <option [value]="option.id">{{ option.name }}</option>
                  }
                </select>
              </div>
            }

            @if (item() || product()) {
              <dl>
                <div>
                  <dt>Preço unitário</dt>
                  <dd>{{ money(unitPrice()) }}</dd>
                </div>
                <div>
                  <dt>Quantidade por pessoa</dt>
                  <dd>{{ product()?.quantityPerPerson ?? '—' }}</dd>
                </div>
              </dl>
            }

            <div class="campo">
              <label for="item-quantidade">Quantidade</label>
              <input
                id="item-quantidade"
                type="number"
                min="1"
                step="1"
                [value]="quantity()"
                (input)="quantity.set($any($event.target).value)"
              />
              @if (maximum(); as limit) {
                <small>Máximo para este pedido: {{ limit }}</small>
              }
            </div>

            @if (error()) {
              <p class="erro" role="alert">{{ error() }}</p>
            }
          </div>

          <figure>
            @if (image(); as url) {
              <img [src]="url" [alt]="'Imagem de ' + product()!.name" />
            } @else if (item() || product()) {
              <span>Sem imagem</span>
            } @else {
              <span>Escolha um produto para ver a imagem.</span>
            }
          </figure>
        </div>

        <div class="botoes">
          <button type="button" class="cancelar" (click)="cancelled.emit()">Cancelar</button>
          <button type="submit" class="confirmar" [disabled]="!valid() || pending()">
            {{ item() ? 'Salvar' : 'Adicionar' }}
          </button>
        </div>
      </form>
    </dialog>
  `,
})
export class ItemDialog {
  /** O item em alteração; `null` para incluir um novo. */
  readonly item = input<OrderItemView | null>(null);
  readonly products = input<OrderOption[]>([]);
  /** Participantes gravados no pedido, para mostrar o limite do produto escolhido. */
  readonly participants = input<number | null | undefined>(null);
  /** Recusa da API: o modal continua aberto para a correção. */
  readonly error = input('');
  readonly pending = input(false);
  readonly confirmed = output<ItemChoice>();
  readonly cancelled = output<void>();

  protected readonly money = money;
  protected readonly productId = signal('');
  /** Na inclusão, sugere um por participante; o usuário pode alterar. */
  protected readonly quantity = linkedSignal(() =>
    String(this.item()?.quantity ?? this.participants() ?? ''),
  );
  /** O produto escolhido ou, na alteração, o do item. */
  protected readonly product = computed(() => {
    const id = this.item()?.productId ?? this.productId();
    return this.products().find((x) => x.id === id);
  });
  protected readonly image = computed(() => {
    const product = this.product();
    return product?.imageVersion
      ? `/api/orders/options/products/${product.id}/image?v=${encodeURIComponent(product.imageVersion)}`
      : null;
  });
  protected readonly unitPrice = computed(
    () => this.item()?.unitPrice ?? this.product()?.unitPrice ?? 0,
  );
  protected readonly maximum = computed(() => {
    const item = this.item();
    if (item) {
      return item.maximumQuantity;
    }
    return (this.product()?.quantityPerPerson ?? 0) * (this.participants() ?? 0) || null;
  });
  protected readonly valid = computed(() => {
    const amount = Number(this.quantity());
    return !!(this.item() || this.productId()) && Number.isInteger(amount) && amount >= 1;
  });

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    afterNextRender(() => {
      const element = this.dialog().nativeElement;
      // O ambiente de testes (jsdom) não implementa showModal.
      if (element.showModal) {
        element.showModal();
      } else {
        element.setAttribute('open', '');
      }
    });
  }

  protected confirm(event: Event): void {
    event.preventDefault();
    if (this.valid() && !this.pending()) {
      this.confirmed.emit({
        productId: this.item()?.productId ?? this.productId(),
        quantity: Number(this.quantity()),
      });
    }
  }

  protected dismiss(event: Event): void {
    event.preventDefault();
    this.cancelled.emit();
  }
}

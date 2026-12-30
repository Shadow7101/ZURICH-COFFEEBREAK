import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';

/** Mesmo mínimo exigido pela API. */
const MINIMUM = 10;
const MAXIMUM = 255;

/** Confirmação com justificativa (10 a 255 caracteres) ou, com `optional`, uma observação livre. */
@Component({
  selector: 'app-reason-dialog',
  styleUrls: ['../confirm-dialog/confirm-dialog.css'],
  styles: `
    textarea {
      width: 100%;
      margin-top: 0.375rem;
      padding: 0.5rem;
      font: inherit;
    }
    .contador {
      display: block;
      margin-top: 0.25rem;
      text-align: right;
      color: var(--cor-link); /* azul: suficiente */
    }
    .contador.insuficiente {
      color: var(--cor-erro);
    }
    .botoes {
      margin-top: 1.25rem;
    }
  `,
  template: `
    <dialog #dialog aria-labelledby="justificativa-titulo" (cancel)="dismiss($event)">
      <h2 id="justificativa-titulo">{{ heading() }}</h2>
      @if (message()) {
        <p>{{ message() }}</p>
      }
      <label for="justificativa">
        {{ optional() ? 'Observação (opcional)' : 'Justificativa (ao menos ' + minimum + ' caracteres)' }}
      </label>
      <textarea
        id="justificativa"
        rows="4"
        [attr.maxlength]="maximum"
        autofocus
        [attr.aria-describedby]="optional() ? null : 'justificativa-contador'"
        [value]="reason()"
        (input)="reason.set($any($event.target).value)"
      ></textarea>
      @if (!optional()) {
        <small
          id="justificativa-contador"
          class="contador"
          aria-live="polite"
          [class.insuficiente]="length() < minimum"
        >
          @if (length() < minimum) {
            {{ length() }} / {{ minimum }} caracteres
          } @else {
            {{ available() }}
            {{ available() === 1 ? 'caractere disponível' : 'caracteres disponíveis' }}
          }
        </small>
      }
      <div class="botoes">
        <button type="button" class="cancelar" (click)="cancelled.emit()">Voltar</button>
        <button
          type="button"
          class="confirmar"
          [class.perigo]="danger()"
          [disabled]="!optional() && length() < minimum"
          (click)="confirmed.emit(reason().trim())"
        >
          {{ action() }}
        </button>
      </div>
    </dialog>
  `,
})
export class ReasonDialog {
  readonly heading = input.required<string>();
  readonly action = input.required<string>();
  readonly message = input('');
  readonly optional = input(false);
  readonly danger = input(true);
  readonly confirmed = output<string>();
  readonly cancelled = output<void>();
  protected readonly reason = signal('');
  protected readonly minimum = MINIMUM;
  /** Espaços nas pontas não contam, como na API. */
  protected readonly length = computed(() => this.reason().trim().length);
  protected readonly maximum = MAXIMUM;
  /** Conta tudo o que foi digitado, como o `maxlength`: chega a zero quando o campo trava. */
  protected readonly available = computed(() => Math.max(MAXIMUM - this.reason().length, 0));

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

  protected dismiss(event: Event): void {
    event.preventDefault();
    this.cancelled.emit();
  }
}

import {
  afterNextRender,
  Component,
  ElementRef,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';

/** Confirmação com justificativa (10 a 2000 caracteres) ou, com `optional`, uma observação livre. */
@Component({
  selector: 'app-reason-dialog',
  styleUrls: ['../confirm-dialog/confirm-dialog.css'],
  styles: 'textarea { width: 100%; margin: 0.375rem 0 1.25rem; padding: 0.5rem; font: inherit; }',
  template: `
    <dialog #dialog aria-labelledby="justificativa-titulo" (cancel)="dismiss($event)">
      <h2 id="justificativa-titulo">{{ heading() }}</h2>
      @if (message()) {
        <p>{{ message() }}</p>
      }
      <label for="justificativa">
        {{ optional() ? 'Observação (opcional)' : 'Justificativa (ao menos 10 caracteres)' }}
      </label>
      <textarea
        id="justificativa"
        rows="4"
        maxlength="2000"
        autofocus
        [value]="reason()"
        (input)="reason.set($any($event.target).value)"
      ></textarea>
      <div class="botoes">
        <button type="button" class="cancelar" (click)="cancelled.emit()">Voltar</button>
        <button
          type="button"
          class="confirmar"
          [class.perigo]="danger()"
          [disabled]="!optional() && reason().trim().length < 10"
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

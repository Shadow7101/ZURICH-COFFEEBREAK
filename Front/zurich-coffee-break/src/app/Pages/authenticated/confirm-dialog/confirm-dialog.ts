import { afterNextRender, Component, ElementRef, input, output, viewChild } from '@angular/core';

/** Confirmação modal. Aparece enquanto está no template. */
@Component({
  selector: 'app-confirm-dialog',
  styleUrl: './confirm-dialog.css',
  templateUrl: './confirm-dialog.html',
})
export class ConfirmDialog {
  readonly heading = input.required<string>();
  readonly message = input.required<string>();
  readonly action = input.required<string>();
  /** Ação destrutiva: o botão de confirmação fica vermelho. */
  readonly danger = input(false);
  readonly confirmed = output<void>();
  readonly cancelled = output<void>();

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

  /** Esc fecha pelo mesmo caminho do botão Cancelar. */
  protected dismiss(event: Event): void {
    event.preventDefault();
    this.cancelled.emit();
  }
}

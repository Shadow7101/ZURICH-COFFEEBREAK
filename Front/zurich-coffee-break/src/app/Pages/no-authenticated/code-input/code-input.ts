import {
  afterNextRender,
  Component,
  ElementRef,
  linkedSignal,
  model,
  viewChildren,
} from '@angular/core';

const LENGTH = 6;

/** Código numérico em uma caixa por dígito, com avanço automático e suporte a colar. */
@Component({
  selector: 'app-code-input',
  styleUrl: './code-input.css',
  template: `
    <div class="caixas" role="group" aria-label="Código de verificação">
      @for (digit of digits(); track $index) {
        <input
          #box
          type="text"
          inputmode="numeric"
          [attr.autocomplete]="$index === 0 ? 'one-time-code' : 'off'"
          [attr.aria-label]="'Dígito ' + ($index + 1) + ' de ' + digits().length"
          [value]="digit"
          (focus)="box.select()"
          (input)="type($index, box)"
          (keydown.backspace)="erase($index, $event)"
          (paste)="paste($event)"
        />
      }
    </div>
  `,
})
export class CodeInput {
  /** Os dígitos informados. Está completo quando tem 6 caracteres. */
  readonly value = model('');

  private readonly boxes = viewChildren<ElementRef<HTMLInputElement>>('box');

  // Mantém as posições vazias enquanto se digita; um valor vindo de fora redistribui os dígitos.
  protected readonly digits = linkedSignal<string, string[]>({
    source: this.value,
    computation: (value, previous) =>
      previous && previous.value.join('') === value
        ? previous.value
        : Array.from({ length: LENGTH }, (_, i) => value[i] ?? ''),
  });

  constructor() {
    afterNextRender(() => this.focus(0));
  }

  protected type(index: number, box: HTMLInputElement): void {
    const numbers = box.value.replace(/\D/g, '');
    this.fill(index, numbers);
    box.value = this.digits()[index];
    if (numbers) {
      this.focus(Math.min(index + numbers.length, LENGTH - 1));
    }
  }

  protected erase(index: number, event: Event): void {
    if (!this.digits()[index] && index > 0) {
      event.preventDefault();
      this.fill(index - 1, '');
      this.focus(index - 1);
    }
  }

  protected paste(event: ClipboardEvent): void {
    event.preventDefault();
    const numbers = (event.clipboardData?.getData('text') ?? '')
      .replace(/\D/g, '')
      .slice(0, LENGTH);
    if (numbers) {
      this.fill(0, numbers);
      this.focus(Math.min(numbers.length, LENGTH - 1));
    }
  }

  private fill(index: number, numbers: string): void {
    const digits = [...this.digits()];
    if (!numbers) {
      digits[index] = '';
    }
    [...numbers].slice(0, LENGTH - index).forEach((n, i) => (digits[index + i] = n));
    this.digits.set(digits);
    this.value.set(digits.join(''));
  }

  private focus(index: number): void {
    this.boxes()[index]?.nativeElement.focus();
  }
}

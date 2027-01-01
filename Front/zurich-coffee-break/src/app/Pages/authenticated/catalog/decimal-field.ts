import { Component, forwardRef, input, signal } from '@angular/core';
import {
  AbstractControl,
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
} from '@angular/forms';

/** O ponto digitado vira vírgula; ficam só os dígitos e uma vírgula. */
export function maskDecimal(raw: string): string {
  // Num valor colado como "1.234,56", o ponto separa milhares.
  const text = raw.includes(',') ? raw.replace(/\./g, '') : raw.replace(/\./g, ',');
  const [whole, ...rest] = text.replace(/[^\d,]/g, '').split(',');
  return rest.length ? `${whole},${rest.join('')}` : whole;
}

/** Valor para a API; `null` se vazio, sem dígitos ou com mais de 2 casas decimais. */
export function parseDecimal(text: string): number | null {
  return /^(?=,?\d)\d*(,\d{0,2})?$/.test(text) ? Number(text.replace(',', '.')) : null;
}

/**
 * Valor com vírgula decimal. O `type="number"` do navegador não serve: o separador dele depende do
 * idioma do navegador.
 */
@Component({
  selector: 'app-decimal-field',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => DecimalField), multi: true },
    { provide: NG_VALIDATORS, useExisting: forwardRef(() => DecimalField), multi: true },
  ],
  styles: `
    input {
      width: 100%;
      padding: 0.5rem 0.75rem;
      font: inherit;
      color: inherit;
      background: transparent;
      border: 1px solid var(--cor-borda-campo);
      border-radius: var(--raio-controle);
    }
    input:focus-visible {
      outline: 2px solid var(--cor-link);
      outline-offset: 2px;
    }
  `,
  template: `
    <input
      type="text"
      inputmode="decimal"
      autocomplete="off"
      [id]="inputId()"
      [value]="text()"
      [disabled]="disabled()"
      (input)="typed($any($event.target))"
      (blur)="left()"
    />
  `,
})
export class DecimalField implements ControlValueAccessor, Validator {
  readonly inputId = input.required<string>();

  protected readonly text = signal('');
  protected readonly disabled = signal(false);

  private changed: (value: number | null) => void = () => {};
  private touched: () => void = () => {};

  writeValue(value: number | string | null): void {
    this.text.set(
      value === null || value === '' ? '' : Number(value).toFixed(2).replace('.', ','),
    );
  }

  registerOnChange(fn: (value: number | null) => void): void {
    this.changed = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.touched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
  }

  /** Texto que não é um valor invalida o formulário, para não ser gravado como campo vazio. */
  validate(_: AbstractControl): ValidationErrors | null {
    return this.text() && parseDecimal(this.text()) === null ? { formato: true } : null;
  }

  protected typed(element: HTMLInputElement): void {
    // Mantém o cursor no lugar, mesmo editando no meio do texto.
    const caret = maskDecimal(element.value.slice(0, element.selectionStart ?? 0)).length;
    element.value = maskDecimal(element.value);
    element.setSelectionRange(caret, caret);
    this.text.set(element.value);
    this.changed(parseDecimal(element.value));
  }

  protected left(): void {
    const value = parseDecimal(this.text());
    if (value !== null) {
      this.writeValue(value);
    }
    this.touched();
  }
}

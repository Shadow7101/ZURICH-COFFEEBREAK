import { Component, forwardRef, input, signal } from '@angular/core';
import {
  AbstractControl,
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
} from '@angular/forms';

/** `00000000000` para `000.000.000-00`, à medida que se digita. */
export function formatCpf(digits: string): string {
  return digits
    .replace(/^(\d{3})(\d)/, '$1.$2')
    .replace(/^(\d{3}\.\d{3})(\d)/, '$1.$2')
    .replace(/^(\d{3}\.\d{3}\.\d{3})(\d)/, '$1-$2');
}

/** A mesma regra da API: 11 dígitos, não todos iguais, com os verificadores corretos. */
export function isValidCpf(digits: string): boolean {
  if (!/^\d{11}$/.test(digits) || /^(\d)\1{10}$/.test(digits)) {
    return false;
  }
  const check = (length: number) => {
    let sum = 0;
    for (let i = 0; i < length; i++) {
      sum += Number(digits[i]) * (length + 1 - i);
    }
    return ((sum * 10) % 11) % 10;
  };
  return check(9) === Number(digits[9]) && check(10) === Number(digits[10]);
}

/** Campo de CPF com máscara. O controle recebe e devolve só os dígitos. */
@Component({
  selector: 'app-cpf-field',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => CpfField), multi: true },
    { provide: NG_VALIDATORS, useExisting: forwardRef(() => CpfField), multi: true },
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
      inputmode="numeric"
      autocomplete="off"
      maxlength="14"
      placeholder="000.000.000-00"
      [id]="inputId()"
      [value]="text()"
      [disabled]="disabled()"
      (input)="typed($any($event.target))"
      (blur)="touched()"
    />
  `,
})
export class CpfField implements ControlValueAccessor, Validator {
  readonly inputId = input.required<string>();

  protected readonly text = signal('');
  protected readonly disabled = signal(false);
  private changed: (value: string) => void = () => {};
  protected touched: () => void = () => {};

  writeValue(value: string | null): void {
    this.text.set(formatCpf(value ?? ''));
  }

  registerOnChange(fn: (value: string) => void): void {
    this.changed = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.touched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
  }

  /** Campo vazio é aceito: a obrigatoriedade é do formulário. */
  validate(control: AbstractControl): ValidationErrors | null {
    return !control.value || isValidCpf(control.value) ? null : { cpf: true };
  }

  protected typed(element: HTMLInputElement): void {
    const digits = element.value.replace(/\D/g, '').slice(0, 11);
    element.value = formatCpf(digits);
    this.text.set(element.value);
    this.changed(digits);
  }
}

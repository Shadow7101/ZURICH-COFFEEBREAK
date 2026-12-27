import { Component, ElementRef, forwardRef, input, signal, viewChild } from '@angular/core';
import {
  AbstractControl,
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
} from '@angular/forms';

export type MaskKind = 'date' | 'time';

const MASKS = {
  date: {
    separator: '/',
    groups: [2, 2, 4],
    placeholder: 'dd/mm/aaaa',
    picker: 'Abrir calendário',
  },
  time: { separator: ':', groups: [2, 2], placeholder: 'hh:mm', picker: 'Abrir relógio' },
};

/** Só os dígitos, com o separador entre os grupos à medida que se digita. */
export function applyMask(kind: MaskKind, raw: string): string {
  const { separator, groups } = MASKS[kind];
  const digits = raw.replace(/\D/g, '');
  const parts: string[] = [];
  let start = 0;
  for (const size of groups) {
    if (start >= digits.length) {
      break;
    }
    parts.push(digits.slice(start, start + size));
    start += size;
  }
  return parts.join(separator);
}

/** Texto digitado para o valor da API (`aaaa-mm-dd` ou `hh:mm`); vazio se incompleto ou inexistente. */
export function parseMask(kind: MaskKind, text: string): string {
  if (kind === 'time') {
    return /^([01]\d|2[0-3]):[0-5]\d$/.test(text) ? text : '';
  }
  const [, day, month, year] = /^(\d{2})\/(\d{2})\/((?:19|20)\d{2})$/.exec(text) ?? [];
  if (!year) {
    return '';
  }
  // A volta pela data recusa dias como 31/02.
  const iso = `${year}-${month}-${day}`;
  const date = new Date(`${iso}T00:00:00Z`);
  return !Number.isNaN(date.getTime()) && date.toISOString().startsWith(iso) ? iso : '';
}

function toText(kind: MaskKind, value: string): string {
  return kind === 'date' ? value.split('-').reverse().join('/') : value.slice(0, 5);
}

/** Campo de data ou hora com máscara e botão que abre o seletor do navegador. */
@Component({
  selector: 'app-masked-field',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => MaskedField), multi: true },
    { provide: NG_VALIDATORS, useExisting: forwardRef(() => MaskedField), multi: true },
  ],
  styles: `
    .caixa {
      position: relative;
      display: flex;
    }
    .texto {
      width: 100%;
      padding: 0.5rem 2.75rem 0.5rem 0.75rem;
      font: inherit;
      color: inherit;
      background: transparent;
      border: 1px solid var(--cor-borda);
      border-radius: var(--raio-controle);
    }
    .texto[aria-invalid='true'] {
      border-color: var(--cor-erro);
    }
    button {
      position: absolute;
      top: 50%;
      right: 0.25rem;
      display: grid;
      place-items: center;
      padding: 0.375rem;
      color: var(--cor-texto-suave);
      background: none;
      border: 0;
      border-radius: var(--raio-controle);
      transform: translateY(-50%);
      cursor: pointer;
    }
    .texto:focus-visible,
    button:focus-visible {
      outline: 2px solid var(--cor-link);
      outline-offset: 2px;
    }
    /* Fica sob o botão só para o seletor do navegador abrir no lugar certo. */
    .nativo {
      position: absolute;
      right: 0;
      bottom: 0;
      width: 1px;
      height: 1px;
      padding: 0;
      border: 0;
      opacity: 0;
      pointer-events: none;
    }
    small {
      color: var(--cor-erro);
    }
  `,
  template: `
    <div class="caixa">
      <input
        class="texto"
        type="text"
        inputmode="numeric"
        autocomplete="off"
        [id]="inputId()"
        [placeholder]="mask().placeholder"
        [maxLength]="mask().placeholder.length"
        [value]="text()"
        [disabled]="disabled()"
        [attr.aria-invalid]="invalid()"
        (input)="typed($any($event.target))"
        (blur)="left()"
      />
      <button
        type="button"
        [attr.aria-label]="mask().picker"
        [disabled]="disabled()"
        (click)="openPicker()"
      >
        <svg
          width="18"
          height="18"
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          stroke-width="1.8"
          aria-hidden="true"
        >
          @if (kind() === 'date') {
            <rect x="3" y="5" width="18" height="16" rx="2" />
            <path d="M3 10h18M8 3v4M16 3v4" />
          } @else {
            <circle cx="12" cy="12" r="9" />
            <path d="M12 7v5l3 2" />
          }
        </svg>
      </button>
      <input
        #native
        class="nativo"
        tabindex="-1"
        aria-hidden="true"
        [type]="kind()"
        [value]="value()"
        (change)="picked(native.value)"
      />
    </div>
    @if (invalid()) {
      <small role="alert">Informe no formato {{ mask().placeholder }}.</small>
    }
  `,
})
export class MaskedField implements ControlValueAccessor, Validator {
  readonly kind = input.required<MaskKind>();
  readonly inputId = input.required<string>();

  protected readonly text = signal('');
  protected readonly disabled = signal(false);
  protected readonly invalid = signal(false);
  private readonly native = viewChild.required<ElementRef<HTMLInputElement>>('native');

  private changed: (value: string) => void = () => {};
  private touched: () => void = () => {};

  protected mask() {
    return MASKS[this.kind()];
  }

  protected value(): string {
    return parseMask(this.kind(), this.text());
  }

  writeValue(value: string | null): void {
    this.text.set(value ? toText(this.kind(), value) : '');
    this.invalid.set(false);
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

  /** Texto incompleto invalida o formulário, para não ser gravado como campo vazio. */
  validate(_: AbstractControl): ValidationErrors | null {
    return this.text() && !this.value() ? { formato: true } : null;
  }

  protected typed(element: HTMLInputElement): void {
    const digitsBefore = element.value
      .slice(0, element.selectionStart ?? 0)
      .replace(/\D/g, '').length;
    const masked = applyMask(this.kind(), element.value);
    element.value = masked;
    // Mantém o cursor depois do mesmo dígito, mesmo editando no meio do texto.
    let caret = 0;
    for (let seen = 0; caret < masked.length && seen < digitsBefore; caret++) {
      if (/\d/.test(masked[caret])) {
        seen++;
      }
    }
    element.setSelectionRange(caret, caret);
    this.text.set(masked);
    if (this.value()) {
      this.invalid.set(false);
    }
    this.changed(this.value());
  }

  protected picked(value: string): void {
    this.writeValue(value);
    this.changed(value);
    this.touched();
  }

  protected left(): void {
    this.invalid.set(!!this.text() && !this.value());
    this.touched();
  }

  protected openPicker(): void {
    const element = this.native().nativeElement;
    // O ambiente de testes (jsdom) não implementa showPicker.
    element.showPicker?.();
  }
}

import {
  afterNextRender,
  Component,
  DestroyRef,
  ElementRef,
  forwardRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import {
  AbstractControl,
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
} from '@angular/forms';
import intlTelInput, { Iti } from 'intl-tel-input';
import { pt } from 'intl-tel-input/locale';

/** O tamanho da coluna no banco. */
const MAX_LENGTH = 20;

/**
 * Celular com seleção do país (bandeira e código), busca e máscara. O controle recebe e devolve o
 * texto com o código, como `+55 11 91234-5678`; sem código, o número é lido como do Brasil.
 */
@Component({
  selector: 'app-phone-field',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => PhoneField), multi: true },
    { provide: NG_VALIDATORS, useExisting: forwardRef(() => PhoneField), multi: true },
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
    <input #phone type="tel" autocomplete="tel" [id]="inputId()" (blur)="touched()" />
  `,
})
export class PhoneField implements ControlValueAccessor, Validator {
  readonly inputId = input.required<string>();

  private readonly element = viewChild.required<ElementRef<HTMLInputElement>>('phone');
  private readonly disabled = signal(false);
  private iti: Iti | null = null;
  private value = '';
  /** A biblioteca avisa a troca de país também quando o valor vem do formulário. */
  private writing = false;

  private changed: (value: string) => void = () => {};
  protected touched: () => void = () => {};
  private revalidate: () => void = () => {};

  constructor() {
    const destroy = inject(DestroyRef);
    afterNextRender(() => {
      const element = this.element().nativeElement;
      this.iti = intlTelInput(element, {
        initialCountry: 'br',
        countryOrder: ['br'],
        countryNameLocale: 'pt-BR',
        uiTranslations: pt,
        separateDialCode: true,
        strictMode: true,
        // Máscara e conferência por país: só baixa quando o campo aparece.
        loadUtils: () => import('intl-tel-input/utils'),
      });
      this.show();
      this.iti.setDisabled(this.disabled());
      element.addEventListener('input', () => this.emit());
      element.addEventListener('countrychange', () => this.emit());
      // Com as regras carregadas, a conferência fica mais precisa.
      void this.iti.promise.then(() => this.revalidate()).catch(() => {});
    });
    destroy.onDestroy(() => this.iti?.destroy());
  }

  writeValue(value: string | null): void {
    this.value = value ?? '';
    this.show();
  }

  registerOnChange(fn: (value: string) => void): void {
    this.changed = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.touched = fn;
  }

  registerOnValidatorChange(fn: () => void): void {
    this.revalidate = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
    this.iti?.setDisabled(disabled);
  }

  /** Campo vazio é aceito: a obrigatoriedade é do formulário. */
  validate(_: AbstractControl): ValidationErrors | null {
    if (!this.value) {
      return null;
    }
    const digits = this.value.replace(/\D/g, '').length;
    // Sem as regras por país carregadas, vale o limite geral de dígitos, o mesmo da API.
    const valid = this.iti?.isValidNumber() ?? (digits >= 8 && digits <= 15);
    return valid && this.value.length <= MAX_LENGTH ? null : { telefone: true };
  }

  private show(): void {
    if (!this.iti) {
      return;
    }
    this.writing = true;
    this.iti.setNumber(this.value);
    this.writing = false;
  }

  private emit(): void {
    if (this.writing) {
      return;
    }
    const typed = this.element().nativeElement.value.trim();
    const dialCode = this.iti?.getSelectedCountry()?.dialCode;
    let value = typed && dialCode && !typed.startsWith('+') ? `+${dialCode} ${typed}` : typed;
    // Com a máscara pode passar do limite: fica só o código e os dígitos.
    if (value.length > MAX_LENGTH) {
      value = `+${value.replace(/\D/g, '')}`;
    }
    this.value = value;
    this.changed(value);
  }
}

import { AbstractControl, ValidationErrors } from '@angular/forms';

/** Entre 1900 e hoje, como na API. Vazio é aceito; o texto incompleto é conferido pelo campo. */
export function birthDate(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value;
  const today = new Date().toLocaleDateString('en-CA'); // aaaa-mm-dd no fuso do navegador
  return !value || (value >= '1900-01-01' && value <= today) ? null : { nascimento: true };
}

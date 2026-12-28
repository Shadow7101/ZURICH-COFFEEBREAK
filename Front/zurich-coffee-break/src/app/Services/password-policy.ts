import { AbstractControl, ValidationErrors } from '@angular/forms';

export const PASSWORD_RULE =
  'De 8 a 128 caracteres, com maiúscula, minúscula, número e caractere especial.';

/** A mesma regra do PasswordPolicyAttribute da API. */
export function passwordPolicy({ value }: AbstractControl<string>): ValidationErrors | null {
  const valid =
    value.length >= 8 &&
    value.length <= 128 &&
    [/\p{Lu}/u, /\p{Ll}/u, /\p{Nd}/u, /[^\p{L}\p{Nd}]/u].every((rule) => rule.test(value));
  return !value || valid ? null : { passwordPolicy: true };
}

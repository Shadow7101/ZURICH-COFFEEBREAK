import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import { Countries } from '../../../Services/countries';
import { Saved } from '../record-url';
import { SplitButton } from '../split-button/split-button';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

type Field = 'id' | 'name' | 'code';

/** Cadastro e alteração. Os limites acompanham os do CountryRequest da API. */
@Component({
  imports: [PageIcon, ReactiveFormsModule, SplitButton, FormSkeleton],
  selector: 'app-country-form',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './country-form.html',
})
export class CountryForm implements OnInit {
  private readonly countries = inject(Countries);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Zero para um cadastro novo. */
  readonly countryId = input(0);
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  readonly saved = output<Saved<number>>();
  readonly cancelled = output<void>();

  protected readonly form = this.formBuilder.group({
    id: this.formBuilder.control<number | null>(null, [
      Validators.required,
      Validators.pattern(/^[1-9]\d{0,2}$/),
    ]),
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
    code: ['', [Validators.required, Validators.pattern(/^[A-Za-z]{2}$/)]],
  });

  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');

  ngOnInit(): void {
    const fail = (error: HttpErrorResponse) => this.notice.set(errorMessage(error));
    const id = this.countryId();
    if (!id) {
      this.ready.set(true);
      return;
    }

    this.countries.get(id).subscribe({
      next: (country) => {
        this.form.patchValue(country);
        this.ready.set(true);
      },
      error: fail,
    });
  }

  protected invalid(name: Field): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected submit(close = false): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.pending()) {
      return;
    }

    const value = this.form.getRawValue();
    const data = { ...value, id: Number(value.id) };
    const id = this.countryId();
    const call = id ? this.countries.update(id, data) : this.countries.create(data);

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: () => this.saved.emit({ id: data.id, close }),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import { Country, Locations } from '../../../Services/locations';
import { States } from '../../../Services/states';
import { Saved } from '../record-url';
import { SplitButton } from '../split-button/split-button';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

type Field = 'id' | 'name' | 'code' | 'countryId';

/** Cadastro e alteração. Os limites acompanham os do StateRequest da API. */
@Component({
  imports: [PageIcon, ReactiveFormsModule, SplitButton, FormSkeleton],
  selector: 'app-state-form',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './state-form.html',
})
export class StateForm implements OnInit {
  private readonly states = inject(States);
  private readonly locations = inject(Locations);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Zero para um cadastro novo. */
  readonly stateId = input(0);
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  readonly saved = output<Saved<number>>();
  readonly cancelled = output<void>();

  protected readonly form = this.formBuilder.group({
    id: this.formBuilder.control<number | null>(null, [
      Validators.required,
      Validators.pattern(/^[1-9]\d{0,8}$/),
    ]),
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
    code: ['', [Validators.required, Validators.pattern(/^[A-Za-z]{2}$/)]],
    countryId: this.formBuilder.control<number | null>(null, Validators.required),
  });

  protected readonly countries = signal<Country[]>([]);
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');

  ngOnInit(): void {
    const fail = (error: HttpErrorResponse) => this.notice.set(errorMessage(error));
    this.locations.countries().subscribe({
      next: (countries) => this.countries.set(countries),
      error: fail,
    });
    const id = this.stateId();
    if (!id) {
      this.ready.set(true);
      return;
    }

    this.states.get(id).subscribe({
      next: (state) => {
        this.form.patchValue(state);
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
    const data = { ...value, id: Number(value.id), countryId: value.countryId! };
    const id = this.stateId();
    const call = id ? this.states.update(id, data) : this.states.create(data);

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: () => this.saved.emit({ id: data.id, close }),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

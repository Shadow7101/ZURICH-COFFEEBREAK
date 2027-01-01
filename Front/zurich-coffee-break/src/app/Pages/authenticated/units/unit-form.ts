import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, forkJoin, map, Observable, of } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import { Country, Locations, State } from '../../../Services/locations';
import { UnitDetail, Units } from '../../../Services/units';
import { Users } from '../../../Services/users';
import { Saved } from '../record-url';
import { SplitButton } from '../split-button/split-button';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

interface Manager {
  id: string;
  name: string;
}

/** Cadastro e alteração. Os limites acompanham os do UnitRequest da API. */
@Component({
  imports: [PageIcon, ReactiveFormsModule, SplitButton, FormSkeleton],
  selector: 'app-unit-form',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './unit-form.html',
})
export class UnitForm implements OnInit {
  private readonly units = inject(Units);
  private readonly users = inject(Users);
  private readonly locations = inject(Locations);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Vazio para um cadastro novo. */
  readonly unitId = input('');
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  readonly saved = output<Saved>();
  readonly cancelled = output<void>();

  protected readonly form = this.formBuilder.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
    code: ['', Validators.maxLength(20)],
    description: ['', Validators.maxLength(255)],
    countryId: this.formBuilder.control<number | null>(null),
    stateId: this.formBuilder.control<number | null>(null),
    city: ['', Validators.maxLength(80)],
    managerId: this.formBuilder.control<string | null>(null),
  });

  protected readonly countries = signal<Country[]>([]);
  private readonly states = signal<State[]>([]);
  protected readonly managers = signal<Manager[]>([]);
  private readonly country = toSignal(this.form.controls.countryId.valueChanges, {
    initialValue: null,
  });
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: string | undefined;

  constructor() {
    // Trocar de país desfaz a escolha do estado.
    this.form.controls.countryId.valueChanges.pipe(takeUntilDestroyed()).subscribe((countryId) => {
      const state = this.states().find((s) => s.id === this.form.controls.stateId.value);
      if (state && state.countryId !== countryId) {
        this.form.controls.stateId.setValue(null);
      }
    });
  }

  protected countryStates(): State[] {
    return this.states().filter((s) => s.countryId === this.country());
  }

  ngOnInit(): void {
    const id = this.unitId();
    forkJoin({
      countries: this.locations.countries(),
      states: this.locations.states(),
      // Quem não pode listar usuários ainda cadastra a unidade, sem trocar o responsável.
      managers: this.users
        .list({ page: 1, pageSize: 100, search: '', sort: 'name', descending: false })
        .pipe(
          map((page) => page.items.map(({ id, name }) => ({ id, name }))),
          catchError(() => of<Manager[]>([])),
        ),
      unit: id ? this.units.get(id) : of<UnitDetail | null>(null),
    }).subscribe({
      next: ({ countries, states, managers, unit }) => {
        this.countries.set(countries);
        this.states.set(states);
        // O responsável atual pode estar fora dos 100 primeiros.
        if (unit?.managerId && !managers.some((m) => m.id === unit.managerId)) {
          managers = [{ id: unit.managerId, name: unit.managerName ?? '' }, ...managers];
        }
        this.managers.set(managers);

        if (unit) {
          this.version = unit.version;
          this.form.patchValue({
            name: unit.name,
            code: unit.code ?? '',
            description: unit.description ?? '',
            countryId: unit.countryId,
            stateId: unit.stateId,
            city: unit.city ?? '',
            managerId: unit.managerId,
          });
        } else if (countries.length === 1) {
          this.form.controls.countryId.setValue(countries[0].id);
        }
        this.ready.set(true);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected invalid(name: 'name'): boolean {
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
    const data = {
      ...value,
      code: value.code || null,
      description: value.description || null,
      city: value.city || null,
      version: this.version,
    };
    const id = this.unitId();
    const call: Observable<unknown> = id ? this.units.update(id, data) : this.units.create(data);

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: (result) => this.saved.emit({ id: id || (result as { id: string }).id, close }),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, forkJoin, map, Observable, of } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import { TeamDetail, Teams } from '../../../Services/teams';
import { Units } from '../../../Services/units';
import { Saved } from '../record-url';
import { SplitButton } from '../split-button/split-button';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

interface Option {
  isActive?: boolean;
  id: string;
  name: string;
}

type Field = 'name' | 'unitId';

/** Cadastro e alteração. Os limites acompanham os do TeamRequest da API. */
@Component({
  imports: [PageIcon, ReactiveFormsModule, SplitButton, FormSkeleton],
  selector: 'app-team-form',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './team-form.html',
})
export class TeamForm implements OnInit {
  private readonly teams = inject(Teams);
  private readonly units = inject(Units);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Vazio para um cadastro novo. */
  readonly teamId = input('');
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  readonly saved = output<Saved>();
  readonly cancelled = output<void>();

  protected readonly form = this.formBuilder.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
    description: ['', Validators.maxLength(255)],
    unitId: ['', Validators.required],
  });

  protected readonly unitOptions = signal<Option[]>([]);
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: string | undefined;

  ngOnInit(): void {
    const id = this.teamId();
    forkJoin({
      units: this.units
        .list({ page: 1, pageSize: 100, search: '', sort: 'name', descending: false })
        .pipe(
          map((page) => page.items.map(({ id, name, isActive }) => ({ id, name, isActive }))),
          catchError(() => of<Option[]>([])),
        ),
      team: id ? this.teams.get(id) : of<TeamDetail | null>(null),
    }).subscribe({
      next: ({ units, team }) => {
        // A unidade atual continua na lista mesmo fora das 100 primeiras ou sem permissão de listar.
        if (team && !units.some((u) => u.id === team.unitId)) {
          units = [{ id: team.unitId, name: team.unitName }, ...units];
        }
        this.unitOptions.set(units);

        if (team) {
          this.version = team.version;
          this.form.patchValue({
            name: team.name,
            description: team.description ?? '',
            unitId: team.unitId,
          });
        }
        this.ready.set(true);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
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
    const data = { ...value, description: value.description || null, version: this.version };
    const id = this.teamId();
    const call: Observable<unknown> = id ? this.teams.update(id, data) : this.teams.create(data);

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: (result) => this.saved.emit({ id: id || (result as { id: string }).id, close }),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

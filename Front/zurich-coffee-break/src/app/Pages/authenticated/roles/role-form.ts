import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, Observable } from 'rxjs';
import { Access } from '../../../Services/access';
import { errorMessage } from '../../../Services/error-message';
import { Chip } from '../chip/chip';
import { Roles } from '../../../Services/roles';
import { RoleTag, RoleTags } from '../../../Services/role-tags';
import { Saved } from '../record-url';
import { SplitButton } from '../split-button/split-button';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

/** Cadastro e alteração. Os limites acompanham os do RoleRequest da API. */
@Component({
  imports: [PageIcon, Chip, ReactiveFormsModule, SplitButton, FormSkeleton],
  selector: 'app-role-form',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './role-form.html',
})
export class RoleForm implements OnInit {
  private readonly roles = inject(Roles);
  private readonly access = inject(Access);
  private readonly tags = inject(RoleTags);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Vazio para um cadastro novo. */
  readonly roleId = input('');
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  readonly saved = output<Saved>();
  readonly cancelled = output<void>();

  protected readonly form = this.formBuilder.group({
    name: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(80)]],
    description: ['', Validators.maxLength(255)],
    isSystem: false,
  });

  /** Só o Administrador marca um perfil como de sistema. */
  protected readonly canSetSystem = computed(() => !!this.access.data()?.isAdministrator);
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: string | undefined;
  private readonly allChips = signal<RoleTag[]>([]);
  /** Os chips do perfil; só vão para a API ao salvar. */
  protected readonly linked = signal<RoleTag[]>([]);
  protected readonly available = computed(() => {
    const linked = new Set(this.linked().map((chip) => chip.id));
    return this.allChips().filter((chip) => !linked.has(chip.id));
  });

  protected link(chip: RoleTag): void {
    this.linked.update((chips) => [...chips, chip]);
  }

  protected unlink(chip: RoleTag): void {
    this.linked.update((chips) => chips.filter((x) => x.id !== chip.id));
  }

  ngOnInit(): void {
    this.tags.list().subscribe({
      next: (chips) => this.allChips.set(chips),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });

    const id = this.roleId();
    if (!id) {
      this.ready.set(true);
      return;
    }

    this.roles.get(id).subscribe({
      next: (role) => {
        this.version = role.version;
        this.linked.set(role.tags);
        this.form.patchValue({
          name: role.name,
          description: role.description ?? '',
          isSystem: role.isSystem,
        });
        this.ready.set(true);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected invalidName(): boolean {
    const control = this.form.controls.name;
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
      description: value.description || null,
      roleTagIds: this.linked().map((chip) => chip.id),
      version: this.version,
    };
    const id = this.roleId();
    const call: Observable<unknown> = id ? this.roles.update(id, data) : this.roles.create(data);

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: (result) => this.saved.emit({ id: id || (result as { id: string }).id, close }),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

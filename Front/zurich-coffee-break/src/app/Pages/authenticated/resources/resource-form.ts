import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, forkJoin, map, Observable, of } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import { Modules } from '../../../Services/modules';
import { ResourceDetail, ResourceItem, Resources } from '../../../Services/resources';
import { Saved } from '../record-url';
import { SplitButton } from '../split-button/split-button';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

interface Option {
  id: string;
  name: string;
}

type Field = 'name' | 'url' | 'moduleId' | 'displayOrder';

/** Cadastro e alteração. Os limites acompanham os do ResourceRequest da API. */
@Component({
  imports: [PageIcon, ReactiveFormsModule, SplitButton, FormSkeleton],
  selector: 'app-resource-form',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './resource-form.html',
})
export class ResourceForm implements OnInit {
  private readonly resources = inject(Resources);
  private readonly modules = inject(Modules);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Vazio para um cadastro novo. */
  readonly resourceId = input('');
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  readonly saved = output<Saved>();
  readonly cancelled = output<void>();

  protected readonly form = this.formBuilder.group({
    moduleId: ['', Validators.required],
    parentId: this.formBuilder.control<string | null>(null),
    name: ['', [Validators.required, Validators.maxLength(256)]],
    // A Url liga o recurso às permissões e à rota da tela.
    url: ['', [Validators.required, Validators.maxLength(256), Validators.pattern(/^\/[^\s?#;]*$/)]],
    icon: ['', Validators.maxLength(256)],
    displayOrder: [0, [Validators.required, Validators.pattern(/^\d{1,9}$/)]],
    isMenu: true,
    isFeatureEnabled: true,
  });

  protected readonly moduleOptions = signal<Option[]>([]);
  private readonly all = signal<ResourceItem[]>([]);
  private readonly moduleId = toSignal(this.form.controls.moduleId.valueChanges, {
    initialValue: '',
  });
  protected readonly isSystem = signal(false);
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: string | undefined;

  constructor() {
    // O pai precisa ser do mesmo módulo.
    this.form.controls.moduleId.valueChanges.pipe(takeUntilDestroyed()).subscribe((moduleId) => {
      const parent = this.all().find((r) => r.id === this.form.controls.parentId.value);
      if (parent && parent.moduleId !== moduleId) {
        this.form.controls.parentId.setValue(null);
      }
    });
  }

  protected parentOptions(): ResourceItem[] {
    return this.all().filter((r) => r.moduleId === this.moduleId() && r.id !== this.resourceId());
  }

  ngOnInit(): void {
    const id = this.resourceId();
    forkJoin({
      modules: this.modules
        .list({ page: 1, pageSize: 100, search: '', sort: 'name', descending: false })
        .pipe(
          map((page) => page.items.map(({ id, name }) => ({ id, name }))),
          catchError(() => of<Option[]>([])),
        ),
      all: this.resources
        .list({ page: 1, pageSize: 100, search: '', sort: 'name', descending: false })
        .pipe(map((page) => page.items)),
      resource: id ? this.resources.get(id) : of<ResourceDetail | null>(null),
    }).subscribe({
      next: ({ modules, all, resource }) => {
        this.all.set(all);
        // Mantém o módulo e o pai atuais mesmo que não estejam nas listas.
        if (resource && !modules.some((m) => m.id === resource.moduleId)) {
          modules = [{ id: resource.moduleId, name: resource.moduleName }, ...modules];
        }
        if (resource?.parentId && !all.some((r) => r.id === resource.parentId)) {
          this.all.set([
            ...all,
            {
              id: resource.parentId,
              name: resource.parentName ?? '',
              url: '',
              moduleId: resource.moduleId,
              moduleName: resource.moduleName,
              parentId: null,
              isSystem: false,
              isActive: true,
            },
          ]);
        }
        this.moduleOptions.set(modules);

        if (resource) {
          this.version = resource.version;
          this.isSystem.set(resource.isSystem);
          this.form.patchValue({
            moduleId: resource.moduleId,
            parentId: resource.parentId,
            name: resource.name,
            url: resource.url,
            icon: resource.icon ?? '',
            displayOrder: resource.displayOrder,
            isMenu: resource.isMenu,
            isFeatureEnabled: resource.isFeatureEnabled,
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
    const data = { ...value, icon: value.icon || null, version: this.version };
    const id = this.resourceId();
    const call: Observable<unknown> = id
      ? this.resources.update(id, data)
      : this.resources.create(data);

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: (result) => this.saved.emit({ id: id || (result as { id: string }).id, close }),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

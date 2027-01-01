import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, Observable } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import { Modules } from '../../../Services/modules';
import { Saved } from '../record-url';
import { SplitButton } from '../split-button/split-button';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

type Field = 'name' | 'displayOrder';

/** Cadastro e alteração. Os limites acompanham os do ModuleRequest da API. */
@Component({
  imports: [PageIcon, ReactiveFormsModule, SplitButton, FormSkeleton],
  selector: 'app-module-form',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './module-form.html',
})
export class ModuleForm implements OnInit {
  private readonly modules = inject(Modules);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Vazio para um cadastro novo. */
  readonly moduleId = input('');
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  readonly saved = output<Saved>();
  readonly cancelled = output<void>();

  protected readonly form = this.formBuilder.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
    description: ['', Validators.maxLength(255)],
    icon: ['', Validators.maxLength(50)],
    displayOrder: [0, [Validators.required, Validators.pattern(/^\d{1,9}$/)]],
  });

  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: string | undefined;

  ngOnInit(): void {
    const id = this.moduleId();
    if (!id) {
      this.ready.set(true);
      return;
    }

    this.modules.get(id).subscribe({
      next: (module) => {
        this.version = module.version;
        this.form.patchValue({
          name: module.name,
          description: module.description ?? '',
          icon: module.icon ?? '',
          displayOrder: module.displayOrder,
        });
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
    const data = {
      ...value,
      description: value.description || null,
      icon: value.icon || null,
      version: this.version,
    };
    const id = this.moduleId();
    const call: Observable<unknown> = id ? this.modules.update(id, data) : this.modules.create(data);

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: (result) => this.saved.emit({ id: id || (result as { id: string }).id, close }),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, forkJoin, Observable, of } from 'rxjs';
import { Access } from '../../../Services/access';
import { Catalog } from '../../../Services/catalog';
import { errorMessage } from '../../../Services/error-message';
import { CatalogConfig, Field, Option } from './catalog-config';
import { MaskedField } from '../orders/masked-field';
import { SupplierLinks } from './supplier-links';

/** Cadastro e alteração. Os limites acompanham os dos Request da API. */
@Component({
  imports: [ReactiveFormsModule, SupplierLinks, MaskedField],
  selector: 'app-catalog-form',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './catalog-form.html',
})
export class CatalogForm implements OnInit {
  private readonly catalog = inject(Catalog);
  private readonly access = inject(Access);

  readonly config = input.required<CatalogConfig>();
  /** Vazio para um cadastro novo. */
  readonly recordId = input('');
  /** Campos já definidos por quem abriu o formulário: não aparecem. */
  readonly fixed = input<Record<string, string>>({});
  readonly saved = output<string>();
  readonly cancelled = output<void>();

  protected form = new FormGroup<Record<string, FormControl>>({});
  protected readonly options = signal<Record<string, Option[]>>({});
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: unknown;

  ngOnInit(): void {
    const { fields, url } = this.config();
    for (const field of fields) {
      this.form.addControl(field.key, this.control(field));
    }
    this.form.patchValue(this.fixed());

    const id = this.recordId();
    const lists: Record<string, Observable<Option[]>> = {};
    for (const field of fields) {
      if (field.key in this.fixed()) {
        continue;
      }
      if (typeof field.options === 'string') {
        lists[field.key] = this.catalog
          .options(field.options)
          .pipe(catchError(() => of<Option[]>([])));
      } else if (field.options) {
        lists[field.key] = of(field.options);
      }
    }

    forkJoin({
      lists: Object.keys(lists).length ? forkJoin(lists) : of({} as Record<string, Option[]>),
      record: id ? this.catalog.get(url, id) : of<Record<string, unknown> | null>(null),
    }).subscribe({
      next: ({ lists, record }) => {
        this.options.set(lists);
        if (record) {
          this.version = record['version'];
          for (const field of fields) {
            const control = this.form.controls[field.key];
            control.setValue(record[field.key] ?? (field.type === 'select' ? null : ''));
            if (field.fixed) {
              control.disable();
            }
          }
        }
        this.ready.set(true);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  /** Dentro de outro cadastro: os dois formulários ficam na página ao mesmo tempo. */
  protected nested(): boolean {
    return Object.keys(this.fixed()).length > 0;
  }

  protected elementId(key: string): string {
    return this.nested() ? `vinculado-${key}` : key;
  }

  protected heading(): string {
    const { newLabel, title } = this.config();
    return this.recordId() ? `Editar - ${title}` : newLabel;
  }

  protected invalid(key: string): boolean {
    const control = this.form.controls[key];
    return control.invalid && control.touched;
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.pending()) {
      return;
    }

    const data: Record<string, unknown> = { version: this.version };
    for (const [key, value] of Object.entries(this.form.getRawValue())) {
      data[key] = typeof value === 'string' && !value.trim() ? null : value;
    }
    const id = this.recordId();
    const url = this.config().url;
    const call: Observable<unknown> = id
      ? this.catalog.update(url, id, data)
      : this.catalog.create(url, data);

    this.notice.set('');
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: (result) => this.saved.emit(id || (result as { id: string }).id),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  private control(field: Field): FormControl {
    const validators = [];
    if (field.required) {
      validators.push(Validators.required);
    }
    if (field.maxLength) {
      validators.push(Validators.maxLength(field.maxLength));
    }
    if (field.min !== undefined) {
      validators.push(Validators.min(field.min));
    }
    if (field.max !== undefined) {
      validators.push(Validators.max(field.max));
    }
    if (field.type === 'email') {
      validators.push(Validators.email);
    }
    const empty = field.type === 'select' || field.type === 'number' ? null : '';
    const disabled = !!field.lockedForSupplier && !!this.access.data()?.isSupplier;
    return new FormControl({ value: field.initial ?? empty, disabled }, validators);
  }
}

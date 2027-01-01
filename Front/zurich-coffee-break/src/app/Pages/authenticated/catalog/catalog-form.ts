import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, forkJoin, map, Observable, of, switchMap } from 'rxjs';
import { Access } from '../../../Services/access';
import { Catalog } from '../../../Services/catalog';
import { errorMessage } from '../../../Services/error-message';
import { CatalogConfig, Field, Option } from './catalog-config';
import { DecimalField } from './decimal-field';
import { ProductImage } from './product-image';
import { MaskedField } from '../orders/masked-field';
import { SplitButton } from '../split-button/split-button';
import { SupplierLinks } from './supplier-links';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

/** Cadastro e alteração. Os limites acompanham os dos Request da API. */
@Component({
  imports: [
    PageIcon,
    ReactiveFormsModule,
    SupplierLinks,
    MaskedField,
    DecimalField,
    ProductImage,
    SplitButton,
    FormSkeleton,
  ],
  selector: 'app-catalog-form',
  styleUrls: ['../content.css', '../form.css'],
  // Excluir fica afastado dos botões de salvar.
  styles: `
    .excluir {
      margin-left: auto;
      color: var(--cor-erro);
      border-color: var(--cor-erro);
    }
    /* A imagem fica ao lado do formulário e desce quando não cabe. */
    .com-imagem {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-start;
      gap: 1rem;
    }
    .com-imagem > form {
      flex: 1 1 24rem;
      min-width: 0;
    }
    app-product-image {
      flex: 0 1 20rem;
    }
    .dica {
      color: var(--cor-texto-suave);
    }
  `,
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
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  /** `close`: voltar à listagem. Sem ele, o cadastro continua aberto. */
  readonly saved = output<{ id: string; close: boolean }>();
  readonly cancelled = output<void>();
  /** Falso quando a tela de fora já tem o seu botão de voltar no topo. */
  readonly backOnTitle = input(true);
  /** Mostra o botão Excluir; quem confirma e exclui é a tela de fora. */
  readonly removable = input(false);
  readonly removing = input(false);
  /** Leva o nome gravado, para a confirmação. */
  readonly removeRequested = output<string>();

  protected form = new FormGroup<Record<string, FormControl>>({});
  protected readonly options = signal<Record<string, Option[]>>({});
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: unknown;
  protected name = '';
  protected imageVersion: string | null = null;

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
          this.fill(record);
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

  protected requestRemoval(): void {
    this.removeRequested.emit(this.name);
  }

  private fill(record: Record<string, unknown>): void {
    this.version = record['version'];
    this.name = String(record['name'] ?? '');
    this.imageVersion = (record['imageVersion'] as string | null | undefined) ?? null;
    for (const field of this.config().fields) {
      const control = this.form.controls[field.key];
      control.setValue(record[field.key] ?? (field.type === 'select' ? null : ''));
      if (field.fixed) {
        control.disable();
      }
    }
  }

  protected submit(close = false): void {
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

    // Quem continua na alteração precisa da versão nova para salvar de novo.
    const saved = call.pipe(
      switchMap((result) => {
        if (!id || close) {
          return of(result);
        }
        return this.catalog.get(url, id).pipe(
          catchError(() => of(null)),
          map((record) => {
            if (record) {
              this.fill(record);
            }
            return result;
          }),
        );
      }),
    );

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    saved.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: (result) => this.saved.emit({ id: id || (result as { id: string }).id, close }),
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
    const empty = ['select', 'number', 'decimal'].includes(field.type) ? null : '';
    const disabled = !!field.lockedForSupplier && !!this.access.data()?.isSupplier;
    return new FormControl({ value: field.initial ?? empty, disabled }, validators);
  }
}

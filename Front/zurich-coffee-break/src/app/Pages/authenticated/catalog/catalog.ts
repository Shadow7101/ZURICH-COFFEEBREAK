import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, input, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { catchError, debounce, EMPTY, finalize, of, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { Catalog, Row } from '../../../Services/catalog';
import { errorMessage } from '../../../Services/error-message';
import { Page } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { CatalogConfig, Column, Option, PRODUCTS } from './catalog-config';
import { CatalogForm } from './catalog-form';

const LIST = 1;
const READ = 2;
const CREATE = 3;
const UPDATE = 4;
const DELETE = 5;

/** Os produtos dentro do fornecedor: sem o filtro e a coluna que repetiriam o fornecedor. */
const SUPPLIER_PRODUCTS: CatalogConfig = {
  ...PRODUCTS,
  filters: [],
  columns: PRODUCTS.columns.filter((column) => column.key !== 'supplierName'),
};

/**
 * Listagem dos cadastros de tela única, configurada pela rota. Também se usa dentro de si mesma,
 * na aba de produtos do fornecedor.
 */
@Component({
  imports: [ConfirmDialog, CatalogForm],
  selector: 'app-catalog',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './catalog.html',
})
export class CatalogPage implements OnInit {
  private readonly catalog = inject(Catalog);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  /** Cadastro mostrado dentro de outro; sem ele, vale o da rota. */
  readonly embedded = input<CatalogConfig>();
  /** Valores impostos pelo cadastro de fora: filtram a lista e preenchem o formulário. */
  readonly fixed = input<Record<string, string>>({});
  protected config!: CatalogConfig;

  protected readonly supplierProducts = SUPPLIER_PRODUCTS;
  protected readonly tab = signal<'data' | 'products'>('data');
  protected readonly canListProducts = computed(
    () =>
      !!this.access
        .data()
        ?.permissions.some((p) => p.url === PRODUCTS.url && p.securityActionId === LIST),
  );

  protected readonly query = signal<Record<string, string | number | boolean>>({
    page: 1,
    search: '',
    descending: false,
  });
  protected readonly result = signal<Page<Row> | null>(null);
  protected readonly filterOptions = signal<Record<string, Option[]>>({});
  protected readonly loading = signal(false);
  protected readonly pending = signal('');
  protected readonly confirming = signal<Row | null>(null);
  protected readonly notice = signal('');
  protected readonly info = signal('');
  /** `null`: listagem. Vazio: cadastro novo. Um id: alteração. */
  protected readonly editing = signal<string | null>(null);

  // Só decidem o que aparece: a API confere cada chamada, inclusive o alcance.
  private readonly actions = computed(
    () =>
      new Set(
        this.access
          .data()
          ?.permissions.filter((p) => p.url === this.config.url)
          .map((p) => p.securityActionId),
      ),
  );
  protected readonly canCreate = computed(() => this.actions().has(CREATE));
  protected readonly canEdit = computed(
    () => this.actions().has(READ) && this.actions().has(UPDATE),
  );
  protected readonly canDelete = computed(() => this.actions().has(DELETE));

  ngOnInit(): void {
    this.config = this.embedded() ?? (this.route.snapshot.data['config'] as CatalogConfig);
    this.query.update((query) => ({
      ...query,
      ...this.fixed(),
      sort: this.config.sort ?? 'name',
    }));
    this.reload
      .pipe(
        tap(() => this.loading.set(true)),
        debounce((delay) => timer(delay)),
        switchMap(() =>
          this.catalog.list(this.config.url, this.query()).pipe(
            catchError((error: HttpErrorResponse) => {
              this.notice.set(errorMessage(error));
              this.loading.set(false);
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.result.set(result);
        this.loading.set(false);
      });
    for (const filter of this.config.filters ?? []) {
      this.catalog
        .options(filter.options)
        .pipe(catchError(() => of<Option[]>([])))
        .subscribe((options) =>
          this.filterOptions.update((all) => ({ ...all, [filter.param]: options })),
        );
    }
    this.load();
  }

  protected display(row: Row, column: Column): string {
    const value = row[column.key];
    if (column.format === 'active') {
      return value ? 'Ativo' : 'Inativo';
    }
    if (column.format === 'money') {
      return Number(value).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
    }
    if (column.format === 'date') {
      return String(value).split('-').reverse().join('/');
    }
    return value === null || value === undefined ? '' : String(value);
  }

  protected search(term: string): void {
    this.change({ search: term, page: 1 }, 300);
  }

  protected filter(param: string, value: string): void {
    this.change({ [param]: value, page: 1 });
  }

  protected sortBy(sort: string): void {
    const current = this.query();
    this.change({ sort, descending: current['sort'] === sort && !current['descending'], page: 1 });
  }

  protected goTo(page: number): void {
    this.change({ page });
  }

  /** Busca de novo a página atual, com a mesma busca e os mesmos filtros. */
  protected refresh(): void {
    this.notice.set('');
    this.info.set('');
    this.load();
  }

  protected open(id: string): void {
    this.notice.set('');
    this.info.set('');
    this.tab.set('data');
    this.editing.set(id);
  }

  protected saved(id: string): void {
    this.info.set(this.editing() ? 'Alterações salvas.' : 'Cadastro concluído.');
    // O fornecedor novo continua aberto para receber unidades e usuários.
    this.editing.set(this.config.supplierLinks && !this.editing() ? id : null);
    this.load();
  }

  protected ask(row: Row): void {
    if (!this.pending()) {
      this.notice.set('');
      this.info.set('');
      this.confirming.set(row);
    }
  }

  protected remove(row: Row): void {
    this.confirming.set(null);
    this.pending.set(row.id);
    this.catalog
      .delete(this.config.url, row.id)
      .pipe(finalize(() => this.pending.set('')))
      .subscribe({
        next: () => {
          this.info.set(`${row['name']}: excluído.`);
          const page = Number(this.query()['page']);
          if (page > 1 && this.result()?.items.length === 1) {
            this.goTo(page - 1);
          } else {
            this.load();
          }
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  private change(part: Record<string, string | number | boolean>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, ...part }));
    this.load(delay);
  }

  private load(delay = 0): void {
    this.reload.next(delay);
  }
}

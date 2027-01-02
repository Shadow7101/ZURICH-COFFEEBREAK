import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, input, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, debounce, EMPTY, finalize, of, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { Catalog, Row } from '../../../Services/catalog';
import { ActiveToggle } from '../active-toggle/active-toggle';
import { errorMessage } from '../../../Services/error-message';
import { Page } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { CatalogConfig, Column, Option, PRODUCTS } from './catalog-config';
import { CatalogForm } from './catalog-form';
import { recordUrl } from '../record-url';
import { Snackbar } from '../../../Services/snackbar';
import { TableSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';
import { PageSize, pageSizeFor, rememberPageSize } from '../page-size';

const LIST = 1;
const READ = 2;
const CREATE = 3;
const UPDATE = 4;
const DELETE = 5;

/** Os produtos dentro do fornecedor: sem o filtro e a coluna que repetiriam o fornecedor. */
const SUPPLIER_PRODUCTS: CatalogConfig = {
  ...PRODUCTS,
  filters: PRODUCTS.filters!.filter((filter) => filter.param !== 'supplierId'),
  columns: PRODUCTS.columns.filter((column) => column.key !== 'supplierName'),
};

/**
 * Listagem dos cadastros de tela única, configurada pela rota. Também se usa dentro de si mesma,
 * na aba de produtos do fornecedor.
 */
@Component({
  imports: [ActiveToggle, PageIcon, PageSize, ConfirmDialog, CatalogForm, TableSkeleton],
  selector: 'app-catalog',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './catalog.html',
})
export class CatalogPage implements OnInit {
  private readonly catalog = inject(Catalog);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly url = recordUrl();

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
  private readonly snackbar = inject(Snackbar);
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
  private readonly locked = computed(
    () => !!this.config.internalOnly && !!this.access.data()?.isSupplier,
  );
  protected readonly canCreate = computed(() => !this.locked() && this.actions().has(CREATE));
  protected readonly canEdit = computed(
    () => !this.locked() && this.actions().has(READ) && this.actions().has(UPDATE),
  );
  protected readonly canDelete = computed(() => !this.locked() && this.actions().has(DELETE));

  /** Só a listagem de produtos; ler já permite exportar. */
  protected readonly importable = computed(
    () => !this.embedded() && this.config.url === PRODUCTS.url && this.actions().has(READ),
  );

  protected openImport(): void {
    const supplierId = this.query()['supplierId'];
    void this.router.navigate(['/products/import'], {
      queryParams: supplierId ? { supplierId } : {},
    });
  }

  ngOnInit(): void {
    this.config = this.embedded() ?? (this.route.snapshot.data['config'] as CatalogConfig);
    this.query.update((query) => ({
      ...query,
      ...this.fixed(),
      sort: this.config.sort ?? 'name',
      pageSize: pageSizeFor(this.config.url),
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
    if (this.embedded()) {
      this.load();
    } else {
      this.url.watch((id) => this.show(id));
    }
  }

  protected display(row: Row, column: Column): string {
    const value = row[column.key];
    if (column.format === 'active') {
      return value ? 'Ativo' : 'Inativo';
    }
    if (column.format === 'yesNo') {
      return value ? 'Sim' : 'Não';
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

  /** Volta à primeira página: a atual pode deixar de existir. */
  protected resize(pageSize: number): void {
    rememberPageSize(this.config.url, pageSize);
    this.change({ pageSize, page: 1 });
  }

  /** Busca de novo a página atual, com a mesma busca e os mesmos filtros. */
  protected refresh(): void {
    this.notice.set('');
    this.load();
  }

  protected open(id: string): void {
    this.notice.set('');
    if (this.embedded()) {
      this.show(id);
    } else {
      this.url.open(this.config.url, id);
    }
  }

  protected close(): void {
    if (this.embedded()) {
      this.show(null);
    } else {
      this.url.close(this.config.url, this.editing() === '');
    }
  }

  protected saved({ id, close }: { id: string; close: boolean }): void {
    this.snackbar.show(this.editing() ? 'Alterações salvas.' : 'Cadastro concluído.');
    if (close) {
      this.close();
    } else if (!this.editing()) {
      // O cadastro novo continua aberto, agora no endereço dele.
      if (this.embedded()) {
        this.show(id);
      } else {
        this.url.open(this.config.url, id, true);
      }
    }
  }

  protected ask(row: Row): void {
    if (!this.pending()) {
      this.notice.set('');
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
          this.snackbar.show(`${row['name']}: excluído.`);
          const page = Number(this.query()['page']);
          const emptied = page > 1 && this.result()?.items.length === 1;
          if (this.editing() !== null) {
            // Excluído pela edição: volta à listagem, sem deixar o registro no histórico.
            if (emptied) {
              this.query.update((query) => ({ ...query, page: page - 1 }));
            }
            if (this.embedded()) {
              this.show(null);
            } else {
              this.url.close(this.config.url, true);
            }
          } else if (emptied) {
            this.goTo(page - 1);
          } else {
            this.load();
          }
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  private show(id: string | null): void {
    this.tab.set('data');
    this.editing.set(id);
    if (id === null) {
      this.load();
    }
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

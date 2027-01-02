import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounce, EMPTY, finalize, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { ActiveToggle } from '../active-toggle/active-toggle';
import { errorMessage } from '../../../Services/error-message';
import { CountryItem, CountryQuery, Countries } from '../../../Services/countries';
import { Page } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { CountryForm } from './country-form';
import { recordUrl, Saved } from '../record-url';
import { Snackbar } from '../../../Services/snackbar';
import { TableSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';
import { PageSize, pageSizeFor, rememberPageSize } from '../page-size';

const READ = 2;
const CREATE = 3;
const UPDATE = 4;
const DELETE = 5;

@Component({
  imports: [ActiveToggle,PageIcon, PageSize, ConfirmDialog, CountryForm, TableSkeleton],
  selector: 'app-countries',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './countries.html',
})
export class CountriesPage {
  private readonly countries = inject(Countries);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();
  private readonly url = recordUrl();
  /** Recria o formulário, que busca o registro de novo, com a versão atual. */
  protected readonly revision = signal(0);

  protected readonly query = signal<CountryQuery>({
    page: 1,
    pageSize: pageSizeFor('/countries'),
    search: '',
    sort: 'name',
    descending: false,
  });
  protected readonly result = signal<Page<CountryItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly pending = signal<number | null>(null);
  protected readonly confirming = signal<CountryItem | null>(null);
  protected readonly notice = signal('');
  private readonly snackbar = inject(Snackbar);
  /** `null`: listagem. Zero: cadastro novo. Um id: alteração. */
  protected readonly editing = signal<number | null>(null);

  // Só decidem o que aparece: a API confere cada chamada, inclusive o alcance.
  private readonly actions = computed(
    () =>
      new Set(
        this.access
          .data()
          ?.permissions.filter((p) => p.url === '/countries')
          .map((p) => p.securityActionId),
      ),
  );
  protected readonly canCreate = computed(() => this.actions().has(CREATE));
  protected readonly canEdit = computed(
    () => this.actions().has(READ) && this.actions().has(UPDATE),
  );
  protected readonly canDelete = computed(() => this.actions().has(DELETE));

  protected readonly columns = [
    { key: 'name', label: 'Nome' },
    { key: 'code', label: 'Sigla' },
    { key: 'id', label: 'Código numérico' },
  ] as const;

  constructor() {
    this.reload
      .pipe(
        tap(() => this.loading.set(true)),
        debounce((delay) => timer(delay)),
        // Uma busca nova cancela a anterior: a resposta atrasada não sobrescreve a atual.
        switchMap(() =>
          this.countries.list(this.query()).pipe(
            catchError((error: HttpErrorResponse) => {
              this.notice.set(errorMessage(error));
              this.loading.set(false);
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.result.set(result);
        this.loading.set(false);
      });
    // Carrega a listagem sempre que o endereço volta a ela.
    this.url.watch((id) => this.show(id === null ? null : Number(id) || 0));
  }

  protected search(term: string): void {
    this.change({ search: term, page: 1 }, 300);
  }

  protected sortBy(sort: CountryQuery['sort']): void {
    const current = this.query();
    this.change({ sort, descending: current.sort === sort && !current.descending, page: 1 });
  }

  protected goTo(page: number): void {
    this.change({ page });
  }

  /** Volta à primeira página: a atual pode deixar de existir. */
  protected resize(pageSize: number): void {
    rememberPageSize('/countries', pageSize);
    this.change({ pageSize, page: 1 });
  }

  protected ask(country: CountryItem): void {
    if (this.pending() !== null) {
      return;
    }
    this.notice.set('');
    this.confirming.set(country);
  }

  protected remove(country: CountryItem): void {
    this.confirming.set(null);
    this.pending.set(country.id);
    this.countries
      .delete(country.id)
      .pipe(finalize(() => this.pending.set(null)))
      .subscribe({
        next: () => {
          this.snackbar.show(`${country.name} foi excluído.`);
          // Sem o último item, a página atual deixa de existir.
          const page = this.query().page;
          if (page > 1 && this.result()?.items.length === 1) {
            this.goTo(page - 1);
          } else {
            this.load();
          }
        },
        // A API recusa excluir país em uso e explica o motivo.
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  /** Busca de novo a página atual, com a mesma busca e os mesmos filtros. */
  protected refresh(): void {
    this.notice.set('');
    this.load();
  }

  protected open(id: number): void {
    this.notice.set('');
    this.url.open('/countries', id);
  }

  protected saved({ id, close }: Saved<number>): void {
    this.snackbar.show(this.editing() ? 'Alterações salvas.' : 'País cadastrado.');
    if (close) {
      this.close();
    } else if (!this.editing()) {
      // O cadastro novo continua aberto, agora no endereço dele.
      this.url.open('/countries', id, true);
    } else {
      this.revision.update((n) => n + 1);
    }
  }

  protected close(): void {
    this.url.close('/countries', this.editing() === 0);
  }

  private show(id: number | null): void {
    this.editing.set(id);
    if (id === null) {
      this.load();
    }
  }

  private change(part: Partial<CountryQuery>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, ...part }));
    this.load(delay);
  }

  private load(delay = 0): void {
    this.reload.next(delay);
  }
}

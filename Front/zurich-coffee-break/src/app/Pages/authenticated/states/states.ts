import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounce, EMPTY, finalize, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { ActiveToggle } from '../active-toggle/active-toggle';
import { errorMessage } from '../../../Services/error-message';
import { Country, Locations } from '../../../Services/locations';
import { StateItem, StateQuery, States } from '../../../Services/states';
import { Page } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { StateForm } from './state-form';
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
  imports: [ActiveToggle,PageIcon, PageSize, ConfirmDialog, StateForm, TableSkeleton],
  selector: 'app-states',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './states.html',
})
export class StatesPage {
  private readonly states = inject(States);
  private readonly access = inject(Access);
  private readonly locations = inject(Locations);
  private readonly reload = new Subject<number>();
  private readonly url = recordUrl();
  /** Recria o formulário, que busca o registro de novo, com a versão atual. */
  protected readonly revision = signal(0);

  protected readonly query = signal<StateQuery>({
    page: 1,
    pageSize: pageSizeFor('/states'),
    search: '',
    sort: '',
    descending: false,
  });
  protected readonly countries = signal<Country[]>([]);
  protected readonly result = signal<Page<StateItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly pending = signal<number | null>(null);
  protected readonly confirming = signal<StateItem | null>(null);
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
          ?.permissions.filter((p) => p.url === '/states')
          .map((p) => p.securityActionId),
      ),
  );
  protected readonly canCreate = computed(() => this.actions().has(CREATE));
  protected readonly canEdit = computed(
    () => this.actions().has(READ) && this.actions().has(UPDATE),
  );
  protected readonly canDelete = computed(() => this.actions().has(DELETE));

  protected readonly columns = [
    { key: 'countryName', label: 'País' },
    { key: 'name', label: 'Nome' },
    { key: 'code', label: 'UF' },
  ] as const;

  constructor() {
    this.reload
      .pipe(
        tap(() => this.loading.set(true)),
        debounce((delay) => timer(delay)),
        // Uma busca nova cancela a anterior: a resposta atrasada não sobrescreve a atual.
        switchMap(() =>
          this.states.list(this.query()).pipe(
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
    this.locations.countries().subscribe({
      next: (countries) => this.countries.set(countries),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
    // Carrega a listagem sempre que o endereço volta a ela.
    this.url.watch((id) => this.show(id === null ? null : Number(id) || 0));
  }

  protected search(term: string): void {
    this.change({ search: term, page: 1 }, 300);
  }

  protected filterByCountry(value: string): void {
    this.change({ countryId: Number(value) || undefined, page: 1 });
  }

  protected sortBy(sort: StateQuery['sort']): void {
    const current = this.query();
    this.change({ sort, descending: current.sort === sort && !current.descending, page: 1 });
  }

  protected goTo(page: number): void {
    this.change({ page });
  }

  /** Volta à primeira página: a atual pode deixar de existir. */
  protected resize(pageSize: number): void {
    rememberPageSize('/states', pageSize);
    this.change({ pageSize, page: 1 });
  }

  protected ask(state: StateItem): void {
    if (this.pending() !== null) {
      return;
    }
    this.notice.set('');
    this.confirming.set(state);
  }

  protected remove(state: StateItem): void {
    this.confirming.set(null);
    this.pending.set(state.id);
    this.states
      .delete(state.id)
      .pipe(finalize(() => this.pending.set(null)))
      .subscribe({
        next: () => {
          this.snackbar.show(`${state.name} foi excluído.`);
          // Sem o último item, a página atual deixa de existir.
          const page = this.query().page;
          if (page > 1 && this.result()?.items.length === 1) {
            this.goTo(page - 1);
          } else {
            this.load();
          }
        },
        // A API recusa excluir estado em uso e explica o motivo.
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
    this.url.open('/states', id);
  }

  protected saved({ id, close }: Saved<number>): void {
    this.snackbar.show(this.editing() ? 'Alterações salvas.' : 'Estado cadastrado.');
    if (close) {
      this.close();
    } else if (!this.editing()) {
      // O cadastro novo continua aberto, agora no endereço dele.
      this.url.open('/states', id, true);
    } else {
      this.revision.update((n) => n + 1);
    }
  }

  protected close(): void {
    this.url.close('/states', this.editing() === 0);
  }

  private show(id: number | null): void {
    this.editing.set(id);
    if (id === null) {
      this.load();
    }
  }

  private change(part: Partial<StateQuery>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, ...part }));
    this.load(delay);
  }

  private load(delay = 0): void {
    this.reload.next(delay);
  }
}

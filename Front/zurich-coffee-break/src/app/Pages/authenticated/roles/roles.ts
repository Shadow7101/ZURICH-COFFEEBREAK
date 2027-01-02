import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounce, EMPTY, finalize, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { ActiveToggle } from '../active-toggle/active-toggle';
import { errorMessage } from '../../../Services/error-message';
import { ADMINISTRATOR_ROLE_ID, RoleItem, RoleQuery, Roles } from '../../../Services/roles';
import { Page } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { RoleForm } from './role-form';
import { Chip } from '../chip/chip';
import { ChipBar } from './chip-bar';
import { recordUrl, Saved } from '../record-url';
import { Snackbar } from '../../../Services/snackbar';
import { TableSkeleton } from '../skeleton/skeleton';
import { Initials } from '../initials';
import { PageIcon } from '../page-icon';
import { PageSize, pageSizeFor, rememberPageSize } from '../page-size';

const READ = 2;
const CREATE = 3;
const UPDATE = 4;
const DELETE = 5;

@Component({
  imports: [
    ActiveToggle,
    PageIcon,
    PageSize,
    Initials,
    Chip,
    ChipBar,
    ConfirmDialog,
    DatePipe,
    RoleForm,
    TableSkeleton,
  ],
  selector: 'app-roles',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './roles.html',
})
export class RolesPage {
  private readonly roles = inject(Roles);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();
  private readonly url = recordUrl();
  private readonly chipBar = viewChild(ChipBar);
  /** Recria o formulário, que busca o registro de novo, com a versão atual. */
  protected readonly revision = signal(0);

  protected readonly query = signal<RoleQuery>({
    page: 1,
    pageSize: pageSizeFor('/roles'),
    search: '',
    sort: 'name',
    descending: false,
    roleTagIds: [],
  });
  protected readonly result = signal<Page<RoleItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly pending = signal('');
  protected readonly confirming = signal<RoleItem | null>(null);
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
          ?.permissions.filter((p) => p.url === '/roles')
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
    { key: 'description', label: 'Descrição' },
    { key: 'createdAt', label: 'Criado em' },
  ] as const;

  constructor() {
    this.reload
      .pipe(
        tap(() => this.loading.set(true)),
        debounce((delay) => timer(delay)),
        // Uma busca nova cancela a anterior: a resposta atrasada não sobrescreve a atual.
        switchMap(() =>
          this.roles.list(this.query()).pipe(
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
    this.url.watch((id) => this.show(id));
  }

  /** O Administrador tem acesso total e não muda. */
  protected isAdministratorRole(role: RoleItem): boolean {
    return role.id === ADMINISTRATOR_ROLE_ID;
  }

  protected search(term: string): void {
    this.change({ search: term, page: 1 }, 300);
  }

  protected filterByChips(roleTagIds: string[]): void {
    this.change({ roleTagIds, page: 1 });
  }

  /** O chip excluído deixa o filtro, e a listagem é relida sem ele. */
  protected chipDeleted(id: string): void {
    this.filterByChips((this.query().roleTagIds ?? []).filter((x) => x !== id));
  }

  protected sortBy(sort: RoleQuery['sort']): void {
    const current = this.query();
    this.change({ sort, descending: current.sort === sort && !current.descending, page: 1 });
  }

  protected goTo(page: number): void {
    this.change({ page });
  }

  /** Volta à primeira página: a atual pode deixar de existir. */
  protected resize(pageSize: number): void {
    rememberPageSize('/roles', pageSize);
    this.change({ pageSize, page: 1 });
  }

  protected ask(role: RoleItem): void {
    if (this.pending()) {
      return;
    }
    this.notice.set('');
    this.confirming.set(role);
  }

  protected remove(role: RoleItem): void {
    this.confirming.set(null);
    this.pending.set(role.id);
    this.roles
      .delete(role.id)
      .pipe(finalize(() => this.pending.set('')))
      .subscribe({
        next: () => {
          this.snackbar.show(`${role.name} foi excluído.`);
          // Sem o último item, a página atual deixa de existir.
          const page = this.query().page;
          if (page > 1 && this.result()?.items.length === 1) {
            this.goTo(page - 1);
          } else {
            this.load();
          }
        },
        // A API recusa excluir perfil atribuído a usuários e explica o motivo.
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  /** Busca de novo a página atual, com a mesma busca e os mesmos filtros. */
  protected refresh(): void {
    this.notice.set('');
    this.load();
    this.chipBar()?.load();
  }

  protected open(id: string): void {
    this.notice.set('');
    this.url.open('/roles', id);
  }

  protected saved({ id, close }: Saved): void {
    this.snackbar.show(this.editing() ? 'Alterações salvas.' : 'Perfil cadastrado.');
    if (close) {
      this.close();
    } else if (!this.editing()) {
      // O cadastro novo continua aberto, agora no endereço dele.
      this.url.open('/roles', id, true);
    } else {
      this.revision.update((n) => n + 1);
    }
  }

  protected close(): void {
    this.url.close('/roles', this.editing() === '');
  }

  private show(id: string | null): void {
    this.editing.set(id);
    if (id === null) {
      this.load();
    }
  }

  private change(part: Partial<RoleQuery>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, ...part }));
    this.load(delay);
  }

  private load(delay = 0): void {
    this.reload.next(delay);
  }
}

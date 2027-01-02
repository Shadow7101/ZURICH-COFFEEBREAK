import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  catchError,
  debounce,
  EMPTY,
  finalize,
  Observable,
  Subject,
  switchMap,
  tap,
  timer,
} from 'rxjs';
import { Access } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { Page, PROTECTED_USER_ID, UserItem, UserQuery, Users } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { UserForm } from './user-form';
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

interface Confirmation {
  userId: string;
  heading: string;
  message: string;
  action: string;
  danger: boolean;
  run: () => Observable<void>;
  done: string;
  removes: boolean;
}

@Component({
  imports: [PageIcon, PageSize, Initials, ConfirmDialog, UserForm, TableSkeleton],
  selector: 'app-users',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './users.html',
})
export class UsersPage {
  private readonly users = inject(Users);
  private readonly auth = inject(Auth);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();
  private readonly url = recordUrl();
  /** Recria o formulário, que busca o registro de novo, com a versão atual. */
  protected readonly revision = signal(0);

  protected readonly query = signal<UserQuery>({
    page: 1,
    pageSize: pageSizeFor('/users'),
    search: '',
    sort: 'name',
    descending: false,
  });
  protected readonly result = signal<Page<UserItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly pending = signal('');
  protected readonly confirming = signal<Confirmation | null>(null);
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
          ?.permissions.filter((p) => p.url === '/users')
          .map((p) => p.securityActionId),
      ),
  );
  protected readonly canCreate = computed(() => this.actions().has(CREATE));
  protected readonly canEdit = computed(
    () => this.actions().has(READ) && this.actions().has(UPDATE),
  );
  protected readonly canBlock = computed(() => this.actions().has(UPDATE));

  private readonly canDelete = computed(() => this.actions().has(DELETE));

  protected readonly columns = [
    { key: 'name', label: 'Nome' },
    { key: 'email', label: 'E-mail' },
    { key: 'position', label: 'Cargo' },
  ] as const;

  constructor() {
    this.reload
      .pipe(
        tap(() => this.loading.set(true)),
        debounce((delay) => timer(delay)),
        // Uma busca nova cancela a anterior: a resposta atrasada não sobrescreve a atual.
        switchMap(() =>
          this.users.list(this.query()).pipe(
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

  protected search(term: string): void {
    this.change({ search: term, page: 1 }, 300);
  }

  protected sortBy(sort: UserQuery['sort']): void {
    const current = this.query();
    this.change({ sort, descending: current.sort === sort && !current.descending, page: 1 });
  }

  protected goTo(page: number): void {
    this.change({ page });
  }

  /** Volta à primeira página: a atual pode deixar de existir. */
  protected resize(pageSize: number): void {
    rememberPageSize('/users', pageSize);
    this.change({ pageSize, page: 1 });
  }

  protected isProtected(user: UserItem): boolean {
    return user.id === PROTECTED_USER_ID;
  }

  protected isSelf(user: UserItem): boolean {
    return user.id === this.auth.user()?.id;
  }

  /** O Admin só é alterado por ele mesmo. */
  protected editable(user: UserItem): boolean {
    return this.canEdit() && (!this.isProtected(user) || this.isSelf(user));
  }

  protected blockable(user: UserItem): boolean {
    return this.canBlock() && !this.isProtected(user) && !this.isSelf(user);
  }

  protected deletable(user: UserItem): boolean {
    return this.canDelete() && !this.isProtected(user) && !this.isSelf(user);
  }

  protected remove(user: UserItem): void {
    this.ask(user, {
      heading: 'Excluir usuário',
      message: `Excluir ${user.name}? A ação não pode ser desfeita pela tela.`,
      action: 'Excluir',
      danger: true,
      run: () => this.users.delete(user.id),
      done: `${user.name} foi excluído.`,
      removes: true,
    });
  }

  protected toggleBlock(user: UserItem): void {
    const block = user.isActive;
    this.ask(user, {
      heading: block ? 'Desabilitar usuário' : 'Habilitar usuário',
      message: block
        ? `Desabilitar ${user.name}? As sessões abertas serão encerradas.`
        : `Habilitar ${user.name}?`,
      action: block ? 'Desabilitar' : 'Habilitar',
      danger: block,
      run: () => this.users.setBlocked(user.id, block),
      done: `${user.name} foi ${block ? 'desabilitado' : 'habilitado'}.`,
      removes: false,
    });
  }

  protected confirm(): void {
    const request = this.confirming();
    if (!request) {
      return;
    }

    this.confirming.set(null);
    this.pending.set(request.userId);
    request
      .run()
      .pipe(finalize(() => this.pending.set('')))
      .subscribe({
        next: () => {
          this.snackbar.show(request.done);
          // Sem o último item, a página atual deixa de existir.
          const page = this.query().page;
          if (request.removes && page > 1 && this.result()?.items.length === 1) {
            this.goTo(page - 1);
          } else {
            this.load();
          }
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  private ask(user: UserItem, request: Omit<Confirmation, 'userId'>): void {
    if (this.pending()) {
      return;
    }

    this.notice.set('');
    this.confirming.set({ ...request, userId: user.id });
  }

  /** Busca de novo a página atual, com a mesma busca e os mesmos filtros. */
  protected refresh(): void {
    this.notice.set('');
    this.load();
  }

  protected open(id: string): void {
    this.notice.set('');
    this.url.open('/users', id);
  }

  protected saved({ id, close, warning }: Saved & { warning: string }): void {
    this.snackbar.show(this.editing() ? 'Alterações salvas.' : 'Usuário cadastrado.');
    this.notice.set(warning);
    if (close) {
      this.close();
    } else if (!this.editing()) {
      // O cadastro novo continua aberto, agora no endereço dele.
      this.url.open('/users', id, true);
    } else {
      this.revision.update((n) => n + 1);
    }
  }

  protected close(): void {
    this.url.close('/users', this.editing() === '');
  }

  private show(id: string | null): void {
    this.editing.set(id);
    if (id === null) {
      this.load();
    }
  }

  private change(part: Partial<UserQuery>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, ...part }));
    this.load(delay);
  }

  private load(delay = 0): void {
    this.reload.next(delay);
  }
}

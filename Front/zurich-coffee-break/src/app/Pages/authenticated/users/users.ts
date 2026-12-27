import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounce, EMPTY, finalize, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { Page, PROTECTED_USER_ID, UserItem, UserQuery, Users } from '../../../Services/users';
import { UserForm } from './user-form';

const READ = 2;
const CREATE = 3;
const UPDATE = 4;

@Component({
  imports: [UserForm],
  selector: 'app-users',
  styleUrls: ['../content.css', './users.css'],
  templateUrl: './users.html',
})
export class UsersPage {
  private readonly users = inject(Users);
  private readonly auth = inject(Auth);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();

  protected readonly query = signal<UserQuery>({
    page: 1,
    search: '',
    sort: 'name',
    descending: false,
  });
  protected readonly result = signal<Page<UserItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly pending = signal('');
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
          ?.permissions.filter((p) => p.url === '/users')
          .map((p) => p.securityActionId),
      ),
  );
  protected readonly canCreate = computed(() => this.actions().has(CREATE));
  protected readonly canEdit = computed(
    () => this.actions().has(READ) && this.actions().has(UPDATE),
  );
  protected readonly canBlock = computed(() => this.actions().has(UPDATE));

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
    this.load();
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

  protected toggleBlock(user: UserItem): void {
    const block = user.isActive;
    const question = block
      ? `Bloquear ${user.name}? As sessões abertas serão encerradas.`
      : `Desbloquear ${user.name}?`;
    if (this.pending() || !confirm(question)) {
      return;
    }

    this.notice.set('');
    this.info.set('');
    this.pending.set(user.id);
    this.users
      .setBlocked(user.id, block)
      .pipe(finalize(() => this.pending.set('')))
      .subscribe({
        next: () => {
          this.info.set(`${user.name} foi ${block ? 'bloqueado' : 'desbloqueado'}.`);
          this.load();
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  protected open(id: string): void {
    this.notice.set('');
    this.info.set('');
    this.editing.set(id);
  }

  protected saved(): void {
    this.info.set(this.editing() ? 'Alterações salvas.' : 'Usuário cadastrado.');
    this.editing.set(null);
    this.load();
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

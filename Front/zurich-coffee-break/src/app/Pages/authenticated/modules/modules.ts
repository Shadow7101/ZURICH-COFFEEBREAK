import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounce, EMPTY, finalize, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { ActiveToggle } from '../active-toggle/active-toggle';
import { errorMessage } from '../../../Services/error-message';
import { ModuleItem, ModuleQuery, Modules, SYSTEM_MODULE_IDS } from '../../../Services/modules';
import { Page } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { ModuleForm } from './module-form';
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
  imports: [ActiveToggle,PageIcon, PageSize, ConfirmDialog, ModuleForm, TableSkeleton],
  selector: 'app-modules',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './modules.html',
})
export class ModulesPage {
  private readonly modules = inject(Modules);
  private readonly access = inject(Access);
  private readonly reload = new Subject<number>();
  private readonly url = recordUrl();
  /** Recria o formulário, que busca o registro de novo, com a versão atual. */
  protected readonly revision = signal(0);

  protected readonly query = signal<ModuleQuery>({
    page: 1,
    pageSize: pageSizeFor('/modules'),
    search: '',
    sort: 'displayOrder',
    descending: false,
  });
  protected readonly result = signal<Page<ModuleItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly pending = signal('');
  protected readonly confirming = signal<ModuleItem | null>(null);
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
          ?.permissions.filter((p) => p.url === '/modules')
          .map((p) => p.securityActionId),
      ),
  );
  protected readonly canCreate = computed(() => this.actions().has(CREATE));
  protected readonly canEdit = computed(
    () => this.actions().has(READ) && this.actions().has(UPDATE),
  );
  protected readonly canDelete = computed(() => this.actions().has(DELETE));

  protected readonly columns = [
    { key: 'displayOrder', label: 'Ordem' },
    { key: 'name', label: 'Nome' },
  ] as const;

  constructor() {
    this.reload
      .pipe(
        tap(() => this.loading.set(true)),
        debounce((delay) => timer(delay)),
        // Uma busca nova cancela a anterior: a resposta atrasada não sobrescreve a atual.
        switchMap(() =>
          this.modules.list(this.query()).pipe(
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

  protected isSystem(module: ModuleItem): boolean {
    return SYSTEM_MODULE_IDS.includes(module.id);
  }

  /** Módulos do sistema sustentam as permissões: só o Administrador os altera. */
  protected changeable(module: ModuleItem): boolean {
    return !this.isSystem(module) || !!this.access.data()?.isAdministrator;
  }

  protected search(term: string): void {
    this.change({ search: term, page: 1 }, 300);
  }

  protected sortBy(sort: ModuleQuery['sort']): void {
    const current = this.query();
    this.change({ sort, descending: current.sort === sort && !current.descending, page: 1 });
  }

  protected goTo(page: number): void {
    this.change({ page });
  }

  /** Volta à primeira página: a atual pode deixar de existir. */
  protected resize(pageSize: number): void {
    rememberPageSize('/modules', pageSize);
    this.change({ pageSize, page: 1 });
  }

  protected ask(module: ModuleItem): void {
    if (this.pending()) {
      return;
    }
    this.notice.set('');
    this.confirming.set(module);
  }

  protected remove(module: ModuleItem): void {
    this.confirming.set(null);
    this.pending.set(module.id);
    this.modules
      .delete(module.id)
      .pipe(finalize(() => this.pending.set('')))
      .subscribe({
        next: () => {
          this.snackbar.show(`${module.name} foi excluído.`);
          // Sem o último item, a página atual deixa de existir.
          const page = this.query().page;
          if (page > 1 && this.result()?.items.length === 1) {
            this.goTo(page - 1);
          } else {
            this.load();
          }
          this.access.reload();
        },
        // A API recusa excluir módulo com recursos e explica o motivo.
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  /** Busca de novo a página atual, com a mesma busca e os mesmos filtros. */
  protected refresh(): void {
    this.notice.set('');
    this.load();
  }

  protected open(id: string): void {
    this.notice.set('');
    this.url.open('/modules', id);
  }

  protected saved({ id, close }: Saved): void {
    this.snackbar.show(this.editing() ? 'Alterações salvas.' : 'Módulo cadastrado.');
    if (close) {
      this.close();
    } else if (!this.editing()) {
      // O cadastro novo continua aberto, agora no endereço dele.
      this.url.open('/modules', id, true);
    } else {
      this.revision.update((n) => n + 1);
    }
    this.access.reload(); // o nome e a ordem aparecem no menu
  }

  protected close(): void {
    this.url.close('/modules', this.editing() === '');
  }

  private show(id: string | null): void {
    this.editing.set(id);
    if (id === null) {
      this.load();
    }
  }

  private change(part: Partial<ModuleQuery>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, ...part }));
    this.load(delay);
  }

  private load(delay = 0): void {
    this.reload.next(delay);
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounce, EMPTY, finalize, Subject, switchMap, tap, timer } from 'rxjs';
import { Access } from '../../../Services/access';
import { ActiveToggle } from '../active-toggle/active-toggle';
import { errorMessage } from '../../../Services/error-message';
import { ModuleItem, Modules } from '../../../Services/modules';
import { ResourceItem, ResourceQuery, Resources } from '../../../Services/resources';
import { Page } from '../../../Services/users';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { ResourceForm } from './resource-form';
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
  imports: [ActiveToggle,PageIcon, PageSize, ConfirmDialog, ResourceForm, TableSkeleton],
  selector: 'app-resources',
  styleUrls: ['../content.css', '../list.css'],
  templateUrl: './resources.html',
})
export class ResourcesPage {
  private readonly resources = inject(Resources);
  private readonly access = inject(Access);
  private readonly modules = inject(Modules);
  private readonly reload = new Subject<number>();
  private readonly url = recordUrl();
  /** Recria o formulário, que busca o registro de novo, com a versão atual. */
  protected readonly revision = signal(0);

  protected readonly query = signal<ResourceQuery>({
    page: 1,
    pageSize: pageSizeFor('/resources'),
    search: '',
    sort: '',
    descending: false,
  });
  protected readonly moduleOptions = signal<ModuleItem[]>([]);
  protected readonly result = signal<Page<ResourceItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly pending = signal('');
  protected readonly confirming = signal<ResourceItem | null>(null);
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
          ?.permissions.filter((p) => p.url === '/resources')
          .map((p) => p.securityActionId),
      ),
  );
  protected readonly canCreate = computed(() => this.actions().has(CREATE));
  protected readonly canEdit = computed(
    () => this.actions().has(READ) && this.actions().has(UPDATE),
  );
  protected readonly canDelete = computed(() => this.actions().has(DELETE));

  protected readonly columns = [
    { key: 'moduleName', label: 'Módulo' },
    { key: 'name', label: 'Nome' },
    { key: 'url', label: 'Url' },
  ] as const;

  constructor() {
    this.reload
      .pipe(
        tap(() => this.loading.set(true)),
        debounce((delay) => timer(delay)),
        // Uma busca nova cancela a anterior: a resposta atrasada não sobrescreve a atual.
        switchMap(() =>
          this.resources.list(this.query()).pipe(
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
    // Quem não pode listar módulos fica só sem o filtro.
    this.modules
      .list({ page: 1, pageSize: 100, search: '', sort: 'displayOrder', descending: false })
      .pipe(catchError(() => EMPTY))
      .subscribe((page) => this.moduleOptions.set(page.items));
    // Carrega a listagem sempre que o endereço volta a ela.
    this.url.watch((id) => this.show(id));
  }

  /** Recursos do sistema sustentam as permissões: só o Administrador os altera. */
  protected editable(resource: ResourceItem): boolean {
    return this.canEdit() && (!resource.isSystem || !!this.access.data()?.isAdministrator);
  }

  protected search(term: string): void {
    this.change({ search: term, page: 1 }, 300);
  }

  protected filterByModule(moduleId: string): void {
    this.change({ moduleId: moduleId || undefined, page: 1 });
  }

  protected sortBy(sort: ResourceQuery['sort']): void {
    const current = this.query();
    this.change({ sort, descending: current.sort === sort && !current.descending, page: 1 });
  }

  protected goTo(page: number): void {
    this.change({ page });
  }

  /** Volta à primeira página: a atual pode deixar de existir. */
  protected resize(pageSize: number): void {
    rememberPageSize('/resources', pageSize);
    this.change({ pageSize, page: 1 });
  }

  protected ask(resource: ResourceItem): void {
    if (this.pending()) {
      return;
    }
    this.notice.set('');
    this.confirming.set(resource);
  }

  protected remove(resource: ResourceItem): void {
    this.confirming.set(null);
    this.pending.set(resource.id);
    this.resources
      .delete(resource.id)
      .pipe(finalize(() => this.pending.set('')))
      .subscribe({
        next: () => {
          this.snackbar.show(`${resource.name} foi excluído.`);
          // Sem o último item, a página atual deixa de existir.
          const page = this.query().page;
          if (page > 1 && this.result()?.items.length === 1) {
            this.goTo(page - 1);
          } else {
            this.load();
          }
          this.access.reload();
        },
        // A API recusa excluir recurso com filhos ou privilégios e explica o motivo.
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
    this.url.open('/resources', id);
  }

  protected saved({ id, close }: Saved): void {
    this.snackbar.show(this.editing() ? 'Alterações salvas.' : 'Recurso cadastrado.');
    if (close) {
      this.close();
    } else if (!this.editing()) {
      // O cadastro novo continua aberto, agora no endereço dele.
      this.url.open('/resources', id, true);
    } else {
      this.revision.update((n) => n + 1);
    }
    this.access.reload(); // o recurso pode aparecer no menu
  }

  protected close(): void {
    this.url.close('/resources', this.editing() === '');
  }

  private show(id: string | null): void {
    this.editing.set(id);
    if (id === null) {
      this.load();
    }
  }

  private change(part: Partial<ResourceQuery>, delay = 0): void {
    this.notice.set('');
    this.query.update((query) => ({ ...query, ...part }));
    this.load(delay);
  }

  private load(delay = 0): void {
    this.reload.next(delay);
  }
}

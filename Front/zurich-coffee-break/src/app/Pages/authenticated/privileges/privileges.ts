import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { concat, finalize, forkJoin, Observable, toArray } from 'rxjs';
import { Access } from '../../../Services/access';
import { errorMessage } from '../../../Services/error-message';
import { ACTIONS, Privileges, SCOPES } from '../../../Services/privileges';
import { ResourceItem, Resources } from '../../../Services/resources';
import { ADMINISTRATOR_ROLE_ID, RoleItem, RolePrivilege, Roles } from '../../../Services/roles';
import { SplitButton } from '../split-button/split-button';
import { Snackbar } from '../../../Services/snackbar';
import { TableSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

const CREATE = 3;
const UPDATE = 4;
const DELETE = 5;
const APPROVE = 6;
const RECEIVE = 7;

/** Permissões de um perfil: recursos nas linhas, ações nas colunas e o escopo em cada célula. */
@Component({
  imports: [PageIcon, SplitButton, TableSkeleton],
  selector: 'app-privileges',
  styleUrls: ['../content.css', '../list.css', './privileges.css'],
  templateUrl: './privileges.html',
})
export class PrivilegesPage {
  private readonly roles = inject(Roles);
  private readonly resources = inject(Resources);
  private readonly privileges = inject(Privileges);
  private readonly access = inject(Access);
  private readonly router = inject(Router);

  protected readonly actions = ACTIONS;
  protected readonly scopes = SCOPES;
  protected readonly roleOptions = signal<RoleItem[]>([]);
  protected readonly rows = signal<ResourceItem[]>([]);
  protected readonly roleId = signal('');
  /** Vazio: todos os módulos. Filtrar só esconde linhas; as alterações pendentes continuam. */
  protected readonly moduleId = signal('');
  protected readonly moduleOptions = computed(() =>
    [...new Map(this.rows().map((r) => [r.moduleId, r.moduleName]))].map(([id, name]) => ({
      id,
      name,
    })),
  );
  protected readonly visibleRows = computed(() =>
    this.rows().filter((r) => !this.moduleId() || r.moduleId === this.moduleId()),
  );
  protected readonly loading = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private readonly snackbar = inject(Snackbar);

  /** O que está gravado e o que foi escolhido na tela, por recurso e ação. */
  private readonly saved = signal(new Map<string, RolePrivilege>());
  private readonly chosen = signal(new Map<string, number>());
  protected readonly changes = computed(() => this.chosen().size);

  // Só decidem o que aparece: a API confere cada chamada e não deixa conceder mais do que se tem.
  private readonly mine = computed(
    () =>
      new Set(
        this.access
          .data()
          ?.permissions.filter((p) => p.url === '/privileges')
          .map((p) => p.securityActionId),
      ),
  );
  protected readonly canSave = computed(() =>
    [CREATE, UPDATE, DELETE].some((action) => this.mine().has(action)),
  );

  constructor() {
    forkJoin({
      roles: this.roles.list({ page: 1, pageSize: 100, search: '', sort: 'name', descending: false }),
      resources: this.resources.list({
        page: 1,
        pageSize: 100,
        search: '',
        sort: '',
        descending: false,
      }),
    }).subscribe({
      next: ({ roles, resources }) => {
        // O Administrador tem acesso total sem consultar permissões.
        this.roleOptions.set(roles.items.filter((r) => r.id !== ADMINISTRATOR_ROLE_ID));
        this.rows.set(resources.items);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected select(roleId: string): void {
    this.roleId.set(roleId);
    this.notice.set('');
    this.load();
  }

  protected scope(resourceId: string, actionId: number): number {
    const key = `${resourceId}|${actionId}`;
    return this.chosen().get(key) ?? this.saved().get(key)?.scopeId ?? 0;
  }

  protected changed(resourceId: string, actionId: number): boolean {
    return this.chosen().has(`${resourceId}|${actionId}`);
  }

  /** Conceder exige criar; mudar ou retirar exige alterar ou excluir. */
  protected locked(resourceId: string, actionId: number): boolean {
    const exists = this.saved().has(`${resourceId}|${actionId}`);
    return (
      this.pending() ||
      // Aprovar e receber só existem nos pedidos.
      ((actionId === APPROVE || actionId === RECEIVE) && !this.rows().some((r) => r.id === resourceId && r.url === '/orders')) ||
      (exists ? !this.mine().has(UPDATE) && !this.mine().has(DELETE) : !this.mine().has(CREATE))
    );
  }

  protected choose(resourceId: string, actionId: number, scopeId: number): void {
    const key = `${resourceId}|${actionId}`;
    this.chosen.update((current) => {
      const next = new Map(current);
      if (scopeId === (this.saved().get(key)?.scopeId ?? 0)) {
        next.delete(key);
      } else {
        next.set(key, scopeId);
      }
      return next;
    });
  }

  protected discard(): void {
    this.chosen.set(new Map());
    this.notice.set('');
  }

  /** `close`: sai da tela depois de gravar. */
  protected save(close = false): void {
    if (this.pending() || !this.changes()) {
      return;
    }

    const roleId = this.roleId();
    const calls: Observable<unknown>[] = [...this.chosen()].map(([key, scopeId]) => {
      const current = this.saved().get(key);
      const [resourceId, actionId] = key.split('|');
      const data = { roleId, resourceId, securityActionId: Number(actionId), scopeId };
      if (!current) {
        return this.privileges.create(data);
      }
      return scopeId
        ? this.privileges.update(current.id, { ...data, version: current.version })
        : this.privileges.delete(current.id);
    });

    this.notice.set('');
    this.pending.set(true);
    // Uma por vez: a primeira recusa interrompe as demais.
    concat(...calls)
      .pipe(
        toArray(),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          this.access.reload(); // o perfil alterado pode ser o do próprio usuário
          this.snackbar.show('Permissões salvas.');
          if (close) {
            void this.router.navigateByUrl('/home');
            return;
          }
          this.load();
        },
        error: (error: HttpErrorResponse) => {
          this.notice.set(`${errorMessage(error)} Parte das alterações pode ter sido gravada.`);
          this.load();
        },
      });
  }

  private load(): void {
    const roleId = this.roleId();
    this.saved.set(new Map());
    this.chosen.set(new Map());
    if (!roleId) {
      return;
    }

    this.loading.set(true);
    this.roles.get(roleId).subscribe({
      next: (role) => {
        if (roleId !== this.roleId()) {
          return; // outro perfil foi escolhido enquanto este carregava
        }
        this.saved.set(
          new Map(role.privileges.map((p) => [`${p.resourceId}|${p.securityActionId}`, p])),
        );
        this.loading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.notice.set(errorMessage(error));
        this.loading.set(false);
        this.roleId.set('');
      },
    });
  }
}

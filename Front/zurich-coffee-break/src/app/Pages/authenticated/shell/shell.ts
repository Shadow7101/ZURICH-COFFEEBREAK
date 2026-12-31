import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Access, MenuItem } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { Skeleton } from '../skeleton/skeleton';

/** Mesmo ponto de quebra do shell.css. */
const NARROW_SCREEN = '(max-width: 45rem)';

/** Moldura da área interna: cabeçalho, menu por módulo e a tela atual. */
@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet, Skeleton],
  selector: 'app-shell',
  styleUrl: './shell.css',
  templateUrl: './shell.html',
})
export class Shell {
  protected readonly auth = inject(Auth);
  protected readonly access = inject(Access);
  private readonly router = inject(Router);

  private readonly narrow = window.matchMedia?.(NARROW_SCREEN);

  /** Começa aberto em tela larga e fechado em tela estreita. */
  protected readonly menuOpen = signal(!this.narrow?.matches);
  protected readonly notice = signal('');

  /** Os itens agrupados por módulo, na ordem em que a API devolve. */
  protected readonly modules = computed(() => {
    const groups = new Map<string, MenuItem[]>();
    for (const item of this.access.data()?.menu ?? []) {
      groups.set(item.module, [...(groups.get(item.module) ?? []), item]);
    }
    return [...groups].map(([name, items]) => ({ name, items }));
  });

  constructor() {
    // Ao cruzar o ponto de quebra, o menu volta ao padrão do novo tamanho.
    const reset = () => this.menuOpen.set(!this.narrow?.matches);
    this.narrow?.addEventListener('change', reset);
    inject(DestroyRef).onDestroy(() => this.narrow?.removeEventListener('change', reset));

    this.access.load().subscribe({
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  /** Em tela estreita o menu ocupa o topo do conteúdo: escolher um item o fecha. */
  protected closeOnNarrow(): void {
    if (this.narrow?.matches) {
      this.menuOpen.set(false);
    }
  }

  protected logout(): void {
    this.notice.set('');
    this.auth.logout().subscribe({
      next: () => this.router.navigate(['/login']),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { Access, MenuItem } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { Skeleton } from '../skeleton/skeleton';
import { Theme } from '../../../Services/theme';
import { MenuIcon } from './menu-icon';
import { Initials } from '../initials';

/** Mesmo ponto de quebra do shell.css. */
const NARROW_SCREEN = '(max-width: 45rem)';

/** Moldura da área interna: menu lateral por módulo e a tela atual. */
@Component({
  imports: [Initials, MenuIcon, RouterLink, RouterLinkActive, RouterOutlet, Skeleton],
  selector: 'app-shell',
  styleUrl: './shell.css',
  templateUrl: './shell.html',
})
export class Shell {
  protected readonly auth = inject(Auth);
  protected readonly access = inject(Access);
  protected readonly theme = inject(Theme);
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

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );

  /** O módulo da tela atual. */
  protected readonly currentModule = computed(() => {
    const path = this.url().split(/[?#]/)[0];
    return this.modules().find((module) =>
      module.items.some((item) => path === item.url || path.startsWith(`${item.url}/`)),
    )?.name;
  });

  /** Módulo escolhido no menu; vale até a próxima navegação. Vazio fecha todos. */
  private readonly chosenModule = linkedSignal<string, string | null>({
    source: this.url,
    computation: () => null,
  });

  /** Um módulo aberto por vez: o escolhido, o da tela atual ou o primeiro. */
  protected readonly openModule = computed(
    () => this.chosenModule() ?? this.currentModule() ?? this.modules()[0]?.name,
  );

  constructor() {
    // Ao cruzar o ponto de quebra, o menu volta ao padrão do novo tamanho.
    const reset = () => this.menuOpen.set(!this.narrow?.matches);
    this.narrow?.addEventListener('change', reset);
    inject(DestroyRef).onDestroy(() => this.narrow?.removeEventListener('change', reset));

    this.access.load().subscribe({
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  /** Com o menu recolhido só há ícones: escolher um módulo o expande. */
  protected toggleModule(name: string): void {
    const collapsed = !this.menuOpen();
    this.menuOpen.set(true);
    this.chosenModule.set(!collapsed && this.openModule() === name ? '' : name);
  }

  /** Em tela estreita o menu aberto cobre o conteúdo: escolher um item o recolhe. */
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

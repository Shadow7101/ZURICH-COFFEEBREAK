import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Access, MenuItem } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';

/** Moldura da área interna: cabeçalho, menu por módulo e a tela atual. */
@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-shell',
  styleUrl: './shell.css',
  templateUrl: './shell.html',
})
export class Shell {
  protected readonly auth = inject(Auth);
  private readonly access = inject(Access);
  private readonly router = inject(Router);

  protected readonly menuOpen = signal(false);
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
    this.access.load().subscribe({
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected logout(): void {
    this.notice.set('');
    this.auth.logout().subscribe({
      next: () => this.router.navigate(['/login']),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

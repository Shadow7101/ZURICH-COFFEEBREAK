import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import { Access } from '../../../Services/access';
import { PageIcon } from '../page-icon';

@Component({
  imports: [PageIcon, RouterLink],
  selector: 'app-unavailable',
  styleUrls: ['../content.css'],
  template: `
    <h1><app-page-icon />{{ name() }}</h1>
    <p class="suave">Esta tela ainda não foi construída.</p>
    <a routerLink="/home">Voltar ao início</a>
  `,
})
export class Unavailable {
  private readonly router = inject(Router);
  private readonly access = inject(Access);

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url),
    ),
    { initialValue: this.router.url },
  );

  protected readonly name = computed(
    () => this.access.data()?.menu.find((item) => item.url === this.url())?.resource ?? 'Em breve',
  );
}

import { Component, computed, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter, map } from 'rxjs';
import { MenuIcon } from './shell/menu-icon';

/** O ícone da tela ao lado do título, o mesmo do menu. Sem `name`, vale o endereço atual. */
@Component({
  imports: [MenuIcon],
  selector: 'app-page-icon',
  template: `<app-menu-icon [name]="name() || screen()" [size]="26" />`,
  styles: `
    :host {
      display: flex;
      flex: none;
      color: var(--cor-link);
    }
  `,
})
export class PageIcon {
  readonly name = input('');

  private readonly router = inject(Router);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  // `/orders/123?x` é a tela `/orders`.
  protected readonly screen = computed(() => '/' + (this.url().split(/[/?#]/)[1] ?? ''));
}

import { Component, computed, input } from '@angular/core';

/** Traçados em 24×24. As telas são chaveadas pela URL e os módulos, pelo nome do seed. */
const ICONS: Record<string, string> = {
  logo: 'M5 8h11v5a5 5 0 0 1-5 5h-1a5 5 0 0 1-5-5zM16 9h1.5a2.5 2.5 0 0 1 0 5H16M8 3v2M12 3v2M4 21h13',
  seta: 'M9 6l6 6-6 6',
  senha: 'M9 11a4 4 0 1 0 0 8 4 4 0 0 0 0-8M12 12l8-8M16 8l3 3',
  sair: 'M10 4H4v16h6M9 12h11M16 8l4 4-4 4',
  claro:
    'M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8M12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.500 1.500M17.500 17.500L19 19M19 5l-1.500 1.500M6.500 17.500L5 19',
  escuro: 'M20 14.500A8.500 8.500 0 0 1 9.500 4a8.500 8.500 0 1 0 10.500 10.500z',
  '/profile': 'M12 4a4 4 0 1 0 0 8 4 4 0 0 0 0-8M4 21a8 8 0 0 1 16 0',
  '/home': 'M3 10l9-7 9 7v10a1 1 0 0 1-1 1h-5v-7H9v7H4a1 1 0 0 1-1-1z',

  'Coffee Break':
    'M5 8h11v5a5 5 0 0 1-5 5h-1a5 5 0 0 1-5-5zM16 9h1.5a2.5 2.5 0 0 1 0 5H16M8 3v2M12 3v2M4 21h13',
  Administração: 'M4 6h10M18 6h2M4 12h2M10 12h10M4 18h10M18 18h2M14 4v4M6 10v4M14 16v4',
  Segurança: 'M12 3l8 3v5c0 5-3.5 8.5-8 10-4.500-1.500-8-5-8-10V6z',
  Localidades: 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18M3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18',

  '/orders': 'M3 7h18v13a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2zM8 7V6a4 4 0 0 1 8 0v1',
  '/products': 'M12 3l8 4.500v9L12 21l-8-4.500v-9zM4 7.500l8 4.500 8-4.500M12 12v9',
  '/suppliers': 'M4 10v10h16V10M3 10l2-6h14l2 6zM10 20v-5h4v5',
  '/event-locations':
    'M12 21s-7-6-7-11a7 7 0 0 1 14 0c0 5-7 11-7 11M12 8a2 2 0 1 0 0 4 2 2 0 0 0 0-4',
  '/brands': 'M3 3h8l10 10-8 8L3 11zM7.500 7.500h.01',
  '/categories': 'M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z',
  '/users':
    'M9 5a3.500 3.500 0 1 0 0 7 3.500 3.500 0 0 0 0-7M2.500 20a6.500 6.500 0 0 1 13 0M17 11a3 3 0 0 0 0-6M18 14a6 6 0 0 1 3.500 6',
  '/units': 'M4 21V4h10v17M14 9h6v12M2 21h20M8 8h2M8 12h2M8 16h2',
  '/teams':
    'M12 4a3 3 0 1 0 0 6 3 3 0 0 0 0-6M6 20a6 6 0 0 1 12 0M4 9a2 2 0 1 0 0 4M20 9a2 2 0 1 1 0 4',
  '/holidays': 'M4 5h16v16H4zM4 10h16M8 3v4M16 3v4',
  '/roles': 'M4 4h16v16H4zM9 8a2 2 0 1 0 0 4 2 2 0 0 0 0-4M6 17a3 3 0 0 1 6 0M14 9h3M14 13h3',
  '/privileges': 'M5 11h14v10H5zM8 11V7a4 4 0 0 1 8 0v4',
  '/modules': 'M12 3l9 5-9 5-9-5zM3 13l9 5 9-5',
  '/resources': 'M9 3h6v5H9zM3 16h6v5H3zM15 16h6v5h-6zM12 8v4M6 16v-4h12v4',
  '/countries': 'M5 21V4h13l-2.500 4.500L18 13H5',
  '/states': 'M9 4L3 6v14l6-2 6 2 6-2V4l-6 2zM9 4v14M15 6v14',
};

/** Recursos e módulos cadastrados depois do seed. */
const FALLBACK = 'M12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6';

@Component({
  selector: 'app-menu-icon',
  template: `
    <svg viewBox="0 0 24 24" [attr.width]="size()" [attr.height]="size()" aria-hidden="true">
      <path [attr.d]="path()" />
    </svg>
  `,
  styles: `
    :host {
      display: flex;
      flex: none;
    }

    path {
      fill: none;
      stroke: currentColor;
      stroke-width: 1.8;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
})
export class MenuIcon {
  readonly name = input.required<string>();
  readonly size = input(20);

  protected readonly path = computed(() => ICONS[this.name()] ?? FALLBACK);
}

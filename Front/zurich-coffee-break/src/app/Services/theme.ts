import { DOCUMENT } from '@angular/common';
import { inject, Injectable, signal } from '@angular/core';

export type ThemeName = 'light' | 'dark';

const KEY = 'theme';

/**
 * Tema claro ou escuro. Sem escolha do usuário, segue o sistema; a escolha fica neste navegador.
 * As cores usam `light-dark()`, então basta trocar o `color-scheme` da página.
 */
@Injectable({ providedIn: 'root' })
export class Theme {
  private readonly root = inject(DOCUMENT).documentElement;
  private readonly system = window.matchMedia?.('(prefers-color-scheme: dark)');
  private readonly chosen = signal(this.stored());
  private readonly systemDark = signal(!!this.system?.matches);

  constructor() {
    this.system?.addEventListener('change', (event) => this.systemDark.set(event.matches));
    this.apply(this.chosen());
  }

  current(): ThemeName {
    return this.chosen() ?? (this.systemDark() ? 'dark' : 'light');
  }

  toggle(): void {
    const next = this.current() === 'dark' ? 'light' : 'dark';
    this.chosen.set(next);
    this.apply(next);
    try {
      localStorage.setItem(KEY, next);
    } catch {
      // Armazenamento bloqueado: a escolha vale só até recarregar.
    }
  }

  private apply(theme: ThemeName | null): void {
    this.root.style.colorScheme = theme ?? '';
  }

  private stored(): ThemeName | null {
    try {
      const value = localStorage.getItem(KEY);
      return value === 'light' || value === 'dark' ? value : null;
    } catch {
      return null;
    }
  }
}

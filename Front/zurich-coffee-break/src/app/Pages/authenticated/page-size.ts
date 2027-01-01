import { Component, input, output } from '@angular/core';

const SIZES = [10, 20, 50, 100];
/** O mesmo padrão da API. */
const DEFAULT = 20;

const key = (screen: string) => `pageSize:${screen}`;

/** Tamanho escolhido pelo usuário para a tela (o endereço dela, como `/users`), neste navegador. */
export function pageSizeFor(screen: string): number {
  try {
    const saved = Number(localStorage.getItem(key(screen)));
    return SIZES.includes(saved) ? saved : DEFAULT;
  } catch {
    // Armazenamento bloqueado pelo navegador: a tela funciona, só não lembra.
    return DEFAULT;
  }
}

export function rememberPageSize(screen: string, size: number): void {
  try {
    localStorage.setItem(key(screen), String(size));
  } catch {
    // Sem armazenamento, a escolha vale só enquanto a tela está aberta.
  }
}

/** Quantos registros a listagem mostra por página. */
@Component({
  selector: 'app-page-size',
  styles: `
    label {
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }
    select {
      padding: 0.375rem 0.5rem;
      font: inherit;
      color: inherit;
      background: var(--cor-cartao);
      border: 1px solid var(--cor-borda-campo);
      border-radius: var(--raio-controle);
    }
    select:focus-visible {
      outline: 2px solid var(--cor-link);
      outline-offset: 2px;
    }
  `,
  template: `
    <label>
      Por página
      <select (change)="sizeChange.emit(+$any($event.target).value)">
        @for (size of sizes; track size) {
          <option [value]="size" [selected]="size === (value() ?? fallback)">{{ size }}</option>
        }
      </select>
    </label>
  `,
})
export class PageSize {
  readonly value = input<number | undefined>(undefined);
  readonly sizeChange = output<number>();

  protected readonly sizes = SIZES;
  protected readonly fallback = DEFAULT;
}

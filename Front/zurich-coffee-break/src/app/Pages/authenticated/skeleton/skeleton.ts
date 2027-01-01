import { Component, computed, input, numberAttribute } from '@angular/core';

/** Número vira pixels; texto vai como está (`60%`, `2rem`). */
const size = (value: number | string) => (typeof value === 'number' ? `${value}px` : value);

/**
 * Bloco no lugar de um conteúdo que ainda não chegou da API, com as propriedades do Skeleton do Mantine.
 * É só decorativo: quem anuncia o carregamento são os conjuntos abaixo ou o `aria-busy` da tela.
 */
@Component({
  selector: 'app-skeleton',
  template: '',
  host: {
    'aria-hidden': 'true',
    '[class.parado]': '!animate()',
    '[style.height]': 'box().height',
    '[style.width]': 'box().width',
    '[style.border-radius]': 'box().radius',
  },
  // O atraso na entrada evita que respostas rápidas façam a tela piscar.
  styles: `
    :host {
      display: block;
      background: var(--cor-borda);
      opacity: 0;
      animation:
        surgir 0.2s 0.15s forwards,
        pulsar 1.5s 0.35s ease-in-out infinite;
    }
    :host.parado {
      animation: surgir 0.2s 0.15s forwards;
    }
    @keyframes surgir {
      to {
        opacity: 0.7;
      }
    }
    @keyframes pulsar {
      0%,
      100% {
        opacity: 0.7;
      }
      50% {
        opacity: 0.3;
      }
    }
    @media (prefers-reduced-motion: reduce) {
      :host {
        animation: surgir 0.2s 0.15s forwards;
      }
    }
  `,
})
export class Skeleton {
  readonly height = input<number | string>('1rem');
  readonly width = input<number | string>('100%');
  readonly radius = input<number | string>(4);
  /** Largura e raio passam a seguir a altura. */
  readonly circle = input(false);
  readonly animate = input(true);

  protected readonly box = computed(() => {
    const height = size(this.height());
    return this.circle()
      ? { height, width: height, radius: '50%' }
      : { height, width: size(this.width()), radius: size(this.radius()) };
  });
}

const range = (length: number) => Array.from({ length }, (_, index) => index);

/** Listagem em carregamento. */
@Component({
  selector: 'app-table-skeleton',
  imports: [Skeleton],
  host: { role: 'status', 'aria-label': 'Carregando' },
  template: `
    @for (row of lines(); track row) {
      <div class="linha">
        @for (column of cells(); track column) {
          <app-skeleton [width]="(row + column) % 3 === 0 ? '60%' : '85%'" />
        }
      </div>
    }
  `,
  styles: `
    :host {
      display: block;
      margin-top: 1rem;
      background: var(--grade-fundo);
      border: 1px solid var(--grade-borda);
      border-radius: var(--raio-controle);
    }
    .linha {
      display: grid;
      grid-auto-flow: column;
      grid-auto-columns: minmax(0, 1fr);
      gap: 1rem;
      align-items: center;
      height: 3rem;
      padding: 0 1rem;
      border-bottom: 1px solid var(--grade-divisoria);
    }
  `,
})
export class TableSkeleton {
  readonly columns = input(4, { transform: numberAttribute });
  readonly rows = input(5, { transform: numberAttribute });

  protected readonly cells = computed(() => range(this.columns()));
  protected readonly lines = computed(() => range(this.rows()));
}

/** Formulário em carregamento, na mesma grade do form.css. */
@Component({
  selector: 'app-form-skeleton',
  imports: [Skeleton],
  host: { role: 'status', 'aria-label': 'Carregando' },
  template: `
    @for (field of items(); track field) {
      <div>
        <app-skeleton width="35%" height="0.875rem" />
        <app-skeleton height="2.25rem" radius="var(--raio-controle)" />
      </div>
    }
  `,
  styles: `
    :host {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(16rem, 1fr));
      gap: 1.25rem;
      max-width: 48rem;
      margin-bottom: 1rem;
      padding: 1.5rem;
      background: var(--cor-cartao);
      border: 1px solid var(--cor-borda);
      border-radius: var(--raio-controle);
    }
    div {
      display: grid;
      gap: 0.375rem;
    }
  `,
})
export class FormSkeleton {
  readonly fields = input(4, { transform: numberAttribute });

  protected readonly items = computed(() => range(this.fields()));
}

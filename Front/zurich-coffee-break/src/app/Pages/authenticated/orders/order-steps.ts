import { Component, computed, input } from '@angular/core';
import { OrderHistory } from '../../../Services/orders';

/** O caminho de um pedido, na ordem do fluxo; `status` é o do pedido parado na etapa. */
const STEPS = [
  { status: 1, name: 'Rascunho' },
  { status: 2, name: 'CECO' },
  { status: 3, name: 'Fornecedor' },
  { status: 5, name: 'Aprovado' },
  { status: 7, name: 'Recebido' },
];

const REJECTED = 6;
const CANCELLED = 9;
const RECEIVED = 7;

/** Ações do histórico que fazem o pedido avançar: submissão e as duas aprovações. */
const ADVANCES = [1, 2, 3];

type State = 'feita' | 'atual' | 'pendente' | 'interrompida';

/** Indicador das etapas do pedido. */
@Component({
  selector: 'app-order-steps',
  styleUrl: './order-steps.css',
  template: `
    @if (steps(); as list) {
      <ol aria-label="Etapas do pedido">
        @for (step of list; track step.status) {
          <li [class]="step.state" [attr.aria-current]="step.current ? 'step' : null">
            <span class="marcador" aria-hidden="true">{{ step.mark }}</span>
            <strong>{{ step.name }}</strong>
            <small>{{ step.note }}</small>
          </li>
        }
      </ol>
    }
  `,
})
export class OrderSteps {
  readonly status = input.required<number>();
  readonly history = input<OrderHistory[]>([]);

  /** Nulo enquanto não se sabe onde um pedido rejeitado ou cancelado parou. */
  protected readonly steps = computed(() => {
    const status = this.status();
    const stopped = status === REJECTED || status === CANCELLED;
    // O status final não diz a etapa: ela sai do que o pedido já tinha avançado.
    if (stopped && !this.history().some((x) => x.action === 4 || x.action === 5)) {
      return null;
    }
    const current = stopped
      ? this.history().filter((x) => ADVANCES.includes(x.action)).length
      : STEPS.findIndex((step) => step.status === status);

    return STEPS.map((step, index) => {
      let state: State = index < current ? 'feita' : 'pendente';
      if (index === current) {
        state = stopped ? 'interrompida' : status === RECEIVED ? 'feita' : 'atual';
      }
      const note = {
        feita: 'Concluída',
        atual: 'Etapa atual',
        pendente: 'Pendente',
        interrompida: status === REJECTED ? 'Rejeitado aqui' : 'Cancelado aqui',
      }[state];
      const mark = state === 'feita' ? '✓' : state === 'interrompida' ? '✕' : index + 1;
      return { ...step, state, note, mark, current: index === current };
    });
  });
}

import { TestBed } from '@angular/core/testing';
import { OrderSteps } from './order-steps';

function render(status: number, actions: number[] = []) {
  const fixture = TestBed.createComponent(OrderSteps);
  fixture.componentRef.setInput('status', status);
  fixture.componentRef.setInput(
    'history',
    actions.map((action) => ({ action, actorName: 'Ana', occurredAt: '2026-12-01T10:00:00' })),
  );
  fixture.detectChanges();
  return [...(fixture.nativeElement as HTMLElement).querySelectorAll('li')].map(
    (li) => li.querySelector('small')!.textContent,
  );
}

describe('etapas do pedido', () => {
  const done = 'Concluída';
  const now = 'Etapa atual';
  const next = 'Pendente';

  it.each([
    [1, [now, next, next, next, next]],
    [2, [done, now, next, next, next]],
    [3, [done, done, now, next, next]],
    [5, [done, done, done, now, next]],
    [7, [done, done, done, done, done]],
  ])('status %i', (status, expected) => {
    expect(render(status)).toEqual(expected);
  });

  it('marca onde o pedido foi rejeitado', () => {
    expect(render(6, [1, 2, 4])).toEqual([done, done, 'Rejeitado aqui', next, next]);
  });

  it.each([
    [[5], 0],
    [[1, 5], 1],
    [[1, 2, 3, 5], 3],
  ])('marca onde o pedido foi cancelado (histórico %j)', (actions, index) => {
    expect(render(9, actions).indexOf('Cancelado aqui')).toBe(index);
  });

  it('não supõe a etapa de um pedido encerrado sem histórico', () => {
    expect(render(9)).toEqual([]);
  });
});

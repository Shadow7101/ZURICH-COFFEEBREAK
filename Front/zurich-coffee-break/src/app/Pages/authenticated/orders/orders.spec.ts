import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { OrdersPage } from './orders';
import { listMatcher } from '../record-url';

describe('endereço da tela de pedidos', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('orders'), component: OrdersPage }]),
      ],
    }),
  );

  it('abre e fecha o pedido sem recriar a listagem', async () => {
    const harness = await RouterTestingHarness.create();
    const page = await harness.navigateByUrl('/orders', OrdersPage);
    const state = page as unknown as { editing(): string | null };
    expect(state.editing()).toBeNull();

    expect(await harness.navigateByUrl('/orders/123', OrdersPage)).toBe(page);
    expect(state.editing()).toBe('123');

    expect(await harness.navigateByUrl('/orders/new', OrdersPage)).toBe(page);
    expect(state.editing()).toBe('');

    expect(await harness.navigateByUrl('/orders', OrdersPage)).toBe(page);
    expect(state.editing()).toBeNull();
    expect(TestBed.inject(Router).url).toBe('/orders');
  });
});

import { provideHttpClient } from '@angular/common/http';
import { ItemDialog } from './item-dialog';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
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

describe('ordenação da listagem de pedidos', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('orders'), component: OrdersPage }]),
      ],
    }),
  );

  it('pede a ordem à API e inverte no segundo clique', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/orders', OrdersPage);
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;

    async function request() {
      await new Promise((resolve) => setTimeout(resolve));
      const call = http.expectOne((r) => r.url === '/api/orders');
      call.flush({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 });
      harness.detectChanges();
      return call.request.params;
    }
    const header = () =>
      [...element.querySelectorAll('th')].find((th) => th.textContent!.includes('Total'))!;

    expect((await request()).has('sort')).toBe(false);

    header().querySelector('button')!.click();
    let params = await request();
    expect(params.get('sort')).toBe('totalAmount');
    expect(params.get('descending')).toBe('false');
    expect(header().getAttribute('aria-sort')).toBe('ascending');

    header().querySelector('button')!.click();
    params = await request();
    expect(params.get('descending')).toBe('true');
    expect(header().getAttribute('aria-sort')).toBe('descending');
  });
});

describe('ações na listagem de pedidos', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('orders'), component: OrdersPage }]),
      ],
    }),
  );

  it('mostra só o que o status e a permissão deixam', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/orders', OrdersPage);
    const http = TestBed.inject(HttpTestingController);
    await new Promise((resolve) => setTimeout(resolve));

    const all = ['edit', 'submit', 'cancel'];
    const rows: [number, string[]][] = [
      [1, all],
      [1, []],
      [2, ['cancel']],
      [3, []],
      [5, ['cancel']],
    ];
    http
      .expectOne((r) => r.url === '/api/orders')
      .flush({
        items: rows.map(([status, allowedActions], index) => ({
          id: String(index),
          status,
          allowedActions,
          totalAmount: 0,
        })),
        page: 1,
        pageSize: 20,
        totalCount: rows.length,
        totalPages: 1,
      });
    harness.detectChanges();

    const actions = [...harness.routeNativeElement!.querySelectorAll('tbody tr')].map((row) =>
      [...row.querySelectorAll('button')].map((button) => button.title),
    );
    expect(actions).toEqual([
      ['Editar', 'Enviar para aprovação', 'Cancelar'],
      ['Abrir'],
      ['Abrir', 'Cancelar'],
      ['Abrir'],
      ['Abrir'],
    ]);
  });
});

describe('botões do pedido', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('orders'), component: OrdersPage }]),
      ],
    }),
  );

  async function open(status: number, allowedActions: string[]) {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/orders/1', OrdersPage);
    const http = TestBed.inject(HttpTestingController);
    await new Promise((resolve) => setTimeout(resolve));
    http.expectOne('/api/orders/1').flush({
      id: '1',
      number: 'CB-2026-000001',
      title: 'Encontro',
      status,
      unitId: 'u',
      supplierId: null,
      totalAmount: 0,
      createdAt: '2026-12-01T10:00:00',
      items: [],
      issues: [],
      allowedActions,
      version: 'v',
    });
    harness.detectChanges();
    const element = harness.routeNativeElement!;
    const labels = (selector: string) =>
      [...element.querySelectorAll<HTMLButtonElement>(selector)].map((button) =>
        button.textContent!.trim().replace(/\s+/g, ' '),
      );
    return { harness, element, labels, http };
  }

  it('no rascunho fica tudo numa linha, com o restante no menu Mais', async () => {
    const { harness, element, labels } = await open(1, ['edit', 'submit', 'cancel', 'clone']);
    expect(labels('.titulo button')).toEqual(['Voltar']);
    expect(labels('.botoes button')).toEqual(['Salvar', '▼', 'Mais ▼', 'Voltar']);

    element.querySelector<HTMLButtonElement>('app-menu-button button')!.click();
    harness.detectChanges();
    expect(labels('app-menu-button .menu button')).toEqual([
      'Enviar para aprovação',
      'Cancelar',
      'Clonar',
    ]);
  });

  it('pede justificativa a quem aprova no lugar do fornecedor', async () => {
    const { harness, element, labels } = await open(3, ['approve', 'reject', 'onBehalf']);
    expect(labels('.titulo button')).toEqual(['Aprovar', 'Rejeitar', 'Baixar PDF', 'Voltar']);

    element.querySelector<HTMLButtonElement>('.titulo button')!.click();
    harness.detectChanges();
    expect(element.querySelector('app-reason-dialog')).toBeTruthy();
    const confirm = element.querySelector<HTMLButtonElement>('dialog .confirmar')!;
    const counter = element.querySelector('dialog .contador')!;
    expect(confirm.disabled).toBe(true);

    const textarea = element.querySelector('textarea')!;
    expect(textarea.getAttribute('maxlength')).toBe('255');
    for (const [text, total, short] of [
      ['  cinco  ', '5 / 10 caracteres', true],
      ['dez letras', '245 caracteres disponíveis', false],
      ['x'.repeat(254), '1 caractere disponível', false],
      ['x'.repeat(255), '0 caracteres disponíveis', false],
    ] as const) {
      textarea.value = text;
      textarea.dispatchEvent(new Event('input'));
      harness.detectChanges();
      expect(counter.textContent!.trim().replace(/\s+/g, ' ')).toBe(total);
      expect(counter.classList.contains('insuficiente')).toBe(short);
      expect(confirm.disabled).toBe(short);
    }
  });

  it('baixa o PDF pelo id do pedido fora do rascunho', async () => {
    const { element, http } = await open(5, []);
    [...element.querySelectorAll<HTMLButtonElement>('.titulo button')]
      .find((button) => button.textContent!.includes('Baixar PDF'))!
      .click();

    expect(http.expectOne('/api/orders/1/pdf').request.responseType).toBe('blob');
  });

  it('aprova com justificativa opcional', async () => {
    const { harness, element, http } = await open(2, ['approve']);
    element.querySelector<HTMLButtonElement>('.titulo button')!.click();
    harness.detectChanges();
    expect(element.querySelector('dialog label')!.textContent).toContain('Justificativa (opcional)');
    expect(element.querySelector('dialog .contador')!.textContent).toContain('255');
    element.querySelector<HTMLButtonElement>('dialog .confirmar')!.click();

    const call = http.expectOne('/api/orders/1/approve');
    expect(call.request.body).toEqual({ version: 'v', reason: '' });
  });

  it('confirma o recebimento sem exigir observação', async () => {
    const { harness, element, http } = await open(5, ['receive']);
    element.querySelector<HTMLButtonElement>('.titulo button')!.click();
    harness.detectChanges();
    element.querySelector<HTMLButtonElement>('dialog .confirmar')!.click();

    const call = http.expectOne('/api/orders/1/receive');
    expect(call.request.body).toEqual({ version: 'v', reason: '' });
  });
});

describe('quantidade sugerida no modal de item', () => {
  it.each([
    ['na inclusão, repete os participantes', null, '20'],
    ['na alteração, mantém a quantidade do item', { quantity: 7 }, '7'],
  ])('%s', async (_, item, expected) => {
    const fixture = TestBed.createComponent(ItemDialog);
    fixture.componentRef.setInput('participants', 20);
    fixture.componentRef.setInput('item', item);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('#item-quantidade').value).toBe(expected);
  });
});

describe('período da listagem de pedidos', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('orders'), component: OrdersPage }]),
      ],
    }),
  );

  it('filtra pela data do evento só quando a data está completa', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/orders', OrdersPage);
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    const wait = () => new Promise((resolve) => setTimeout(resolve, 10));
    async function request() {
      await wait();
      const call = http.expectOne((r) => r.url === '/api/orders');
      call.flush({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 });
      harness.detectChanges();
      return call.request.params;
    }
    const type = (id: string, text: string) => {
      const input = element.querySelector<HTMLInputElement>('#' + id)!;
      input.value = text;
      input.dispatchEvent(new Event('input'));
    };

    await request();
    type('evento-de', '0101');
    await wait();
    http.expectNone((r) => r.url === '/api/orders');

    type('evento-de', '01012027');
    expect((await request()).get('eventFrom')).toBe('2027-01-01');

    type('evento-ate', '31012027');
    const params = await request();
    expect(params.get('eventFrom')).toBe('2027-01-01');
    expect(params.get('eventTo')).toBe('2027-01-31');
  });
});

describe('registros por página', () => {
  afterEach(() => localStorage.clear());

  beforeEach(() =>
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('orders'), component: OrdersPage }]),
      ],
    }),
  );

  it('pede o tamanho escolhido à API, voltando à primeira página', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/orders', OrdersPage);
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    async function request() {
      await new Promise((resolve) => setTimeout(resolve));
      const call = http.expectOne((r) => r.url === '/api/orders');
      call.flush({ items: [], page: 1, pageSize: 20, totalCount: 30, totalPages: 2 });
      harness.detectChanges();
      return call.request.params;
    }

    await request();
    const select = element.querySelector<HTMLSelectElement>('app-page-size select')!;
    expect([...select.options].map((option) => option.value)).toEqual(['10', '20', '50', '100']);
    expect(select.value).toBe('20');

    select.value = '50';
    select.dispatchEvent(new Event('change'));
    const params = await request();

    expect(params.get('pageSize')).toBe('50');
    expect(params.get('page')).toBe('1');
    expect(localStorage.getItem('pageSize:/orders')).toBe('50');
  });
});

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { Access } from '../../../Services/access';
import { SYSTEM_MODULE_IDS } from '../../../Services/modules';
import { ModulesPage } from './modules';

const items = [
  { id: SYSTEM_MODULE_IDS[0], name: 'Administração', icon: 'settings', displayOrder: 2 },
  { id: 'cafe', name: 'Café', icon: null, displayOrder: 5 },
];

describe('Módulos', () => {
  let fixture: ComponentFixture<ModulesPage>;
  let page: HTMLElement;
  let api: HttpTestingController;
  const reload = vi.fn();

  async function setup(actions = [1, 2, 3, 4, 5], isAdministrator = false) {
    reload.mockClear();
    const access = {
      isAdministrator,
      menu: [],
      permissions: actions.map((securityActionId) => ({ url: '/modules', securityActionId })),
    };
    await TestBed.configureTestingModule({
      imports: [ModulesPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Access, useValue: { data: signal(access), reload } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ModulesPage);
    page = fixture.nativeElement as HTMLElement;
    api = TestBed.inject(HttpTestingController);
    await settle();
    await answerList();
  }

  afterEach(() => api.verify());

  async function settle() {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  async function answerList() {
    const call = api.expectOne((r) => r.url === '/api/modules' && r.method === 'GET');
    call.flush({ items, page: 1, totalCount: items.length, totalPages: 1 });
    await settle();
    return call.request;
  }

  const rows = () => Array.from(page.querySelectorAll('tbody tr'));

  async function click(element: Element | null) {
    (element as HTMLElement).click();
    await settle();
  }

  async function type(selector: string, value: string) {
    const input = page.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await settle();
  }

  it('não oferece alterar módulo do sistema a quem não é administrador', async () => {
    await setup();

    expect(rows()[0].querySelectorAll('button').length).toBe(0);
    expect(rows()[1].querySelectorAll('button').length).toBe(2);
  });

  it('o administrador altera também os do sistema', async () => {
    await setup([1, 2, 3, 4, 5], true);

    expect(rows()[0].querySelectorAll('button').length).toBe(2);
  });

  it('cadastra e atualiza o menu', async () => {
    await setup();
    await click(page.querySelector('.principal'));
    await type('#name', 'Cozinha');
    await type('#displayOrder', '4');
    await click(page.querySelector('button[type="submit"]'));

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body).toMatchObject({ name: 'Cozinha', displayOrder: 4, icon: null });
    call.flush({ id: 'cozinha' });
    await settle();
    await answerList();

    expect(reload).toHaveBeenCalled();
    expect(page.querySelector('.informacao')?.textContent).toContain('Módulo cadastrado');
  });

  it('mostra o motivo quando a API recusa a exclusão', async () => {
    await setup();
    await click(rows()[1].querySelector('.excluir'));
    await click(page.querySelector('.confirmar'));

    api
      .expectOne((r) => r.method === 'DELETE')
      .flush({ detail: 'O módulo possui recursos.' }, { status: 400, statusText: 'x' });
    await settle();

    expect(page.querySelector('.aviso')?.textContent).toContain('possui recursos');
  });
});

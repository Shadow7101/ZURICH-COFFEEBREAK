import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { listMatcher } from '../record-url';
import { vi } from 'vitest';
import { Access } from '../../../Services/access';
import { ResourcesPage } from './resources';
import { Snackbar } from '../../../Services/snackbar';

const item = (id: string, name: string, isSystem = false) => ({
  id,
  name,
  url: `/${id}`,
  moduleId: 'adm',
  moduleName: 'Administração',
  parentId: null,
  isSystem,
  isActive: true,
});
const items = [item('users', 'Usuários', true), item('pedidos', 'Pedidos')];

describe('Recursos', () => {
  let fixture: ComponentFixture<unknown>;
  let page: HTMLElement;
  let api: HttpTestingController;
  const reload = vi.fn();

  async function setup(isAdministrator = false) {
    reload.mockClear();
    const access = {
      isAdministrator,
      menu: [],
      permissions: [1, 2, 3, 4, 5].map((securityActionId) => ({
        url: '/resources',
        securityActionId,
      })),
    };
    await TestBed.configureTestingModule({
      imports: [ResourcesPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('resources'), component: ResourcesPage }]),
        { provide: Access, useValue: { data: signal(access), reload } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/resources');
    fixture = harness.fixture;
    page = fixture.nativeElement as HTMLElement;
    api = TestBed.inject(HttpTestingController);
    await settle();
    api
      .expectOne((r) => r.url === '/api/modules')
      .flush({ items: [{ id: 'adm', name: 'Administração' }], totalPages: 1 });
    await answerList();
  }

  afterEach(() => api.verify());

  async function settle() {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
    // A navegação termina depois; só então a tela pede a listagem.
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  async function answerList() {
    api
      .expectOne((r) => r.url === '/api/resources' && r.method === 'GET')
      .flush({ items, page: 1, totalCount: items.length, totalPages: 1 });
    await settle();
  }

  async function answerOptions() {
    api
      .expectOne((r) => r.url === '/api/modules')
      .flush({ items: [{ id: 'adm', name: 'Administração' }], totalPages: 1 });
    api
      .expectOne((r) => r.url === '/api/resources' && r.method === 'GET')
      .flush({ items, totalPages: 1 });
  }

  const rows = () => Array.from(page.querySelectorAll('tbody tr'));
  const buttons = (row: Element) =>
    Array.from(row.querySelectorAll('button'), (b) => b.textContent?.trim());

  async function click(element: Element | null) {
    (element as HTMLElement).click();
    await settle();
  }

  async function set(selector: string, value: string) {
    const field = page.querySelector<HTMLInputElement | HTMLSelectElement>(selector)!;
    const select = field instanceof HTMLSelectElement;
    field.value = select
      ? Array.from(field.options).find((o) => o.textContent?.trim() === value)!.value
      : value;
    field.dispatchEvent(new Event(select ? 'change' : 'input'));
    await settle();
  }

  it('filtra pelo módulo', async () => {
    await setup();

    await set('.filtro', 'Administração');
    const call = api.expectOne((r) => r.url === '/api/resources');
    expect(call.request.params.get('moduleId')).toBe('adm');
    call.flush({ items, page: 1, totalCount: items.length, totalPages: 1 });
    await settle();

    await set('.filtro', 'Todos os módulos');
    const all = api.expectOne((r) => r.url === '/api/resources');
    expect(all.request.params.has('moduleId')).toBe(false);
    all.flush({ items, page: 1, totalCount: items.length, totalPages: 1 });
  });

  it('protege os recursos do sistema', async () => {
    await setup();

    expect(buttons(rows()[0])).toEqual(['Excluir']);
    expect(rows()[0].querySelector<HTMLButtonElement>('.excluir')!.disabled).toBe(true);
    expect(buttons(rows()[1])).toEqual(['Editar', 'Desabilitar', 'Excluir']);
    expect(rows()[1].querySelector<HTMLButtonElement>('.excluir')!.disabled).toBe(false);
  });

  it('o administrador edita, mas não exclui, um recurso do sistema', async () => {
    await setup(true);

    expect(buttons(rows()[0])).toEqual(['Editar', 'Desabilitar', 'Excluir']);
    expect(rows()[0].querySelector<HTMLButtonElement>('.excluir')!.disabled).toBe(true);
  });

  it('exclui um recurso depois de confirmar', async () => {
    await setup();
    await click(rows()[1].querySelector('.excluir'));
    await click(page.querySelector('.confirmar'));

    const call = api.expectOne('/api/resources/pedidos');
    expect(call.request.method).toBe('DELETE');
    call.flush(null, { status: 204, statusText: 'x' });
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Pedidos foi excluído');
  });

  it('cadastra um recurso e atualiza o menu', async () => {
    await setup();
    await click(page.querySelector('.principal'));
    await answerOptions();
    await settle();

    await set('#name', 'Cardápio');
    await set('#url', 'cardapio');
    await click(page.querySelector('button[type="submit"]'));
    expect(page.textContent).toContain('Comece com "/"');

    await set('#url', '/cardapio');
    await set('#moduleId', 'Administração');
    await click(page.querySelector('.seta'));
    await click(page.querySelector('.menu button'));

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body).toMatchObject({
      name: 'Cardápio',
      url: '/cardapio',
      moduleId: 'adm',
      parentId: null,
      isMenu: true,
      isFeatureEnabled: true,
    });
    call.flush({ id: 'cardapio' });
    await settle();
    await answerList();

    expect(reload).toHaveBeenCalled();
  });

  it('não deixa mudar a Url de um recurso do sistema', async () => {
    await setup(true);
    await click(rows()[0].querySelector('.editar'));
    await answerOptions();
    api.expectOne('/api/resources/users').flush({
      ...items[0],
      icon: 'group',
      displayOrder: 1,
      isMenu: true,
      isFeatureEnabled: true,
      parentName: null,
      version: 'AAAAAAAAB9E=',
    });
    await settle();

    expect(page.querySelector<HTMLInputElement>('#url')!.readOnly).toBe(true);
  });
});

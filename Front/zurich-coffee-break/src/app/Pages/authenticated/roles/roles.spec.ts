import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { listMatcher } from '../record-url';
import { Access } from '../../../Services/access';
import { ADMINISTRATOR_ROLE_ID } from '../../../Services/roles';
import { RolesPage } from './roles';
import { Snackbar } from '../../../Services/snackbar';

const item = (id: string, name: string) => ({
  id,
  name,
  tags: [] as { id: string; name: string; color: string }[],
  createdAt: '2026-12-27T12:00:00',
  createdByName: 'Administrador do Sistema',
  isActive: true,
  isSystem: false,
});
const chips = [{ id: 'ti', name: 'TI', color: 'success' }];
const items = [item(ADMINISTRATOR_ROLE_ID, 'Administrador'), item('vendas', 'Vendas')];

describe('Perfis', () => {
  let fixture: ComponentFixture<unknown>;
  let page: HTMLElement;
  let api: HttpTestingController;

  async function setup() {
    const access = {
      isAdministrator: true,
      menu: [],
      permissions: [1, 2, 3, 4, 5].map((securityActionId) => ({ url: '/roles', securityActionId })),
    };
    await TestBed.configureTestingModule({
      imports: [RolesPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('roles'), component: RolesPage }]),
        { provide: Access, useValue: { data: signal(access) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/roles');
    fixture = harness.fixture;
    page = fixture.nativeElement as HTMLElement;
    api = TestBed.inject(HttpTestingController);
    await settle();
    await answerChips();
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

  async function answerChips() {
    api
      .expectOne((r) => r.url === '/api/role-tags' && r.method === 'GET')
      .flush({ items: chips, page: 1, totalCount: chips.length, totalPages: 1 });
    await settle();
  }

  async function answerList() {
    api
      .expectOne((r) => r.url === '/api/roles' && r.method === 'GET')
      .flush({ items, page: 1, totalCount: items.length, totalPages: 1 });
    await settle();
  }

  const rows = () => Array.from(page.querySelectorAll('tbody tr'));

  async function click(element: Element | null) {
    (element as HTMLElement).click();
    await settle();
  }

  it('não oferece alterar o perfil Administrador', async () => {
    await setup();

    expect(rows()[0].querySelectorAll('button').length).toBe(0);
    expect(rows()[1].querySelectorAll('button').length).toBe(3);
  });

  it('cadastra um perfil', async () => {
    await setup();
    await click(page.querySelector('.principal'));
    await answerChips();
    const name = page.querySelector<HTMLInputElement>('#name')!;
    name.value = 'Compras';
    name.dispatchEvent(new Event('input'));
    await click(page.querySelector('.seta'));
    await click(page.querySelector('.menu button'));

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body).toMatchObject({ name: 'Compras', isSystem: false });
    call.flush({ id: 'compras' });
    await settle();
    await answerChips();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Perfil cadastrado');
  });

  it('conta os caracteres da descrição e limita a 255', async () => {
    await setup();
    await click(page.querySelector('.principal'));
    await answerChips();
    const description = page.querySelector<HTMLTextAreaElement>('#description')!;
    const counter = () => page.querySelector('.contador')!;
    const type = async (text: string) => {
      description.value = text;
      description.dispatchEvent(new Event('input'));
      await settle();
    };

    expect(description.maxLength).toBe(255);
    expect(counter().textContent).toContain('0/255');

    await type('Compras');
    expect(counter().textContent).toContain('7/255');
    expect(counter().classList).not.toContain('erro');

    await type('a'.repeat(255));
    expect(counter().textContent).toContain('limite atingido');
    expect(counter().classList).toContain('erro');
  });

  it('mostra o motivo quando a API recusa a exclusão', async () => {
    await setup();
    await click(rows()[1].querySelector('.excluir'));
    await click(page.querySelector('.confirmar'));

    api
      .expectOne((r) => r.method === 'DELETE')
      .flush(
        { detail: 'O perfil está atribuído a usuários.' },
        { status: 400, statusText: 'x' },
      );
    await settle();

    expect(page.querySelector('.aviso')?.textContent).toContain('atribuído a usuários');
  });

  it('filtra a listagem pelos chips escolhidos', async () => {
    await setup();
    await click(page.querySelector('app-chip-bar app-chip .rotulo'));

    const call = api.expectOne((r) => r.url === '/api/roles');
    expect(call.request.params.getAll('roleTagId')).toEqual(['ti']);
    call.flush({ items: [], page: 1, totalCount: 0, totalPages: 0 });
    await settle();
  });

  it('cadastra um chip e exclui depois de confirmar', async () => {
    await setup();
    await click(page.querySelector('.gerenciar'));
    page.querySelector<HTMLInputElement>('.novo input')!.value = 'Financeiro';
    await click(page.querySelector('.novo button'));

    const create = api.expectOne((r) => r.method === 'POST');
    expect(create.request.body).toEqual({ name: 'Financeiro', color: 'primary' });
    create.flush({ id: 'financeiro' });
    await settle();
    await answerChips();

    await click(page.querySelector('app-chip-bar .remover'));
    await click(page.querySelector('.confirmar'));
    api.expectOne((r) => r.method === 'DELETE' && r.url === '/api/role-tags/ti').flush(null);
    await settle();
    await answerList();
    await answerChips();
  });

  it('troca a cor de um chip', async () => {
    await setup();
    expect(page.querySelector('.cor')).toBeNull();
    await click(page.querySelector('.gerenciar'));

    const select = page.querySelector<HTMLSelectElement>('.cor')!;
    expect(select.value).toBe('success');
    select.value = 'error';
    select.dispatchEvent(new Event('change'));
    await settle();

    api
      .expectOne((r) => r.method === 'GET' && r.url === '/api/role-tags/ti')
      .flush({ id: 'ti', name: 'TI', color: 'success', version: 'v1' });
    const call = api.expectOne((r) => r.method === 'PUT' && r.url === '/api/role-tags/ti');
    expect(call.request.body).toEqual({ name: 'TI', color: 'error', version: 'v1' });
    call.flush(null);
    await settle();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Cor do chip TI');
    // A listagem e os chips são relidos.
    await answerList();
    await answerChips();
  });

  it('vincula e retira um chip do perfil', async () => {
    await setup();
    await click(page.querySelector('.principal'));
    await answerChips();
    const linked = () => page.querySelector('.vinculados')!.textContent;

    await click(page.querySelector('.disponiveis .rotulo'));
    expect(linked()).toContain('TI');
    await click(page.querySelector('.vinculados .remover'));
    expect(linked()).toContain('Nenhum chip');
    await click(page.querySelector('.disponiveis .rotulo'));

    const name = page.querySelector<HTMLInputElement>('#name')!;
    name.value = 'Compras';
    name.dispatchEvent(new Event('input'));
    await click(page.querySelector('.seta'));
    await click(page.querySelector('.menu button'));

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body.roleTagIds).toEqual(['ti']);
    call.flush({ id: 'compras' });
    await settle();
    await answerChips();
    await answerList();
  });
});

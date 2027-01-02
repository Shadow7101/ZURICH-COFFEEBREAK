import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { listMatcher } from '../record-url';
import { Access } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { PROTECTED_USER_ID } from '../../../Services/users';
import { UsersPage } from './users';
import { Snackbar } from '../../../Services/snackbar';

const item = (id: string, name: string, isActive = true) => ({
  id,
  name,
  email: `${id}@empresa.com`,
  position: 'Analista',
  isAdmin: false,
  isActive,
});

describe('Usuários', () => {
  let fixture: ComponentFixture<unknown>;
  let page: HTMLElement;
  let api: HttpTestingController;

  async function setup(actions = [1, 2, 3, 4, 5], isAdministrator = true, links = false) {
    const access = {
      isAdministrator,
      menu: [],
      permissions: [
        ...actions.map((securityActionId) => ({ url: '/users', securityActionId })),
        ...(links ? ['/user-roles', '/user-units', '/user-teams'] : []).flatMap((url) =>
          [3, 5].map((securityActionId) => ({ url, securityActionId })),
        ),
      ],
    };
    await TestBed.configureTestingModule({
      imports: [UsersPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('users'), component: UsersPage }]),
        { provide: Auth, useValue: { user: signal({ id: 'eu' }), reload: () => {} } },
        { provide: Access, useValue: { data: signal(access) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/users');
    fixture = harness.fixture;
    page = fixture.nativeElement as HTMLElement;
    api = TestBed.inject(HttpTestingController);
    await settle();
  }

  afterEach(() => api.verify());

  // O carregamento passa por um timer, mesmo sem espera.
  async function settle(ms = 0) {
    await new Promise((resolve) => setTimeout(resolve, ms));
    await fixture.whenStable();
    // A navegação termina depois; só então a tela pede a listagem.
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  const listCall = () => api.expectOne((r) => r.url === '/api/users' && r.method === 'GET');

  async function answerList(items = [item('ana', 'Ana'), item('bia', 'Bia', false)]) {
    const call = listCall();
    call.flush({ items, page: 1, totalCount: items.length, totalPages: 1 });
    await settle();
    return call.request;
  }

  const rows = () => Array.from(page.querySelectorAll('tbody tr'));
  const buttons = (row: Element) =>
    Array.from(row.querySelectorAll('button'), (b) => b.textContent?.trim());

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

  it('lista os usuários com a situação e as ações permitidas', async () => {
    await setup();
    await answerList([
      item('ana', 'Ana'),
      item('bia', 'Bia', false),
      item('eu', 'Eu mesmo'),
      item(PROTECTED_USER_ID, 'Admin'),
    ]);

    expect(rows()[0].textContent).toContain('Ativo');
    expect(buttons(rows()[0])).toEqual(['Editar', 'Desabilitar', 'Excluir']);
    expect(buttons(rows()[1])).toEqual(['Editar', 'Habilitar', 'Excluir']);
    expect(buttons(rows()[2])).toEqual(['Editar']);
    expect(buttons(rows()[3])).toEqual([]);
  });

  it('quem só lista não vê as ações', async () => {
    await setup([1], false);
    await answerList();

    expect(page.textContent).not.toContain('Novo usuário');
    expect(buttons(rows()[0])).toEqual([]);
  });

  it('busca e ordena pela API', async () => {
    await setup();
    await answerList();

    await type('.busca', 'an');
    await settle(320);
    expect((await answerList()).params.get('search')).toBe('an');

    await click(page.querySelector('.ordenar'));
    expect((await answerList()).params.get('descending')).toBe('true');
  });

  it('desabilita depois de confirmar e recarrega a lista', async () => {
    await setup();
    await answerList();
    await click(rows()[0].querySelector('.situacao'));
    await click(page.querySelector('.confirmar'));
    api.expectOne('/api/users/ana/block').flush(null, { status: 204, statusText: 'x' });
    await settle();
    await answerList([item('ana', 'Ana', false)]);

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Ana foi desabilitado');
    expect(buttons(rows()[0])).toContain('Habilitar');
  });

  it('cancelar não bloqueia', async () => {
    await setup();
    await answerList();
    await click(rows()[0].querySelector('.situacao'));
    await click(page.querySelector('.cancelar'));
    expect(page.querySelector('dialog')).toBeNull();
  });

  it('exclui depois de confirmar e recarrega a lista', async () => {
    await setup();
    await answerList();
    await click(rows()[0].querySelector('.excluir'));
    expect(page.querySelector('dialog')?.textContent).toContain('Excluir Ana?');
    await click(page.querySelector('.confirmar'));
    const call = api.expectOne('/api/users/ana');
    expect(call.request.method).toBe('DELETE');
    call.flush(null, { status: 204, statusText: 'x' });
    await settle();
    await answerList([item('bia', 'Bia')]);

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Ana foi excluído');
    expect(rows().length).toBe(1);
  });

  it('cancelar não exclui', async () => {
    await setup();
    await answerList();
    await click(rows()[0].querySelector('.excluir'));
    await click(page.querySelector('.cancelar'));
    expect(page.querySelector('dialog')).toBeNull();
  });

  it('cadastra um usuário', async () => {
    await setup();
    await answerList();
    await click(page.querySelector('.principal'));

    await click(page.querySelector('button[type="submit"]'));
    expect(page.textContent).toContain('Informe o nome.');

    await type('#firstName', 'Caio');
    await type('#lastName', 'Lima');
    await type('#email', 'caio@empresa.com');
    await type('#position', 'Analista');
    await type('#mobilePhone', '1234');
    await click(page.querySelector('button[type="submit"]'));
    expect(page.textContent).toContain('Informe o celular com DDD.');
    await type('#mobilePhone', '(11) 91234-5678');
    await type('#password', 'Inicial@1');
    await click(page.querySelector('.seta'));
    await click(page.querySelector('.menu button'));

    const call = api.expectOne((r) => r.url === '/api/users' && r.method === 'POST');
    expect(call.request.body).toMatchObject({
      firstName: 'Caio',
      mobilePhone: '+55 11 91234-5678',
      password: 'Inicial@1',
      mustChangePassword: true,
      isAdmin: false,
    });
    call.flush({ id: 'caio' });
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Usuário cadastrado');
  });

  function answerOptions() {
    api
      .expectOne((r) => r.url === '/api/roles')
      .flush({ items: [{ id: 'vendas', name: 'Vendas' }] });
    api.expectOne((r) => r.url === '/api/units').flush({ items: [{ id: 'sul', name: 'Sul' }] });
    api.expectOne((r) => r.url === '/api/teams').flush({ items: [] });
  }

  const check = (group: string, id: string) =>
    click(page.querySelector(`[data-group="${group}"] input[value="${id}"]`));

  it('grava os vínculos marcados e retira os desmarcados', async () => {
    await setup(undefined, true, true);
    await answerList();
    await click(rows()[0].querySelector('.editar'));
    answerOptions();
    api.expectOne('/api/users/ana').flush({
      firstName: 'Ana',
      lastName: 'Silva',
      email: 'ana@empresa.com',
      position: 'Analista',
      version: 'AAAAAAAAB9E=',
      roles: [],
      units: [{ id: 'sul', name: 'Sul' }],
      teams: [],
    });
    await settle();

    await check('roles', 'vendas');
    await check('units', 'sul');
    await click(page.querySelector('.seta'));
    await click(page.querySelector('.menu button'));
    api.expectOne((r) => r.method === 'PUT').flush(null, { status: 204, statusText: 'x' });

    const add = api.expectOne('/api/user-roles');
    expect(add.request.body).toEqual({ userId: 'ana', roleId: 'vendas' });
    add.flush({});
    const remove = api.expectOne('/api/user-units/ana/sul');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Alterações salvas');
  });

  it('avisa quando o usuário é criado mas um vínculo é recusado', async () => {
    await setup(undefined, true, true);
    await answerList();
    await click(page.querySelector('.principal'));
    answerOptions();
    await settle();

    await type('#firstName', 'Caio');
    await type('#lastName', 'Lima');
    await type('#email', 'caio@empresa.com');
    await type('#position', 'Analista');
    await type('#password', 'Inicial@1');
    await check('roles', 'vendas');
    await click(page.querySelector('.seta'));
    await click(page.querySelector('.menu button'));

    api.expectOne((r) => r.url === '/api/users' && r.method === 'POST').flush({ id: 'caio' });
    api
      .expectOne('/api/user-roles')
      .flush({ detail: 'Sem permissão.' }, { status: 403, statusText: 'x' });
    await settle();
    await answerList();

    expect(page.querySelector('.aviso')?.textContent).toContain('nem todos os vínculos');
  });

  it('altera mantendo a senha e devolvendo a versão lida', async () => {
    await setup();
    await answerList();
    await click(rows()[0].querySelector('.editar'));
    api.expectOne('/api/users/ana').flush({
      firstName: 'Ana',
      lastName: 'Silva',
      email: 'ana@empresa.com',
      position: 'Analista',
      mustChangePassword: false,
      isAdmin: false,
      version: 'AAAAAAAAB9E=',
    });
    await settle();

    await type('#position', 'Gerente');
    await click(page.querySelector('.seta'));
    await click(page.querySelector('.menu button'));

    const call = api.expectOne((r) => r.method === 'PUT');
    expect(call.request.body).toMatchObject({
      position: 'Gerente',
      password: null,
      version: 'AAAAAAAAB9E=',
    });
    call.flush(
      { detail: 'O registro foi alterado por outra pessoa.' },
      {
        status: 409,
        statusText: 'Conflict',
      },
    );
    await settle();

    expect(page.querySelector('app-user-form .aviso')?.textContent).toContain(
      'alterado por outra pessoa',
    );
  });
});

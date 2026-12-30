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
  createdAt: '2026-12-27T12:00:00',
  createdByName: 'Administrador do Sistema',
});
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
    expect(rows()[1].querySelectorAll('button').length).toBe(2);
  });

  it('cadastra um perfil', async () => {
    await setup();
    await click(page.querySelector('.principal'));
    const name = page.querySelector<HTMLInputElement>('#name')!;
    name.value = 'Compras';
    name.dispatchEvent(new Event('input'));
    await click(page.querySelector('.seta'));
    await click(page.querySelector('.menu button'));

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body).toMatchObject({ name: 'Compras', isSystem: false });
    call.flush({ id: 'compras' });
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Perfil cadastrado');
  });

  it('conta os caracteres da descrição e limita a 255', async () => {
    await setup();
    await click(page.querySelector('.principal'));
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
});

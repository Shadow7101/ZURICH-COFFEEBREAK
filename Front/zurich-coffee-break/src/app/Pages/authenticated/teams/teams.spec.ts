import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { listMatcher } from '../record-url';
import { Access } from '../../../Services/access';
import { TeamsPage } from './teams';
import { Snackbar } from '../../../Services/snackbar';

const item = { id: 'ti', name: 'TI', unitName: 'Sul', createdByName: 'Administrador' };

describe('Equipes', () => {
  let fixture: ComponentFixture<unknown>;
  let page: HTMLElement;
  let api: HttpTestingController;

  async function setup() {
    const access = {
      isAdministrator: true,
      menu: [],
      permissions: [1, 2, 3, 4, 5].map((securityActionId) => ({ url: '/teams', securityActionId })),
    };
    await TestBed.configureTestingModule({
      imports: [TeamsPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('teams'), component: TeamsPage }]),
        { provide: Access, useValue: { data: signal(access) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/teams');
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
      .expectOne((r) => r.url === '/api/teams' && r.method === 'GET')
      .flush({ items: [item], page: 1, totalCount: 1, totalPages: 1 });
    await settle();
  }

  async function click(selector: string) {
    page.querySelector<HTMLElement>(selector)!.click();
    await settle();
  }

  it('cadastra uma equipe na unidade escolhida', async () => {
    await setup();
    await click('.principal');
    api.expectOne((r) => r.url === '/api/units').flush({ items: [{ id: 'sul', name: 'Sul' }] });
    await settle();

    const name = page.querySelector<HTMLInputElement>('#name')!;
    name.value = 'Compras';
    name.dispatchEvent(new Event('input'));
    await click('button[type="submit"]');
    expect(page.textContent).toContain('Escolha a unidade.');

    const unit = page.querySelector<HTMLSelectElement>('#unitId')!;
    unit.value = 'sul';
    unit.dispatchEvent(new Event('change'));
    await click('.seta');
    await click('.menu button');

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body).toMatchObject({ name: 'Compras', unitId: 'sul' });
    call.flush({ id: 'compras' });
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Equipe cadastrada');
  });

  it('mostra o motivo quando a API recusa a exclusão', async () => {
    await setup();
    await click('.excluir');
    await click('.confirmar');

    api
      .expectOne((r) => r.method === 'DELETE')
      .flush(
        { detail: 'A equipe possui usuários vinculados.' },
        { status: 400, statusText: 'x' },
      );
    await settle();

    expect(page.querySelector('.aviso')?.textContent).toContain('usuários vinculados');
  });
});

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { listMatcher } from '../record-url';
import { Access } from '../../../Services/access';
import { UnitsPage } from './units';
import { Snackbar } from '../../../Services/snackbar';

const item = {
  id: 'sul',
  name: 'Sul',
  code: 'S01',
  city: 'Curitiba',
  stateCode: 'PR',
  managerName: 'Ana Silva',
  isActive: true,
};

describe('Unidades', () => {
  let fixture: ComponentFixture<unknown>;
  let page: HTMLElement;
  let api: HttpTestingController;

  async function setup(actions = [1, 2, 3, 4, 5]) {
    const access = {
      isAdministrator: false,
      menu: [],
      permissions: actions.map((securityActionId) => ({ url: '/units', securityActionId })),
    };
    await TestBed.configureTestingModule({
      imports: [UnitsPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('units'), component: UnitsPage }]),
        { provide: Access, useValue: { data: signal(access) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/units');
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
      .expectOne((r) => r.url === '/api/units' && r.method === 'GET')
      .flush({ items: [item], page: 1, totalCount: 1, totalPages: 1 });
    await settle();
  }

  async function click(selector: string) {
    page.querySelector<HTMLElement>(selector)!.click();
    await settle();
  }

  async function answerOptions() {
    api.expectOne('/api/lookups/countries').flush([{ id: 76, name: 'Brasil', code: 'BR' }]);
    api.expectOne('/api/lookups/states').flush([{ id: 41, name: 'Paraná', code: 'PR', countryId: 76 }]);
    api
      .expectOne((r) => r.url === '/api/users')
      .flush({ items: [{ id: 'ana', name: 'Ana Silva' }], page: 1, totalCount: 1, totalPages: 1 });
    await settle();
  }

  async function set(selector: string, value: string) {
    const field = page.querySelector<HTMLInputElement | HTMLSelectElement>(selector)!;
    field.value =
      field instanceof HTMLSelectElement
        ? Array.from(field.options).find((o) => o.textContent?.trim() === value)!.value
        : value;
    field.dispatchEvent(new Event(field instanceof HTMLSelectElement ? 'change' : 'input'));
    await settle();
  }

  it('lista as unidades', async () => {
    await setup();

    expect(page.querySelector('tbody tr')?.textContent).toContain('Curitiba');
    expect(page.querySelector('tbody tr')?.textContent).toContain('Ana Silva');
  });

  it('desabilita pela listagem, relendo o registro', async () => {
    await setup();
    await click('.situacao');
    api.expectOne('/api/units/sul').flush({ name: 'Sul', isActive: true, version: 'v1' });
    await settle();

    const call = api.expectOne((r) => r.method === 'PUT');
    expect(call.request.body).toEqual({ name: 'Sul', isActive: false, version: 'v1' });
    call.flush(null, { status: 204, statusText: 'x' });
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toBe('Sul: desabilitado.');
  });

  it('não oferece país desabilitado no cadastro', async () => {
    await setup();
    await click('.principal');
    api.expectOne('/api/lookups/countries').flush([
      { id: 76, name: 'Brasil', code: 'BR', isActive: true },
      { id: 858, name: 'Uruguai', code: 'UY', isActive: false },
    ]);
    api.expectOne('/api/lookups/states').flush([]);
    api.expectOne((r) => r.url === '/api/users').flush({ items: [], totalPages: 0 });
    await settle();

    const options = page.querySelector<HTMLSelectElement>('#countryId')!.textContent;
    expect(options).toContain('Brasil');
    expect(options).not.toContain('Uruguai');
  });

  it('quem só lista não vê as ações', async () => {
    await setup([1]);

    expect(page.querySelector('.principal')).toBeNull();
    expect(page.querySelector('tbody button')).toBeNull();
  });

  it('cadastra com o país já escolhido', async () => {
    await setup();
    await click('.principal');
    await answerOptions();

    await set('#name', 'Norte');
    await set('#stateId', 'Paraná');
    await set('#managerId', 'Ana Silva');
    await click('.seta');
    await click('.menu button');

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body).toMatchObject({
      name: 'Norte',
      code: null,
      countryId: 76,
      stateId: 41,
      managerId: 'ana',
    });
    call.flush({ id: 'norte' });
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Unidade cadastrada');
  });

  it('altera devolvendo a versão lida', async () => {
    await setup();
    await click('.editar');
    api.expectOne('/api/units/sul').flush({
      name: 'Sul',
      description: '',
      code: 'S01',
      city: 'Curitiba',
      countryId: 76,
      stateId: 41,
      managerId: 'ana',
      managerName: 'Ana Silva',
      version: 'AAAAAAAAB9E=',
    });
    await answerOptions();

    await set('#city', 'Londrina');
    await click('.seta');
    await click('.menu button');

    const call = api.expectOne((r) => r.method === 'PUT');
    expect(call.request.body).toMatchObject({
      city: 'Londrina',
      stateId: 41,
      managerId: 'ana',
      version: 'AAAAAAAAB9E=',
    });
    call.flush(null, { status: 204, statusText: 'x' });
    await settle();
    await answerList();
  });

  it('no Salvar, continua no registro novo e passa a usar a versão atual', async () => {
    await setup();
    const record = (version: string) => ({
      name: 'Norte',
      countryId: 76,
      stateId: 41,
      managerId: 'ana',
      managerName: 'Ana Silva',
      version,
    });
    await click('.principal');
    await answerOptions();
    await set('#name', 'Norte');
    await set('#stateId', 'Paraná');

    await click('button[type="submit"]');
    api.expectOne((r) => r.method === 'POST').flush({ id: 'norte' });
    await settle();
    api.expectOne('/api/units/norte').flush(record('v1'));
    await answerOptions();
    expect(TestBed.inject(Router).url).toBe('/units/norte');
    expect(TestBed.inject(Snackbar).current()?.text).toContain('Unidade cadastrada');

    await click('button[type="submit"]');
    const first = api.expectOne((r) => r.method === 'PUT');
    expect(first.request.body.version).toBe('v1');
    first.flush(null, { status: 204, statusText: 'x' });
    await settle();
    api.expectOne('/api/units/norte').flush(record('v2'));
    await answerOptions();
    expect(TestBed.inject(Router).url).toBe('/units/norte');
    expect(TestBed.inject(Snackbar).current()?.text).toContain('Alterações salvas');

    await click('button[type="submit"]');
    const second = api.expectOne((r) => r.method === 'PUT');
    expect(second.request.body.version).toBe('v2');
    second.flush(null, { status: 204, statusText: 'x' });
    await settle();
    api.expectOne('/api/units/norte').flush(record('v3'));
    await answerOptions();
  });

  it('mostra o motivo quando a API recusa a exclusão', async () => {
    await setup();
    await click('.excluir');
    await click('.confirmar');

    api
      .expectOne((r) => r.method === 'DELETE')
      .flush(
        { detail: 'A unidade possui usuários vinculados.' },
        { status: 400, statusText: 'x' },
      );
    await settle();

    expect(page.querySelector('.aviso')?.textContent).toContain('usuários vinculados');
  });
});

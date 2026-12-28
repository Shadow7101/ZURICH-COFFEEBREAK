import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Access } from '../../../Services/access';
import { UnitsPage } from './units';

const item = {
  id: 'sul',
  name: 'Sul',
  code: 'S01',
  city: 'Curitiba',
  stateCode: 'PR',
  managerName: 'Ana Silva',
};

describe('Unidades', () => {
  let fixture: ComponentFixture<UnitsPage>;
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
        { provide: Access, useValue: { data: signal(access) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(UnitsPage);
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
    await click('button[type="submit"]');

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

    expect(page.querySelector('.informacao')?.textContent).toContain('Unidade cadastrada');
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
    await click('button[type="submit"]');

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

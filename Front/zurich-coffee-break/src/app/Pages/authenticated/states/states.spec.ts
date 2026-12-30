import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { listMatcher } from '../record-url';
import { Access } from '../../../Services/access';
import { StatesPage } from './states';
import { Snackbar } from '../../../Services/snackbar';

const item = { id: 41, name: 'Paraná', code: 'PR', countryId: 76, countryName: 'Brasil' };

describe('Estados', () => {
  let fixture: ComponentFixture<unknown>;
  let page: HTMLElement;
  let api: HttpTestingController;

  async function setup() {
    const access = {
      isAdministrator: true,
      menu: [],
      permissions: [1, 2, 3, 4, 5].map((securityActionId) => ({
        url: '/states',
        securityActionId,
      })),
    };
    await TestBed.configureTestingModule({
      imports: [StatesPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('states'), component: StatesPage }]),
        { provide: Access, useValue: { data: signal(access) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/states');
    fixture = harness.fixture;
    page = fixture.nativeElement as HTMLElement;
    api = TestBed.inject(HttpTestingController);
    await settle();
    api.expectOne('/api/lookups/countries').flush([{ id: 76, name: 'Brasil', code: 'BR' }]);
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
      .expectOne((r) => r.url === '/api/states' && r.method === 'GET')
      .flush({ items: [item], page: 1, totalCount: 1, totalPages: 1 });
    await settle();
  }

  async function click(selector: string) {
    page.querySelector<HTMLElement>(selector)!.click();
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

  it('cadastra informando o código numérico', async () => {
    await setup();
    await click('.principal');
    api.expectOne('/api/lookups/countries').flush([{ id: 76, name: 'Brasil', code: 'BR' }]);
    await settle();

    await set('#id', '99');
    await set('#name', 'Novo');
    await set('#code', 'NV');
    await set('#countryId', 'Brasil');
    await click('.seta');
    await click('.menu button');

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body).toEqual({ id: 99, name: 'Novo', code: 'NV', countryId: 76 });
    call.flush({ id: 99 });
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Estado cadastrado');
  });

  it('filtra pelo país', async () => {
    await setup();

    await set('.filtro', 'Brasil');
    const call = api.expectOne((r) => r.url === '/api/states');
    expect(call.request.params.get('countryId')).toBe('76');
    call.flush({ items: [item], page: 1, totalCount: 1, totalPages: 1 });
    await settle();

    await set('.filtro', 'Todos os países');
    const all = api.expectOne((r) => r.url === '/api/states');
    expect(all.request.params.has('countryId')).toBe(false);
    all.flush({ items: [item], page: 1, totalCount: 1, totalPages: 1 });
  });

  it('mostra o motivo quando a API recusa a exclusão', async () => {
    await setup();
    await click('.excluir');
    await click('.confirmar');

    api
      .expectOne('/api/states/41')
      .flush({ detail: 'Em uso por unidades.' }, { status: 400, statusText: 'x' });
    await settle();

    expect(page.querySelector('.aviso')?.textContent).toContain('Em uso');
  });
});

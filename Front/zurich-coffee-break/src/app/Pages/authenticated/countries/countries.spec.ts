import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { listMatcher } from '../record-url';
import { Access } from '../../../Services/access';
import { CountriesPage } from './countries';
import { Snackbar } from '../../../Services/snackbar';

const item = { id: 41, name: 'Paraná', code: 'PR' };

describe('Países', () => {
  let fixture: ComponentFixture<unknown>;
  let page: HTMLElement;
  let api: HttpTestingController;

  async function setup() {
    const access = {
      isAdministrator: true,
      menu: [],
      permissions: [1, 2, 3, 4, 5].map((securityActionId) => ({
        url: '/countries',
        securityActionId,
      })),
    };
    await TestBed.configureTestingModule({
      imports: [CountriesPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ matcher: listMatcher('countries'), component: CountriesPage }]),
        { provide: Access, useValue: { data: signal(access) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/countries');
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
      .expectOne((r) => r.url === '/api/countries' && r.method === 'GET')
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

    await set('#id', '99');
    await set('#name', 'Novo');
    await set('#code', 'NV');
    await click('.seta');
    await click('.menu button');

    const call = api.expectOne((r) => r.method === 'POST');
    expect(call.request.body).toEqual({ id: 99, name: 'Novo', code: 'NV' });
    call.flush({ id: 99 });
    await settle();
    await answerList();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('País cadastrado');
  });

  it('mostra o motivo quando a API recusa a exclusão', async () => {
    await setup();
    await click('.excluir');
    await click('.confirmar');

    api
      .expectOne('/api/countries/41')
      .flush({ detail: 'Em uso por unidades.' }, { status: 400, statusText: 'x' });
    await settle();

    expect(page.querySelector('.aviso')?.textContent).toContain('Em uso');
  });
});

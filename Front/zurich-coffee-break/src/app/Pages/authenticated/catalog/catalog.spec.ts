import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Access } from '../../../Services/access';
import { listMatcher } from '../record-url';
import { CatalogPage } from './catalog';
import { PRODUCTS, SUPPLIERS } from './catalog-config';
import { Snackbar } from '../../../Services/snackbar';

const permissions = ['/suppliers', '/products'].flatMap((url) =>
  [1, 2, 3, 4, 5].map((securityActionId) => ({ url, securityActionId })),
);

describe('Salvar o fornecedor', () => {
  it('mantém a tela aberta no Salvar e volta à listagem no Salvar e fechar', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          {
            matcher: listMatcher('suppliers'),
            component: CatalogPage,
            data: { config: SUPPLIERS },
          },
        ]),
        { provide: Access, useValue: { data: () => ({ permissions: [], isSupplier: false }) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/suppliers/f1');
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    const router = TestBed.inject(Router);
    const settle = async () => {
      harness.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      harness.detectChanges();
    };
    const record = (version: string) => ({
      name: 'Fornecedor',
      email: 'f@exemplo.com',
      legalName: 'Fornecedor Ltda',
      cnpj: '00.000.000/0001-00',
      isActive: true,
      version,
    });
    const click = async (selector: string) => {
      element.querySelector<HTMLElement>(selector)!.click();
      await settle();
    };
    const answer = async (method: string, body: object | null) => {
      http.expectOne((r) => r.method === method && r.url === '/api/suppliers/f1').flush(body);
      await settle();
    };

    await settle();
    await answer('GET', record('v1'));

    await click('.acao');
    await answer('PUT', null);
    await answer('GET', record('v2'));
    expect(router.url).toBe('/suppliers/f1');
    expect(TestBed.inject(Snackbar).current()?.text).toBe('Alterações salvas.');

    await click('.seta');
    await click('.menu button');
    const second = http.expectOne((r) => r.method === 'PUT');
    expect(second.request.body.version).toBe('v2');
    second.flush(null);
    await settle();
    expect(router.url).toBe('/suppliers');
  });
});

describe('Excluir o fornecedor pela edição', () => {
  it('pede confirmação e volta à listagem', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          {
            matcher: listMatcher('suppliers'),
            component: CatalogPage,
            data: { config: SUPPLIERS },
          },
        ]),
        {
          provide: Access,
          useValue: {
            data: () => ({
              permissions: [{ url: '/suppliers', securityActionId: 5 }],
              isSupplier: false,
            }),
          },
        },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/suppliers/f1');
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    const settle = async () => {
      harness.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      harness.detectChanges();
    };

    await settle();
    http.expectOne('/api/suppliers/f1').flush({ name: 'Fornecedor', version: 'v1' });
    await settle();
    element.querySelector<HTMLElement>('.botoes .excluir')!.click();
    await settle();
    expect(element.textContent).toContain('Excluir Fornecedor?');

    element.querySelector<HTMLElement>('.confirmar')!.click();
    await settle();
    http.expectOne((r) => r.method === 'DELETE').flush(null);
    await settle();
    expect(TestBed.inject(Router).url).toBe('/suppliers');
  });
});

describe('Cadastro novo', () => {
  it('abre com o Salvar habilitado', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { matcher: listMatcher('products'), component: CatalogPage, data: { config: PRODUCTS } },
        ]),
        { provide: Access, useValue: { data: () => ({ permissions, isSupplier: false }) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/products/new');
    const http = TestBed.inject(HttpTestingController);
    const settle = async () => {
      harness.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      harness.detectChanges();
    };
    await settle();
    http.match(() => true).forEach((request) => request.flush({ items: [] }));
    await settle();

    const save = harness.routeNativeElement!.querySelector<HTMLButtonElement>('.acao')!;
    expect(save.disabled).toBe(false);
  });
});

describe('Produtos dentro do fornecedor', () => {
  it('lista só os produtos dele e não repete ids entre as abas', async () => {
    await TestBed.configureTestingModule({
      imports: [CatalogPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          {
            matcher: listMatcher('suppliers'),
            component: CatalogPage,
            data: { config: SUPPLIERS },
          },
        ]),
        { provide: Access, useValue: { data: () => ({ permissions, isSupplier: false }) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create();
    const page = await harness.navigateByUrl('/suppliers', CatalogPage);
    const fixture = harness.fixture;
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    const settle = async () => {
      fixture.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();
    };
    const requests: string[] = [];
    const answer = () =>
      http
        .match(() => true)
        .forEach((request) => {
          requests.push(request.request.urlWithParams);
          const list = { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
          request.flush(
            request.request.url === '/api/suppliers/f1' ? { name: 'Fornecedor' } : list,
          );
        });

    await settle();
    answer();
    (page as unknown as { open(id: string): void }).open('f1');
    await settle();
    answer();
    await settle();
    answer();
    await settle();

    expect(element.querySelectorAll('[role=tab]')).toHaveLength(2);
    expect(requests.some((url) => /\/api\/products\?.*supplierId=f1/.test(url))).toBe(true);

    const products = element.querySelector('app-catalog')!;
    const create = [...products.querySelectorAll('button')].find(
      (button) => button.textContent?.trim() === 'Novo produto',
    )!;
    create.click();
    await settle();
    answer();
    await settle();

    const ids = [...element.querySelectorAll('[id]')].map((item) => item.id);
    expect(ids).toContain('name');
    expect(ids).toContain('vinculado-name');
    expect(new Set(ids).size).toBe(ids.length);
    expect(products.querySelector('#vinculado-supplierId')).toBeNull();
  });
});

describe('Filtros de produtos', () => {
  it('filtra por categoria e marca, mantendo as duas escolhas', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { matcher: listMatcher('products'), component: CatalogPage, data: { config: PRODUCTS } },
        ]),
        { provide: Access, useValue: { data: () => ({ permissions, isSupplier: false }) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/products');
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    const settle = async () => {
      harness.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      harness.detectChanges();
    };
    const page = { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
    const listed = { ...page, items: [{ id: 'p1', hasImage: true }, { id: 'p2', hasImage: false }] };
    await settle();
    http.expectOne('/api/products/options/suppliers').flush([]);
    http.expectOne('/api/products/options/categories').flush([{ id: 'c1', name: 'Bebidas' }]);
    http.expectOne('/api/products/options/brands').flush([{ id: 'm1', name: 'Marca A' }]);
    http.expectOne((r) => r.url === '/api/products').flush(listed);
    await settle();
    const headers = [...element.querySelectorAll('th')].map((th) => th.textContent!.trim());
    const photo = [...element.querySelectorAll('tbody tr')].map((row) =>
      row.querySelectorAll('td')[headers.indexOf('Foto')].textContent!.trim(),
    );
    expect(photo).toEqual(['Sim', 'Não']);

    const choose = async (label: string, value: string) => {
      const select = element.querySelector<HTMLSelectElement>(`select[aria-label="${label}"]`)!;
      select.value = value;
      select.dispatchEvent(new Event('change'));
      await settle();
      const request = http.expectOne((r) => r.url === '/api/products');
      request.flush(page);
      await settle();
      return request.request.params;
    };

    expect((await choose('Categoria', 'c1')).get('categoryId')).toBe('c1');
    const both = await choose('Marca', 'm1');
    expect(both.get('categoryId')).toBe('c1');
    expect(both.get('brandId')).toBe('m1');
    expect((await choose('Categoria', '')).has('categoryId')).toBe(false);
    expect([...element.querySelectorAll('th')].map((th) => th.textContent!.trim())).toContain('Marca');
  });
});

describe('Habilitar e desabilitar produto', () => {
  it('altera só a situação, com a versão atual, e atualiza a listagem', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { matcher: listMatcher('products'), component: CatalogPage, data: { config: PRODUCTS } },
        ]),
        { provide: Access, useValue: { data: () => ({ permissions, isSupplier: false }) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/products');
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    const settle = async () => {
      harness.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      harness.detectChanges();
    };
    const page = (isActive: boolean) => ({
      items: [{ id: 'p1', name: 'Bolo', isActive }],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
    });
    await settle();
    http.match((r) => r.url.includes('/options/')).forEach((request) => request.flush([]));
    http.expectOne((r) => r.url === '/api/products').flush(page(true));
    await settle();

    element.querySelector<HTMLElement>('button[title="Desabilitar"]')!.click();
    await settle();
    http.expectOne('/api/products/p1').flush({ name: 'Bolo', isActive: true, version: 'v1' });
    const update = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/products/p1');
    expect(update.request.body).toEqual({ name: 'Bolo', isActive: false, version: 'v1' });
    update.flush(null);
    await settle();
    http.expectOne((r) => r.url === '/api/products').flush(page(false));
    await settle();

    expect(TestBed.inject(Snackbar).current()?.text).toBe('Bolo: desabilitado.');
    expect(element.querySelector('button[title="Habilitar"]')).not.toBeNull();
  });
});

describe('Habilitar fornecedor', () => {
  it('habilita pela listagem o que está inativo', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { matcher: listMatcher('suppliers'), component: CatalogPage, data: { config: SUPPLIERS } },
        ]),
        { provide: Access, useValue: { data: () => ({ permissions, isSupplier: false }) } },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/suppliers');
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    const settle = async () => {
      harness.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      harness.detectChanges();
    };
    const page = {
      items: [{ id: 'f1', name: 'Fornecedor', isActive: false }],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
    };
    await settle();
    http.expectOne((r) => r.url === '/api/suppliers').flush(page);
    await settle();

    element.querySelector<HTMLElement>('button[title="Habilitar"]')!.click();
    await settle();
    http.expectOne('/api/suppliers/f1').flush({ name: 'Fornecedor', isActive: false, version: 'v1' });
    const update = http.expectOne((r) => r.method === 'PUT');
    expect(update.request.body.isActive).toBe(true);
    update.flush(null);
    await settle();
    http.expectOne((r) => r.url === '/api/suppliers').flush(page);

    expect(TestBed.inject(Snackbar).current()?.text).toBe('Fornecedor: habilitado.');
  });
});

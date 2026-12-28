import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute } from '@angular/router';
import { Access } from '../../../Services/access';
import { CatalogPage } from './catalog';
import { SUPPLIERS } from './catalog-config';

const permissions = ['/suppliers', '/products'].flatMap((url) =>
  [1, 2, 3, 4, 5].map((securityActionId) => ({ url, securityActionId })),
);

describe('Produtos dentro do fornecedor', () => {
  it('lista só os produtos dele e não repete ids entre as abas', async () => {
    await TestBed.configureTestingModule({
      imports: [CatalogPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { snapshot: { data: { config: SUPPLIERS } } } },
        { provide: Access, useValue: { data: () => ({ permissions, isSupplier: false }) } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(CatalogPage);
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
    (fixture.componentInstance as unknown as { open(id: string): void }).open('f1');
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

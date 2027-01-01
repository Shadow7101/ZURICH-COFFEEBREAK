import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Access } from '../../../Services/access';
import { Snackbar } from '../../../Services/snackbar';
import { ProductImportPage } from './product-import';

describe('Importação de produtos', () => {
  it('mostra a prévia e só grava depois da confirmação', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'products/import', component: ProductImportPage }]),
        {
          provide: Access,
          useValue: {
            data: () => ({ permissions: [{ url: '/products', securityActionId: 3 }] }),
          },
        },
      ],
    }).compileComponents();

    const harness = await RouterTestingHarness.create('/products/import');
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    const settle = async () => {
      harness.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      harness.detectChanges();
    };
    const result = (appliedAt: string | null) => ({
      id: 'i1',
      fileName: 'produtos.csv',
      appliedAt,
      previouslyAppliedAt: null,
      newCount: 1,
      updatedCount: 0,
      unchangedCount: 0,
      invalidCount: 1,
      duplicateCount: 0,
      rows: [
        { line: 2, name: 'Bolo', status: 1, messages: [], changes: [] },
        { line: 3, name: 'Suco', status: 4, messages: ['Marca inexistente.'], changes: [] },
      ],
    });
    await settle();
    // Um fornecedor só já vem escolhido.
    http.expectOne('/api/products/options/suppliers').flush([{ id: 'f1', name: 'Fornecedor' }]);
    await settle();
    http.expectOne((r) => r.url === '/api/products/imports').flush([]);
    await settle();

    const input = element.querySelector<HTMLInputElement>('input[type=file]')!;
    Object.defineProperty(input, 'files', { value: [new File(['a'], 'produtos.csv')] });
    input.dispatchEvent(new Event('change'));
    await settle();
    element.querySelector<HTMLElement>('.analisar')!.click();
    await settle();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/products/imports').flush(result(null));
    await settle();
    expect(element.textContent).toContain('Marca inexistente.');

    element.querySelector<HTMLElement>('.confirmar-importacao')!.click();
    await settle();
    http.expectNone('/api/products/imports/i1/confirm');
    element.querySelector<HTMLElement>('.confirmar')!.click();
    await settle();
    http.expectOne('/api/products/imports/i1/confirm').flush(result('2027-01-01T12:00:00'));
    await settle();
    http.expectOne((r) => r.method === 'GET').flush([]);
    await settle();

    expect(element.textContent).toContain('Cadastrado');
    expect(element.querySelector('.relatorio')).not.toBeNull();
    expect(TestBed.inject(Snackbar).current()?.text).toBe('Importação concluída.');
  });
});

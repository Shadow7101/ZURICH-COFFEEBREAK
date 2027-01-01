import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Access } from '../../../Services/access';
import { Snackbar } from '../../../Services/snackbar';
import { ProductImage } from './product-image';

describe('Imagem do produto', () => {
  async function render(version: string | null, actions = [2, 4]) {
    const permissions = actions.map((securityActionId) => ({ url: '/products', securityActionId }));
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Access, useValue: { data: () => ({ permissions }) } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(ProductImage);
    fixture.componentRef.setInput('productId', 'p1');
    fixture.componentRef.setInput('name', 'Pão de queijo');
    fixture.componentRef.setInput('version', version);
    const element = fixture.nativeElement as HTMLElement;
    const settle = async () => {
      fixture.detectChanges();
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();
    };
    const choose = async (file: File) => {
      const input = element.querySelector<HTMLInputElement>('input[type=file]')!;
      Object.defineProperty(input, 'files', { value: [file], configurable: true });
      input.dispatchEvent(new Event('change'));
      await settle();
    };
    await settle();
    return { element, settle, choose, http: TestBed.inject(HttpTestingController) };
  }

  it('envia o arquivo escolhido e passa a mostrá-lo', async () => {
    const { element, settle, choose, http } = await render(null);
    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('.remover-imagem')).toBeNull();

    await choose(new File(['conteudo'], 'pao.png', { type: 'image/png' }));
    const request = http.expectOne('/api/products/p1/image');
    expect(request.request.method).toBe('PUT');
    expect((request.request.body as FormData).get('file')).toBeTruthy();
    request.flush(null);
    await settle();

    expect(element.querySelector('img')!.getAttribute('src')).toContain('/api/products/p1/image?v=');
    expect(TestBed.inject(Snackbar).current()?.text).toBe('Imagem gravada.');
  });

  it('recusa outros formatos sem chamar a API', async () => {
    const { element, choose, http } = await render(null);

    await choose(new File(['<svg/>'], 'a.svg', { type: 'image/svg+xml' }));

    http.expectNone('/api/products/p1/image');
    expect(element.querySelector('.aviso')!.textContent).toContain('JPEG, PNG ou WebP');
  });

  it('pede confirmação antes de remover', async () => {
    const { element, settle, http } = await render('2027-01-01T10:00:00Z');
    expect(element.querySelector('img')).not.toBeNull();

    element.querySelector<HTMLElement>('.remover-imagem')!.click();
    await settle();
    http.expectNone('/api/products/p1/image');
    element.querySelector<HTMLElement>('dialog .confirmar')!.click();
    await settle();

    const request = http.expectOne('/api/products/p1/image');
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
    await settle();
    expect(element.querySelector('img')).toBeNull();
  });

  it('sem permissão de alterar, só mostra', async () => {
    const { element } = await render('2027-01-01T10:00:00Z', [2]);

    expect(element.querySelector('img')).not.toBeNull();
    expect(element.querySelector('button')).toBeNull();
  });
});

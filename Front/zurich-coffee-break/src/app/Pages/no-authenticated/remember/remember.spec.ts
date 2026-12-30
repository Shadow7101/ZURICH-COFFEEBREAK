import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { csrfInterceptor } from '../../../Services/csrf-interceptor';
import { Remember } from './remember';
import { Snackbar } from '../../../Services/snackbar';

describe('Remember', () => {
  let fixture: ComponentFixture<Remember>;
  let page: HTMLElement;
  let api: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Remember],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([csrfInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Remember);
    page = fixture.nativeElement as HTMLElement;
    api = TestBed.inject(HttpTestingController);
    await fixture.whenStable();
  });

  afterEach(() => api.verify());

  const text = (selector: string) => page.querySelector(selector)?.textContent?.trim();
  const boxes = () => Array.from(page.querySelectorAll<HTMLInputElement>('app-code-input input'));

  async function type(input: HTMLInputElement, value: string) {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function click(selector: string) {
    page.querySelector<HTMLButtonElement>(selector)!.click();
    await fixture.whenStable();
  }

  async function answer(url: string, body: object | null = null, status = 204) {
    const call = api.expectOne(url);
    call.flush(body, { status, statusText: 'x' });
    await fixture.whenStable();
    return call.request.body;
  }

  async function askCode() {
    await type(page.querySelector('#email')!, 'ana.silva@empresa.com');
    await click('button[type="submit"]');
    api.expectOne('/api/security/csrf').flush({ csrfToken: 't' });
    await answer('/api/auth/forgot-password', {}, 202);
  }

  async function typeCode(code: string) {
    for (const [i, digit] of [...code].entries()) {
      await type(boxes()[i], digit);
    }
  }

  it('não envia sem um e-mail válido', async () => {
    await click('button[type="submit"]');

    expect(text('.erro')).toBe('Informe o e-mail.');
  });

  it('percorre e-mail, código e senha nova', async () => {
    await askCode();

    expect(text('h1')).toBe('Digite o código');
    expect(text('.suave')).toContain('an****@empresa.com');

    await typeCode('123456');
    await click('button.entrar');
    expect(await answer('/api/auth/verify-reset-code')).toEqual({
      email: 'ana.silva@empresa.com',
      code: '123456',
    });

    await type(page.querySelector('#password')!, 'Nova@1234');
    await type(page.querySelector('#confirmation')!, 'Nova@1234');
    await click('button[type="submit"]');
    expect(await answer('/api/auth/reset-password')).toEqual({
      email: 'ana.silva@empresa.com',
      code: '123456',
      newPassword: 'Nova@1234',
    });

    expect(text('h1')).toBe('Senha redefinida');
  });

  it('com o código errado, mostra o erro e limpa as caixas', async () => {
    await askCode();
    await typeCode('000000');

    await click('button.entrar');
    await answer('/api/auth/verify-reset-code', { detail: 'Código inválido ou expirado.' }, 400);

    expect(text('.aviso')).toBe('Código inválido ou expirado.');
    expect(boxes().map((x) => x.value)).toEqual(['', '', '', '', '', '']);
  });

  it('não confere um código incompleto', async () => {
    await askCode();
    await typeCode('123');

    await click('button.entrar');

    expect(text('.aviso')).toContain('6 dígitos');
  });

  it('aceita o código colado e permite reenviar', async () => {
    await askCode();
    const paste = new Event('paste', { cancelable: true });
    Object.assign(paste, { clipboardData: { getData: () => ' 987-654 ' } });

    boxes()[0].dispatchEvent(paste);
    await fixture.whenStable();
    expect(
      boxes()
        .map((x) => x.value)
        .join(''),
    ).toBe('987654');

    await click('button.link');
    await answer('/api/auth/forgot-password', {}, 202);
    expect(TestBed.inject(Snackbar).current()?.text).toContain('novo código');
    expect(boxes()[0].value).toBe('');
  });

  it('não envia senha fraca ou diferente da confirmação', async () => {
    await askCode();
    await typeCode('123456');
    await click('button.entrar');
    await answer('/api/auth/verify-reset-code');

    await type(page.querySelector('#password')!, 'fraca');
    await type(page.querySelector('#confirmation')!, 'outra');
    page.querySelector('#confirmation')!.dispatchEvent(new Event('blur'));
    await click('button[type="submit"]');

    expect(text('.erro')).toContain('De 8 a 128');
    expect(page.textContent).toContain('As senhas não conferem.');
  });
});

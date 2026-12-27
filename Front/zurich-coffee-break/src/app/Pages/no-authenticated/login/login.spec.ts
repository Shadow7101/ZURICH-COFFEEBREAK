import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { provideRouter, Router } from '@angular/router';
import { csrfInterceptor } from '../../../Services/csrf-interceptor';
import { Login } from './login';

describe('Login', () => {
  let fixture: ComponentFixture<Login>;
  let page: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([csrfInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    page = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  const field = (id: string) => page.querySelector<HTMLInputElement>(`#${id}`)!;

  async function type(id: string, value: string) {
    field(id).value = value;
    field(id).dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function submit() {
    page.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await fixture.whenStable();
  }

  const text = (selector: string) => page.querySelector(selector)?.textContent?.trim();

  it('cobra os campos obrigatórios', async () => {
    await submit();

    expect(text('#email-erro')).toBe('Informe o e-mail.');
    expect(text('#password-erro')).toBe('Informe a senha.');
    expect(text('.aviso')).toBe('');
  });

  it('recusa e-mail inválido', async () => {
    await type('email', 'invalido');
    await submit();

    expect(text('#email-erro')).toBe('E-mail inválido.');
  });

  it('com os dados válidos não mostra erros', async () => {
    await type('email', 'nome@empresa.com');
    await type('password', 'Senha@123');
    await submit();

    expect(page.querySelector('.erro')).toBeNull();
    TestBed.inject(HttpTestingController).expectOne('/api/security/csrf');
  });

  it('mostra e oculta a senha', async () => {
    const toggle = page.querySelector<HTMLButtonElement>('.olho')!;

    toggle.click();
    await fixture.whenStable();
    expect(field('password').type).toBe('text');

    toggle.click();
    await fixture.whenStable();
    expect(field('password').type).toBe('password');
  });

  it('leva à recuperação de senha e à página sobre', () => {
    const links = Array.from(page.querySelectorAll('a'), (a) => a.getAttribute('href'));

    expect(links).toEqual(['/about', '/remember']);
  });

  describe('com a API', () => {
    const user = { firstName: 'Ana', email: 'ana@empresa.com', mustChangePassword: false };
    let api: HttpTestingController;

    beforeEach(async () => {
      api = TestBed.inject(HttpTestingController);
      await type('email', user.email);
      await type('password', 'Senha@123');
    });

    afterEach(() => api.verify());

    const sendToken = (csrfToken: string) =>
      api.expectOne('/api/security/csrf').flush({ csrfToken });

    function expectLogin(token: string) {
      const call = api.expectOne('/api/auth/login');
      expect(call.request.headers.get('X-CSRF-Token')).toBe(token);
      return call;
    }

    const refuse = { status: 401, statusText: 'Unauthorized' };

    async function signIn(mustChangePassword = false) {
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
      await submit();
      sendToken('anonimo');
      expectLogin('anonimo').flush({
        csrfToken: 'autenticado',
        user: { ...user, mustChangePassword },
      });
      await fixture.whenStable();
      return navigate;
    }

    it('pede o token, envia no login e vai para o início', async () => {
      expect(await signIn()).toHaveBeenCalledWith('/home');
    });

    it('com senha temporária vai para a troca de senha', async () => {
      expect(await signIn(true)).toHaveBeenCalledWith('/change-password');
    });

    it('mostra a mensagem da API quando a senha está errada, sem repetir', async () => {
      await submit();
      sendToken('t1');
      expectLogin('t1').flush({ detail: 'E-mail ou senha inválidos.' }, refuse);
      await fixture.whenStable();

      expect(text('.aviso')).toBe('E-mail ou senha inválidos.');
    });

    it('com a sessão vencida, renova o token e repete uma única vez', async () => {
      await submit();
      sendToken('velho');
      expectLogin('velho').flush({ code: 'SESSION_EXPIRED' }, refuse);
      sendToken('novo');
      expectLogin('novo').flush({ code: 'SESSION_EXPIRED' }, refuse);
      await fixture.whenStable();

      expect(text('.aviso')).toContain('Recarregue a página');
    });

    it('avisa quando há tentativas demais', async () => {
      await submit();
      sendToken('t1');
      expectLogin('t1').flush(null, { status: 429, statusText: 'Too Many Requests' });
      await fixture.whenStable();

      expect(text('.aviso')).toContain('Muitas tentativas');
    });
  });
});

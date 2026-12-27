import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { delay, of, tap } from 'rxjs';
import { App } from './app';
import { routes } from './app.routes';
import { Access, UserAccess } from './Services/access';
import { Auth, AuthUser } from './Services/auth';

const access: UserAccess = {
  isAdministrator: false,
  menu: [{ id: '1', parentId: null, module: 'Administração', resource: 'Usuários', url: '/users' }],
  permissions: [{ url: '/users', securityActionId: 1, scopeId: 4 }],
};

async function setup(user: Partial<AuthUser> | null) {
  // Como na aplicação: o usuário só é conhecido depois que a sessão é restaurada.
  const current = signal<Partial<AuthUser> | null>(null);
  const restore = () =>
    of(user).pipe(
      delay(0),
      tap((restored) => current.set(restored)),
    );
  await TestBed.configureTestingModule({
    imports: [App],
    providers: [
      provideRouter(routes),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: Auth, useValue: { user: current, restore } },
    ],
  }).compileComponents();

  const service = TestBed.inject(Access);
  vi.spyOn(service, 'load').mockReturnValue(of(access));
  const harness = await RouterTestingHarness.create();
  return async (url: string) => {
    await harness.navigateByUrl(url);
    return TestBed.inject(Router).url;
  };
}

describe('Rotas sem sessão', () => {
  it.each([
    ['/login', '/login'],
    ['/remember', '/remember'],
    ['/about', '/about'],
    ['/', '/login?returnUrl=%2Fhome'],
    ['/home', '/login?returnUrl=%2Fhome'],
    ['/users', '/login?returnUrl=%2Fusers'],
    ['/change-password', '/login?returnUrl=%2Fchange-password'],
  ])('%s abre %s', async (url, expected) => {
    const open = await setup(null);

    expect(await open(url)).toBe(expected);
  });
});

describe('Rotas com sessão', () => {
  it.each([
    ['/', '/home'],
    ['/login', '/home'],
    ['/remember', '/home'],
    ['/about', '/about'],
    ['/users', '/users'],
    ['/users/123', '/users/123'], // ainda sem tela
    ['/roles', '/home'],
    ['/inexistente', '/home'],
    ['/change-password', '/change-password'],
  ])('%s abre %s', async (url, expected) => {
    const open = await setup({ firstName: 'Ana', mustChangePassword: false });

    expect(await open(url)).toBe(expected);
  });

  it('confere a permissão também ao trocar de um recurso para outro', async () => {
    const open = await setup({ firstName: 'Ana', mustChangePassword: false });
    await open('/users');

    expect(await open('/roles')).toBe('/home');
  });

  it.each(['/home', '/users', '/login'])('com senha temporária, %s leva à troca', async (url) => {
    const open = await setup({ firstName: 'Ana', mustChangePassword: true });

    expect(await open(url)).toBe('/change-password');
  });
});

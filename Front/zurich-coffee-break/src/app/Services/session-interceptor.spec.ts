import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { Auth } from './auth';
import { sessionInterceptor } from './session-interceptor';

describe('sessionInterceptor', () => {
  const user = { firstName: 'Ana', mustChangePassword: false };
  const refuse = { status: 401, statusText: 'Unauthorized' };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([sessionInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    TestBed.inject(Auth).restore().subscribe();
    TestBed.inject(HttpTestingController).expectOne('/api/auth/me').flush(user);
  });

  function call(url: string) {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    TestBed.inject(HttpClient)
      .get(url)
      .subscribe({ error: () => {} });
    TestBed.inject(HttpTestingController).expectOne(url).flush(null, refuse);
    return navigate;
  }

  it('com a sessão perdida, esquece o usuário e leva ao login', () => {
    const navigate = call('/api/users');

    expect(TestBed.inject(Auth).user()).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { returnUrl: '/', expired: true },
    });
  });

  it('não interfere nas chamadas anônimas', () => {
    expect(call('/api/auth/login')).not.toHaveBeenCalled();
  });
});

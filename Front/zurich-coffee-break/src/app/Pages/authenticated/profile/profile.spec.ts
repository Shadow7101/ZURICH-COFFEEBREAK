import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Snackbar } from '../../../Services/snackbar';
import { ProfilePage } from './profile';

describe('Meu perfil', () => {
  it('grava os dados com a versão lida e atualiza o nome do menu', async () => {
    await TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    const fixture = TestBed.createComponent(ProfilePage);
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    const settle = async () => {
      fixture.detectChanges();
      await new Promise((resolve) => setTimeout(resolve));
      fixture.detectChanges();
    };
    const profile = {
      firstName: 'Ana',
      lastName: 'Exemplo',
      position: 'Analista',
      mobilePhone: null,
      birthDate: null,
      cpf: null,
      version: 'v1',
    };

    http.expectOne('/api/auth/profile').flush(profile);
    await settle();
    const input = element.querySelector<HTMLInputElement>('#position')!;
    input.value = 'Gerente';
    input.dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();

    const call = http.expectOne((r) => r.method === 'PUT');
    expect(call.request.body).toEqual({ ...profile, position: 'Gerente' });
    call.flush(null);
    await settle();

    http.expectOne('/api/auth/me').flush({ fullName: 'Ana Exemplo' });
    http.expectOne('/api/auth/profile').flush({ ...profile, version: 'v2' });
    expect(TestBed.inject(Snackbar).current()?.text).toBe('Perfil salvo.');
  });
});

import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { Access } from './access';
import { Auth } from './auth';

// Os guards organizam a navegação. A proteção dos dados é da API, em cada chamada.

/**
 * Só entra com sessão. Guarda o destino para voltar depois do login.
 * É uma função única de propósito: o Angular avalia em paralelo os guards de uma mesma rota, e uma
 * verificação separada da senha temporária rodaria antes de a sessão ser restaurada.
 */
function requireSession(allowTemporaryPassword: boolean): CanActivateFn {
  return (_route, state) => {
    const router = inject(Router);
    return inject(Auth)
      .restore()
      .pipe(
        map((user) => {
          if (!user) {
            return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
          }
          return (
            allowTemporaryPassword ||
            !user.mustChangePassword ||
            router.createUrlTree(['/change-password'])
          );
        }),
      );
  };
}

/** Qualquer usuário logado: é o que a troca de senha precisa. */
export const authGuard = requireSession(true);

/** Área interna: com senha temporária, leva à troca de senha. */
export const internalGuard = requireSession(false);

/** Telas de quem ainda não entrou. */
export const guestGuard: CanActivateFn = () => {
  const router = inject(Router);
  return inject(Auth)
    .restore()
    .pipe(map((user) => !user || router.createUrlTree(['/home'])));
};

/** Só abre o endereço de um recurso que o usuário pode listar. */
export const resourceGuard: CanActivateFn = (_route, state) => {
  const access = inject(Access);
  const home = inject(Router).createUrlTree(['/home']);
  return access.load().pipe(
    map((data) => access.canOpen(data, state.url) || home),
    catchError(() => of(home)),
  );
};

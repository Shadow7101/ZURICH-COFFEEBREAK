import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { Csrf } from './Services/csrf';
import { csrfInterceptor } from './Services/csrf-interceptor';
import { sessionInterceptor } from './Services/session-interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([sessionInterceptor, csrfInterceptor])),
    // Sem esperar a resposta: com a API fora do ar, a tela abre e o token é pedido no envio.
    provideAppInitializer(() => {
      inject(Csrf)
        .refresh()
        .subscribe({ error: () => {} });
    }),
  ],
};

import { Component, inject } from '@angular/core';
import { Snackbar } from '../../Services/snackbar';

/** Desenha o snackbar no canto superior direito. Fica uma vez só, na raiz da aplicação. */
@Component({
  selector: 'app-snackbar',
  styles: `
    /* A região fica sempre na página, para o leitor de tela anunciar o que entra nela. */
    :host {
      position: fixed;
      top: 1.5rem;
      right: 1.5rem;
      left: 1.5rem;
      z-index: 1000;
      display: flex;
      justify-content: flex-end;
      pointer-events: none;
    }
    .snackbar {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      min-width: min(18rem, 100%);
      max-width: 30rem;
      padding: 0.625rem 0.75rem 0.625rem 1rem;
      color: #fff;
      border-radius: 0.25rem;
      box-shadow: 0 4px 12px rgb(0 0 0 / 22%);
      pointer-events: auto;
      animation: entrar 0.2s ease-out;
    }
    .success {
      background: var(--cor-sucesso-fundo);
    }
    .info {
      background: var(--cor-primaria);
    }
    .texto {
      flex: 1;
    }
    button {
      padding: 0 0.25rem;
      font: inherit;
      font-size: 1.25rem;
      line-height: 1;
      color: inherit;
      background: none;
      border: 0;
      cursor: pointer;
    }
    button:focus-visible {
      outline: 2px solid #fff;
    }
    @keyframes entrar {
      from {
        opacity: 0;
        transform: translateX(1rem);
      }
    }
    @media (prefers-reduced-motion: reduce) {
      .snackbar {
        animation: none;
      }
    }
  `,
  host: { role: 'status' },
  template: `
    @if (snackbar.current(); as message) {
      <div
        class="snackbar"
        [class]="message.severity"
        (mouseenter)="snackbar.pause()"
        (mouseleave)="snackbar.resume()"
        (focusin)="snackbar.pause()"
        (focusout)="snackbar.resume()"
      >
        <span aria-hidden="true">{{ message.severity === 'success' ? '✓' : 'ℹ' }}</span>
        <span class="texto">{{ message.text }}</span>
        <button type="button" aria-label="Fechar aviso" (click)="snackbar.close()">×</button>
      </div>
    }
  `,
})
export class SnackbarHost {
  protected readonly snackbar = inject(Snackbar);
}

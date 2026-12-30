import { Injectable, signal } from '@angular/core';

export type Severity = 'success' | 'info';

export interface SnackbarMessage {
  text: string;
  severity: Severity;
}

const DURATION = 4000;

/**
 * Confirmação rápida do que foi feito, sobre qualquer tela: continua à vista quando a navegação
 * troca de tela. Erros não passam por aqui: ficam na própria tela até serem resolvidos.
 */
@Injectable({ providedIn: 'root' })
export class Snackbar {
  private readonly message = signal<SnackbarMessage | null>(null);
  private timer: ReturnType<typeof setTimeout> | undefined;

  readonly current = this.message.asReadonly();

  /** A mensagem nova substitui a anterior. */
  show(text: string, severity: Severity = 'success'): void {
    this.message.set({ text, severity });
    this.resume();
  }

  close(): void {
    this.pause();
    this.message.set(null);
  }

  /** Com o ponteiro ou o foco em cima, a mensagem não some. */
  pause(): void {
    clearTimeout(this.timer);
  }

  resume(): void {
    this.pause();
    this.timer = setTimeout(() => this.close(), DURATION);
  }
}

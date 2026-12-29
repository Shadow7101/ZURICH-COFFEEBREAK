import { Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';

/**
 * Botão dividido: a ação principal sempre à mostra e a secundária num menu, aberto pela seta. A
 * principal envia o formulário em volta (fora dele, avisa por `primary`); a secundária avisa por
 * `secondary`.
 */
@Component({
  selector: 'app-split-button',
  styleUrls: ['../form.css'],
  styles: `
    :host {
      position: relative;
      display: inline-flex;
    }
    .acao {
      border-radius: var(--raio-controle) 0 0 var(--raio-controle);
    }
    .seta {
      padding-inline: 0.625rem;
      border-left-color: rgb(255 255 255 / 45%);
      border-radius: 0 var(--raio-controle) var(--raio-controle) 0;
    }
    .menu {
      position: absolute;
      top: calc(100% + 0.25rem);
      left: 0;
      z-index: 10;
      min-width: 100%;
      padding: 0.25rem 0;
      background: var(--cor-cartao);
      border: 1px solid var(--cor-borda);
      border-radius: var(--raio-controle);
      box-shadow: 0 4px 12px rgb(0 0 0 / 18%);
    }
    .menu button {
      width: 100%;
      text-align: left;
      white-space: nowrap;
      border: 0;
    }
    .menu button:hover {
      background: var(--cor-fundo);
    }
  `,
  host: {
    '(document:click)': 'closeOutside($event)',
    '(keydown.escape)': 'dismiss()',
    '(focusout)': 'closeOnLeave($event)',
  },
  template: `
    <button type="submit" class="principal acao" [disabled]="disabled()" (click)="run()">
      {{ label() }}
    </button>
    <button
      #toggle
      type="button"
      class="principal seta"
      [attr.aria-label]="'Mais opções de ' + label()"
      [attr.aria-expanded]="open()"
      [disabled]="disabled()"
      (click)="open.set(!open())"
    >
      <span aria-hidden="true">▼</span>
    </button>
    @if (open() && !disabled()) {
      <div class="menu">
        <button type="button" (click)="choose()">{{ secondaryLabel() }}</button>
      </div>
    }
  `,
})
export class SplitButton {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly toggle = viewChild.required<ElementRef<HTMLButtonElement>>('toggle');

  readonly label = input.required<string>();
  readonly secondaryLabel = input.required<string>();
  readonly disabled = input(false);
  readonly primary = output<void>();
  readonly secondary = output<void>();

  protected readonly open = signal(false);

  protected run(): void {
    this.open.set(false);
    this.primary.emit();
  }

  protected choose(): void {
    this.open.set(false);
    this.secondary.emit();
  }

  protected closeOutside(event: Event): void {
    if (!this.element.nativeElement.contains(event.target as Node)) {
      this.open.set(false);
    }
  }

  /** Esc fecha o menu e devolve o foco à seta. */
  protected dismiss(): void {
    if (this.open()) {
      this.open.set(false);
      this.toggle().nativeElement.focus();
    }
  }

  /** Sair do componente pelo teclado também fecha o menu. */
  protected closeOnLeave(event: FocusEvent): void {
    const next = event.relatedTarget as Node | null;
    if (next && !this.element.nativeElement.contains(next)) {
      this.open.set(false);
    }
  }
}

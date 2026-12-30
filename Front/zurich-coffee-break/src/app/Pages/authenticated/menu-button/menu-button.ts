import { Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';

export interface MenuOption {
  id: string;
  label: string;
  danger?: boolean;
}

/** Botão que abre um menu de ações. Fecha ao escolher, ao clicar fora, com Esc ou ao sair pelo teclado. */
@Component({
  selector: 'app-menu-button',
  styleUrls: ['../form.css'],
  styles: `
    :host {
      position: relative;
      display: inline-flex;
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
    .menu .excluir {
      color: var(--cor-erro);
    }
  `,
  host: {
    '(document:click)': 'closeOutside($event)',
    '(keydown.escape)': 'dismiss()',
    '(focusout)': 'closeOnLeave($event)',
  },
  template: `
    <button
      #toggle
      type="button"
      [attr.aria-expanded]="open()"
      [disabled]="disabled()"
      (click)="open.set(!open())"
    >
      {{ label() }} <span aria-hidden="true">▼</span>
    </button>
    @if (open() && !disabled()) {
      <div class="menu">
        @for (option of options(); track option.id) {
          <button type="button" [class.excluir]="option.danger" (click)="choose(option.id)">
            {{ option.label }}
          </button>
        }
      </div>
    }
  `,
})
export class MenuButton {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly toggle = viewChild.required<ElementRef<HTMLButtonElement>>('toggle');

  readonly label = input.required<string>();
  readonly options = input.required<MenuOption[]>();
  readonly disabled = input(false);
  readonly chosen = output<string>();

  protected readonly open = signal(false);

  protected choose(id: string): void {
    this.open.set(false);
    this.chosen.emit(id);
  }

  protected closeOutside(event: Event): void {
    if (!this.element.nativeElement.contains(event.target as Node)) {
      this.open.set(false);
    }
  }

  /** Esc fecha o menu e devolve o foco ao botão. */
  protected dismiss(): void {
    if (this.open()) {
      this.open.set(false);
      this.toggle().nativeElement.focus();
    }
  }

  protected closeOnLeave(event: FocusEvent): void {
    const next = event.relatedTarget as Node | null;
    if (next && !this.element.nativeElement.contains(next)) {
      this.open.set(false);
    }
  }
}

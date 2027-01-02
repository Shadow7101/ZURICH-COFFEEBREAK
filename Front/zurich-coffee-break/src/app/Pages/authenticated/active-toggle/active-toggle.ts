import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, output, signal } from '@angular/core';
import { finalize, switchMap } from 'rxjs';
import { Catalog } from '../../../Services/catalog';
import { errorMessage } from '../../../Services/error-message';
import { Snackbar } from '../../../Services/snackbar';

/** Habilita ou desabilita um registro pela listagem. O desenho vem de `tabela.css`. */
@Component({
  selector: 'app-active-toggle',
  host: { style: 'display: contents' },
  template: `
    <button
      type="button"
      class="situacao"
      [class.desligado]="!active()"
      [title]="active() ? 'Desabilitar' : 'Habilitar'"
      [disabled]="pending()"
      (click)="toggle()"
    >
      {{ active() ? 'Desabilitar' : 'Habilitar' }}
    </button>
  `,
})
export class ActiveToggle {
  private readonly catalog = inject(Catalog);
  private readonly snackbar = inject(Snackbar);

  /** Endereço do cadastro na API, sem o `/api` (ex.: `/units`). */
  readonly url = input.required<string>();
  readonly recordId = input.required<string | number>();
  readonly name = input.required<string>();
  readonly active = input.required<boolean>();
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  readonly changed = output<void>();
  readonly failed = output<string>();

  protected readonly pending = signal(false);

  /** Relê o registro para alterar só a situação, com a versão atual. */
  protected toggle(): void {
    if (this.pending()) {
      return;
    }
    const url = this.url();
    const id = String(this.recordId());
    const name = this.name();
    const active = !this.active();
    this.saving.emit();
    this.pending.set(true);
    this.catalog
      .get(url, id)
      .pipe(
        switchMap((record) => this.catalog.update(url, id, { ...record, isActive: active })),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          this.snackbar.show(`${name}: ${active ? 'habilitado' : 'desabilitado'}.`);
          this.changed.emit();
        },
        error: (error: HttpErrorResponse) => this.failed.emit(errorMessage(error)),
      });
  }
}

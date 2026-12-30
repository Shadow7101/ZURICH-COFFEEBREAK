import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import { RoleTag, RoleTags } from '../../../Services/role-tags';
import { Snackbar } from '../../../Services/snackbar';
import { Chip } from '../chip/chip';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';

/** Filtro da listagem de perfis por chip, com o cadastro e a exclusão de chips. */
@Component({
  imports: [Chip, ConfirmDialog],
  selector: 'app-chip-bar',
  styleUrls: ['../list.css', './chip-bar.css'],
  templateUrl: './chip-bar.html',
})
export class ChipBar implements OnInit {
  private readonly tags = inject(RoleTags);
  private readonly snackbar = inject(Snackbar);

  /** Ids dos chips que filtram a listagem. */
  readonly selected = input<readonly string[]>([]);
  readonly canCreate = input(false);
  readonly canDelete = input(false);
  readonly selectedChange = output<string[]>();
  /** Um chip foi excluído: os perfis mostrados podem tê-lo. */
  readonly deleted = output<string>();

  protected readonly items = signal<RoleTag[]>([]);
  protected readonly managing = signal(false);
  protected readonly pending = signal(false);
  protected readonly confirming = signal<RoleTag | null>(null);
  protected readonly notice = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.tags.list().subscribe({
      next: (items) => this.items.set(items),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected toggle(id: string): void {
    const current = this.selected();
    this.selectedChange.emit(
      current.includes(id) ? current.filter((x) => x !== id) : [...current, id],
    );
  }

  protected manage(): void {
    this.notice.set('');
    this.managing.update((value) => !value);
  }

  protected create(event: Event, name: HTMLInputElement): void {
    event.preventDefault();
    const value = name.value.trim();
    if (this.pending()) {
      return;
    }
    if (value.length < 2) {
      this.notice.set('Informe o nome do chip, com ao menos 2 caracteres.');
      return;
    }
    this.notice.set('');
    this.pending.set(true);
    this.tags
      .create(value)
      .pipe(finalize(() => this.pending.set(false)))
      .subscribe({
        next: () => {
          name.value = '';
          this.snackbar.show('Chip cadastrado.');
          this.load();
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  protected remove(chip: RoleTag): void {
    this.confirming.set(null);
    this.notice.set('');
    this.tags.delete(chip.id).subscribe({
      next: () => {
        this.snackbar.show(`Chip ${chip.name} excluído.`);
        this.deleted.emit(chip.id);
        this.load();
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

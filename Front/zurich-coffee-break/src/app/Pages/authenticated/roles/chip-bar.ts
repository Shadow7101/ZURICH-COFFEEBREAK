import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { finalize, switchMap } from 'rxjs';
import { errorMessage } from '../../../Services/error-message';
import { RoleTag, RoleTags, TAG_COLORS, TagColor } from '../../../Services/role-tags';
import { Snackbar } from '../../../Services/snackbar';
import { Chip } from '../chip/chip';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { Skeleton } from '../skeleton/skeleton';

/** Filtro da listagem de perfis por chip, com o cadastro, a troca de cor e a exclusão de chips. */
@Component({
  imports: [Chip, ConfirmDialog, Skeleton],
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
  readonly canEdit = input(false);
  readonly canDelete = input(false);
  readonly selectedChange = output<string[]>();
  /** Um chip foi excluído: os perfis mostrados podem tê-lo. */
  readonly deleted = output<string>();
  /** A cor de um chip mudou. */
  readonly recolored = output<void>();

  protected readonly colors = TAG_COLORS;
  protected readonly items = signal<RoleTag[]>([]);
  protected readonly loaded = signal(false);
  protected readonly managing = signal(false);
  protected readonly pending = signal(false);
  protected readonly confirming = signal<RoleTag | null>(null);
  protected readonly notice = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.tags.list().subscribe({
      next: (items) => {
        this.items.set(items);
        this.loaded.set(true);
      },
      error: (error: HttpErrorResponse) => {
        this.notice.set(errorMessage(error));
        this.loaded.set(true);
      },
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

  protected create(event: Event, name: HTMLInputElement, color: string): void {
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
      .create({ name: value, color: color as TagColor })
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

  protected recolor(chip: RoleTag, select: HTMLSelectElement): void {
    this.notice.set('');
    this.pending.set(true);
    this.tags
      .get(chip.id)
      .pipe(
        switchMap(({ name, version }) =>
          this.tags.update(chip.id, { name, version, color: select.value as TagColor }),
        ),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          this.snackbar.show(`Cor do chip ${chip.name} alterada.`);
          // Quem recebe o aviso relê a listagem e os chips.
          this.recolored.emit();
        },
        error: (error: HttpErrorResponse) => {
          select.value = chip.color;
          this.notice.set(errorMessage(error));
        },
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

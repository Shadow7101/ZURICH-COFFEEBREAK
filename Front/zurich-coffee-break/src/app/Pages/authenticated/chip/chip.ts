import { Component, input, output } from '@angular/core';
import { TagColor } from '../../../Services/role-tags';

/**
 * Chip no estilo do Mantis. Com `selectable`, é um botão de liga e desliga (preenchido quando
 * ligado); com `removable`, ganha o ×.
 */
@Component({
  selector: 'app-chip',
  styleUrl: './chip.css',
  templateUrl: './chip.html',
})
export class Chip {
  readonly label = input.required<string>();
  readonly color = input<TagColor>('primary');
  readonly selectable = input(false);
  readonly selected = input(false);
  readonly removable = input(false);
  /** Texto do × para leitores de tela e dica do mouse. */
  readonly removeLabel = input('Remover');
  readonly toggled = output<void>();
  readonly removed = output<void>();
}

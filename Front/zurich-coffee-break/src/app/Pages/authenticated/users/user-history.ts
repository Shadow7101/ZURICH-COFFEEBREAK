import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, OnInit, signal } from '@angular/core';
import { errorMessage } from '../../../Services/error-message';
import { shortDate } from '../../../Services/orders';
import { HistoryEntry, Snapshot, Users } from '../../../Services/users';
import { formatCpf } from '../cpf-field';
import { FormSkeleton } from '../skeleton/skeleton';

/** Rótulos dos campos monitorados, na ordem em que aparecem. Campo novo na API sem rótulo mostra o nome. */
const LABELS: Record<string, string> = {
  firstName: 'Nome',
  lastName: 'Sobrenome',
  cpf: 'CPF',
  birthDate: 'Data de nascimento',
  mobilePhone: 'Celular',
  position: 'Cargo',
};

/** Aba "Histórico de Alterações" do usuário: as alterações e a comparação entre duas versões. */
@Component({
  imports: [DatePipe, FormSkeleton],
  selector: 'app-user-history',
  styleUrl: './user-history.css',
  templateUrl: './user-history.html',
})
export class UserHistory implements OnInit {
  private readonly users = inject(Users);

  readonly userId = input.required<string>();

  protected readonly entries = signal<HistoryEntry[] | null>(null);
  protected readonly notice = signal('');

  /** Todas as versões, da mais recente para a primeira, cada uma com os dados que valiam nela. */
  protected readonly versions = computed(() => {
    const entries = this.entries() ?? [];
    if (!entries.length) {
      return [];
    }
    const first = entries[entries.length - 1];
    return [
      ...entries.map((entry) => ({ number: entry.version, data: entry.newData })),
      { number: first.version - 1, data: first.previousData },
    ];
  });
  /** Começa comparando a versão atual com a anterior. */
  protected readonly from = linkedSignal(() => this.versions()[1]?.number ?? 0);
  protected readonly to = linkedSignal(() => this.versions()[0]?.number ?? 0);
  protected readonly comparison = computed(() => {
    const data = (number: number) => this.versions().find((v) => v.number === number)?.data ?? {};
    const before: Snapshot = data(this.from());
    const after: Snapshot = data(this.to());
    return this.fields(Object.keys({ ...before, ...after })).map((key) => ({
      key,
      before: before[key] ?? null,
      after: after[key] ?? null,
      changed: (before[key] ?? null) !== (after[key] ?? null),
    }));
  });

  ngOnInit(): void {
    this.users.history(this.userId()).subscribe({
      next: (entries) => this.entries.set(entries),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected fields(keys: string[]): string[] {
    const known = Object.keys(LABELS);
    return [...known.filter((key) => keys.includes(key)), ...keys.filter((k) => !known.includes(k))];
  }

  protected label(key: string): string {
    return LABELS[key] ?? key;
  }

  protected display(key: string, value: string | null | undefined): string {
    if (!value) {
      return '—';
    }
    if (key === 'cpf') {
      return formatCpf(value);
    }
    return key === 'birthDate' ? shortDate(value) : value;
  }
}

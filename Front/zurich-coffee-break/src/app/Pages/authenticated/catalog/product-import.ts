import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, ElementRef, inject, OnInit, signal, viewChild } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize, Observable } from 'rxjs';
import { Access } from '../../../Services/access';
import { Catalog } from '../../../Services/catalog';
import { errorMessage } from '../../../Services/error-message';
import {
  ImportStatus,
  ImportSummary,
  ProductImportResult,
  ProductImports,
} from '../../../Services/product-import';
import { Snackbar } from '../../../Services/snackbar';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';
import { PageIcon } from '../page-icon';
import { Option, PRODUCTS } from './catalog-config';

const CREATE = 3;
const UPDATE = 4;

/** Exportação e importação dos produtos de um fornecedor em CSV. */
@Component({
  imports: [ConfirmDialog, DatePipe, PageIcon],
  selector: 'app-product-import',
  styleUrls: ['../content.css', '../list.css', './product-import.css'],
  templateUrl: './product-import.html',
})
export class ProductImportPage implements OnInit {
  private readonly imports = inject(ProductImports);
  private readonly catalog = inject(Catalog);
  private readonly access = inject(Access);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly snackbar = inject(Snackbar);
  private readonly fileInput = viewChild<ElementRef<HTMLInputElement>>('fileInput');

  protected readonly suppliers = signal<Option[]>([]);
  protected readonly supplierId = signal('');
  protected readonly file = signal<File | null>(null);
  protected readonly result = signal<ProductImportResult | null>(null);
  protected readonly history = signal<ImportSummary[]>([]);
  protected readonly busy = signal<'' | 'export' | 'preview' | 'confirm' | 'report' | 'open'>('');
  protected readonly confirming = signal(false);
  protected readonly notice = signal('');
  protected readonly onlyProblems = signal(false);

  protected readonly canImport = computed(
    () =>
      !!this.access
        .data()
        ?.permissions.some(
          (p) =>
            p.url === PRODUCTS.url &&
            (p.securityActionId === CREATE || p.securityActionId === UPDATE),
        ),
  );
  protected readonly changes = computed(() => {
    const result = this.result();
    return result ? result.newCount + result.updatedCount : 0;
  });
  protected readonly rows = computed(() => {
    const rows = this.result()?.rows ?? [];
    return this.onlyProblems()
      ? rows.filter(
          (row) => row.status === ImportStatus.Invalid || row.status === ImportStatus.Duplicate,
        )
      : rows;
  });

  ngOnInit(): void {
    const chosen = this.route.snapshot.queryParamMap.get('supplierId');
    this.catalog.options('/api/products/options/suppliers').subscribe({
      next: (suppliers) => {
        this.suppliers.set(suppliers);
        // O usuário de fornecedor só tem o próprio.
        const only = suppliers.length === 1 ? String(suppliers[0].id) : '';
        this.choose(suppliers.some((s) => s.id === chosen) ? chosen! : only);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected choose(supplierId: string): void {
    this.supplierId.set(supplierId);
    this.discard();
    this.history.set([]);
    if (supplierId) {
      this.loadHistory();
    }
  }

  protected pick(input: HTMLInputElement): void {
    this.file.set(input.files?.[0] ?? null);
    this.result.set(null);
    this.notice.set('');
  }

  protected download(): void {
    const name = this.suppliers().find((s) => s.id === this.supplierId())?.name ?? 'fornecedor';
    this.run('export', this.imports.export(this.supplierId()), (file) =>
      save(file, `produtos-${name.replace(/[^\p{L}\p{N}]+/gu, '-')}.csv`),
    );
  }

  protected analyze(): void {
    const file = this.file();
    if (file) {
      this.run('preview', this.imports.preview(this.supplierId(), file), (result) => {
        this.onlyProblems.set(false);
        this.result.set(result);
      });
    }
  }

  protected confirm(): void {
    this.confirming.set(false);
    this.run('confirm', this.imports.confirm(this.result()!.id), (result) => {
      this.result.set(result);
      this.clearFile();
      this.snackbar.show('Importação concluída.');
      this.loadHistory();
    });
  }

  protected open(id: string): void {
    this.run('open', this.imports.get(id), (result) => {
      this.onlyProblems.set(false);
      this.clearFile();
      this.result.set(result);
    });
  }

  protected report(): void {
    this.run('report', this.imports.report(this.result()!.id), (file) =>
      save(file, 'resultado-da-importacao.csv'),
    );
  }

  protected back(): void {
    void this.router.navigate([PRODUCTS.url]);
  }

  protected statusName(status: ImportStatus, applied: boolean): string {
    switch (status) {
      case ImportStatus.New:
        return applied ? 'Cadastrado' : 'Novo';
      case ImportStatus.Update:
        return applied ? 'Atualizado' : 'A atualizar';
      case ImportStatus.Unchanged:
        return 'Sem alteração';
      case ImportStatus.Duplicate:
        return 'Possível duplicidade';
      default:
        return 'Inválido';
    }
  }

  protected isProblem(status: ImportStatus): boolean {
    return status === ImportStatus.Invalid || status === ImportStatus.Duplicate;
  }

  private loadHistory(): void {
    this.imports.history(this.supplierId()).subscribe({
      next: (history) => this.history.set(history),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  private discard(): void {
    this.result.set(null);
    this.notice.set('');
    this.clearFile();
  }

  private clearFile(): void {
    this.file.set(null);
    const input = this.fileInput()?.nativeElement;
    if (input) {
      input.value = '';
    }
  }

  private run<T>(
    task: 'export' | 'preview' | 'confirm' | 'report' | 'open',
    request: Observable<T>,
    done: (value: T) => void,
  ): void {
    this.notice.set('');
    this.busy.set(task);
    request.pipe(finalize(() => this.busy.set(''))).subscribe({
      next: done,
      error: (error: HttpErrorResponse) =>
        // Em download o corpo do erro vem como arquivo e não é legível.
        this.notice.set(
          error.error instanceof Blob
            ? 'Não foi possível gerar o arquivo. Tente novamente.'
            : errorMessage(error),
        ),
    });
  }
}

function save(file: Blob, name: string): void {
  const url = URL.createObjectURL(file);
  const link = document.createElement('a');
  link.href = url;
  link.download = name;
  link.click();
  // Revogar no mesmo instante pode cancelar o download em alguns navegadores.
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

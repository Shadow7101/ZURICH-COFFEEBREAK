import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

/** Situação de uma linha, na numeração da API. */
export enum ImportStatus {
  New = 1,
  Update = 2,
  Unchanged = 3,
  Invalid = 4,
  Duplicate = 5,
}

export interface ImportRow {
  line: number;
  name: string;
  status: ImportStatus;
  productId: string | null;
  messages: string[];
  changes: { field: string; from: string; to: string }[];
}

export interface ImportSummary {
  id: string;
  fileName: string;
  createdAt: string;
  createdByName: string;
  /** `null` enquanto é só prévia. */
  appliedAt: string | null;
  newCount: number;
  updatedCount: number;
  unchangedCount: number;
  invalidCount: number;
  duplicateCount: number;
}

export interface ProductImportResult extends ImportSummary {
  previouslyAppliedAt: string | null;
  rows: ImportRow[];
}

@Injectable({ providedIn: 'root' })
export class ProductImports {
  private readonly http = inject(HttpClient);

  export(supplierId: string): Observable<Blob> {
    return this.http.get('/api/products/export', { params: { supplierId }, responseType: 'blob' });
  }

  preview(supplierId: string, file: File): Observable<ProductImportResult> {
    const data = new FormData();
    data.append('supplierId', supplierId);
    data.append('file', file);
    return this.http.post<ProductImportResult>('/api/products/imports', data);
  }

  confirm(id: string): Observable<ProductImportResult> {
    return this.http.post<ProductImportResult>(`/api/products/imports/${id}/confirm`, {});
  }

  history(supplierId: string): Observable<ImportSummary[]> {
    return this.http.get<ImportSummary[]>('/api/products/imports', { params: { supplierId } });
  }

  get(id: string): Observable<ProductImportResult> {
    return this.http.get<ProductImportResult>(`/api/products/imports/${id}`);
  }

  report(id: string): Observable<Blob> {
    return this.http.get(`/api/products/imports/${id}/report`, { responseType: 'blob' });
  }
}

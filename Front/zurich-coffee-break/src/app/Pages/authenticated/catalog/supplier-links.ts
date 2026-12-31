import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, signal, WritableSignal } from '@angular/core';
import { catchError, of } from 'rxjs';
import { Access } from '../../../Services/access';
import { Catalog } from '../../../Services/catalog';
import { errorMessage } from '../../../Services/error-message';
import { Page } from '../../../Services/users';
import { Option } from './catalog-config';
import { Snackbar } from '../../../Services/snackbar';
import { Skeleton } from '../skeleton/skeleton';

interface Link {
  id: string;
  name: string;
}

/** Unidades atendidas e usuários de um fornecedor, gravados um vínculo por vez. */
@Component({
  imports: [Skeleton],
  selector: 'app-supplier-links',
  styleUrls: ['../content.css', '../list.css'],
  styles: '.filtros { margin-top: 1rem; } h2 { margin-top: 1.5rem; }',
  templateUrl: './supplier-links.html',
})
export class SupplierLinks implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly catalog = inject(Catalog);
  private readonly access = inject(Access);
  private readonly snackbar = inject(Snackbar);

  readonly supplierId = input.required<string>();

  /** `null` enquanto a API não responde. */
  protected readonly units = signal<Link[] | null>(null);
  protected readonly users = signal<Link[] | null>(null);
  protected readonly unitOptions = signal<Option[]>([]);
  protected readonly userOptions = signal<Option[]>([]);
  protected readonly notice = signal('');

  protected readonly groups = computed(() =>
    [
      {
        url: '/supplier-units',
        title: 'Unidades atendidas',
        key: 'unitId',
        links: this.units(),
        options: this.unitOptions(),
      },
      {
        url: '/supplier-users',
        title: 'Usuários do fornecedor',
        key: 'userId',
        links: this.users(),
        options: this.userOptions(),
      },
    ].filter((group) => this.can(group.url, 1)),
  );

  ngOnInit(): void {
    this.load();
  }

  protected can(url: string, action: number): boolean {
    return !!this.access
      .data()
      ?.permissions.some((p) => p.url === url && p.securityActionId === action);
  }

  protected add(url: string, key: string, select: HTMLSelectElement): void {
    if (!select.value) {
      return;
    }
    this.notice.set('');
    this.http.post(`/api${url}`, { supplierId: this.supplierId(), [key]: select.value }).subscribe({
      next: () => {
        select.value = '';
        this.snackbar.show('Vínculo incluído.');
        this.load();
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected remove(url: string, id: string): void {
    this.notice.set('');
    this.http.delete(`/api${url}/${this.supplierId()}/${id}`).subscribe({
      next: () => {
        this.snackbar.show('Vínculo removido.');
        this.load();
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  private failed(links: WritableSignal<Link[] | null>, error: HttpErrorResponse): void {
    this.notice.set(errorMessage(error));
    links.update((current) => current ?? []);
  }

  private load(): void {
    const query = `?supplierId=${this.supplierId()}&pageSize=100`;
    if (this.can('/supplier-units', 1)) {
      this.http
        .get<Page<{ unitId: string; unitName: string }>>(`/api/supplier-units${query}`)
        .subscribe({
          next: (page) =>
            this.units.set(page.items.map((x) => ({ id: x.unitId, name: x.unitName }))),
          error: (error: HttpErrorResponse) => this.failed(this.units, error),
        });
      this.catalog
        .options('/api/orders/options/units')
        .pipe(catchError(() => of<Option[]>([])))
        .subscribe((options) => this.unitOptions.set(options));
    }
    if (this.can('/supplier-users', 1)) {
      this.http
        .get<Page<{ userId: string; userName: string }>>(`/api/supplier-users${query}`)
        .subscribe({
          next: (page) =>
            this.users.set(page.items.map((x) => ({ id: x.userId, name: x.userName }))),
          error: (error: HttpErrorResponse) => this.failed(this.users, error),
        });
    }
    if (this.can('/supplier-users', 3)) {
      this.http
        .get<{ id: string; name: string; email: string }[]>('/api/supplier-users/candidates')
        .subscribe((users) =>
          this.userOptions.set(users.map((x) => ({ id: x.id, name: `${x.name} (${x.email})` }))),
        );
    }
  }
}

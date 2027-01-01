import { HttpClient } from '@angular/common/http';
import { Component, effect, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Access } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { Skeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';

const APPROVE = 6;

@Component({
  imports: [PageIcon, RouterLink, Skeleton],
  selector: 'app-home',
  styleUrls: ['../content.css'],
  template: `
    <h1><app-page-icon />Olá, {{ auth.user()?.firstName }}</h1>
    @if (pending()) {
      <p>
        <a routerLink="/orders">{{ pending() }} pedido(s) aguardando sua aprovação</a>
      </p>
    }
    @if (access.data(); as data) {
      @if (data.menu.length) {
        <p class="suave">Escolha por onde começar.</p>
        <ul class="atalhos">
          @for (item of data.menu; track item.id) {
            <li>
              <a [routerLink]="item.url">
                {{ item.resource }}
                <small>{{ item.module }}</small>
              </a>
            </li>
          }
        </ul>
      } @else {
        <p class="suave">Seu usuário ainda não tem acesso a nenhuma tela.</p>
      }
    } @else if (!access.failed()) {
      <ul class="atalhos" role="status" aria-label="Carregando">
        @for (item of [1, 2, 3, 4]; track item) {
          <li><app-skeleton height="5rem" radius="0.375rem" /></li>
        }
      </ul>
    }
  `,
})
export class Home {
  protected readonly auth = inject(Auth);
  protected readonly access = inject(Access);
  protected readonly pending = signal(0);
  private readonly http = inject(HttpClient);

  constructor() {
    // Só para quem pode aprovar pedidos.
    effect(() => {
      const approves = this.access
        .data()
        ?.permissions.some((p) => p.url === '/orders' && p.securityActionId === APPROVE);
      if (approves) {
        this.http
          .get<{ totalCount: number }>('/api/orders?pendingMyApproval=true&pageSize=1')
          .subscribe({ next: (page) => this.pending.set(page.totalCount), error: () => {} });
      }
    });
  }
}

import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Access } from '../../../Services/access';
import { Auth } from '../../../Services/auth';

@Component({
  imports: [RouterLink],
  selector: 'app-home',
  styleUrls: ['../content.css'],
  template: `
    <h1>Olá, {{ auth.user()?.firstName }}</h1>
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
    }
  `,
})
export class Home {
  protected readonly auth = inject(Auth);
  protected readonly access = inject(Access);
}

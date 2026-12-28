import { Component } from '@angular/core';

/** Moldura das telas sem autenticação: marca, fundo, cartão e rodapé. O conteúdo vai no cartão. */
@Component({
  selector: 'app-auth-layout',
  styleUrl: './auth-layout.css',
  templateUrl: './auth-layout.html',
})
export class AuthLayout {
  protected readonly year = new Date().getFullYear();
}

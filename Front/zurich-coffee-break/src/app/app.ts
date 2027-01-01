import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { SnackbarHost } from './Pages/snackbar/snackbar-host';
import { Theme } from './Services/theme';

@Component({
  imports: [RouterOutlet, SnackbarHost],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  constructor() {
    // Aplica o tema escolhido também nas telas sem login.
    inject(Theme);
  }
}

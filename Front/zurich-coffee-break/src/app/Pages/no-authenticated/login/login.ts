import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { AuthLayout } from '../auth-layout/auth-layout';

@Component({
  imports: [ReactiveFormsModule, RouterLink, AuthLayout],
  selector: 'app-login',
  styleUrls: ['../auth-form.css', './login.css'],
  templateUrl: './login.html',
})
export class Login {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;
  private readonly formBuilder = inject(NonNullableFormBuilder);

  // Os limites acompanham os do LoginRequest da API.
  protected readonly form = this.formBuilder.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(120)]],
    password: ['', [Validators.required, Validators.maxLength(128)]],
  });

  protected readonly showPassword = signal(false);
  protected readonly notice = signal('');
  protected readonly pending = signal(false);
  protected readonly expired = this.query.has('expired');

  protected invalid(name: 'email' | 'password'): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected togglePassword(): void {
    this.showPassword.update((visible) => !visible);
  }

  protected submit(): void {
    this.notice.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.pending()) {
      return;
    }

    const { email, password } = this.form.getRawValue();
    this.pending.set(true);
    this.auth
      .login(email, password)
      .pipe(finalize(() => this.pending.set(false)))
      .subscribe({
        next: (user) => {
          this.form.reset(); // a senha não fica na memória da tela
          this.router.navigateByUrl(
            user.mustChangePassword ? '/change-password' : this.returnUrl(),
          );
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  /** Somente caminhos da própria aplicação. */
  private returnUrl(): string {
    const url = this.query.get('returnUrl') ?? '';
    return url.startsWith('/') && !url.startsWith('//') ? url : '/home';
  }
}

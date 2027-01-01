import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { PASSWORD_RULE, passwordPolicy } from '../../../Services/password-policy';
import { AuthLayout } from '../../no-authenticated/auth-layout/auth-layout';
import { Snackbar } from '../../../Services/snackbar';
import { PageIcon } from '../page-icon';

/** Troca de senha do usuário logado. Obrigatória enquanto a senha for temporária. */
@Component({
  imports: [PageIcon, ReactiveFormsModule, RouterLink, AuthLayout],
  selector: 'app-change-password',
  styleUrls: ['../../no-authenticated/auth-form.css'],
  templateUrl: './change-password.html',
})
export class ChangePassword {
  private readonly snackbar = inject(Snackbar);
  protected readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly rule = PASSWORD_RULE;
  protected readonly form = this.formBuilder.group({
    current: ['', [Validators.required, Validators.maxLength(128)]],
    password: ['', [Validators.required, passwordPolicy]],
    confirmation: ['', Validators.required],
  });

  protected readonly showPassword = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');

  protected invalid(name: 'current' | 'password'): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected mismatch(): boolean {
    const { password, confirmation } = this.form.getRawValue();
    return this.form.controls.confirmation.touched && password !== confirmation;
  }

  protected submit(): void {
    const { current, password, confirmation } = this.form.getRawValue();
    if (this.form.invalid || password !== confirmation) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.pending()) {
      return;
    }

    this.notice.set('');
    this.pending.set(true);
    this.auth
      .changePassword(current, password)
      .pipe(finalize(() => this.pending.set(false)))
      .subscribe({
        next: () => {
          this.snackbar.show('Senha alterada.');
          void this.router.navigate(['/home']);
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  protected logout(): void {
    this.auth.logout().subscribe({
      next: () => this.router.navigate(['/login']),
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

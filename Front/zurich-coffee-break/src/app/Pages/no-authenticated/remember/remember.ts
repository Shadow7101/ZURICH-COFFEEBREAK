import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, Observable } from 'rxjs';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { passwordPolicy } from '../../../Services/password-policy';
import { AuthLayout } from '../auth-layout/auth-layout';
import { CodeInput } from '../code-input/code-input';
import { Snackbar } from '../../../Services/snackbar';

type Step = 'email' | 'code' | 'password' | 'done';

/**
 * Recuperação de senha em etapas: e-mail, código e senha nova. E-mail e código ficam somente em
 * memória (nunca na URL), por isso recarregar a página recomeça o processo.
 */
@Component({
  imports: [ReactiveFormsModule, RouterLink, AuthLayout, CodeInput],
  selector: 'app-remember',
  styleUrls: ['../auth-form.css'],
  templateUrl: './remember.html',
})
export class Remember {
  private readonly auth = inject(Auth);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly emailForm = this.formBuilder.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(120)]],
  });

  protected readonly passwordForm = this.formBuilder.group({
    password: ['', [Validators.required, passwordPolicy]],
    confirmation: ['', Validators.required],
  });

  protected readonly step = signal<Step>('email');
  protected readonly code = signal('');
  protected readonly showPassword = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private readonly snackbar = inject(Snackbar);

  private get email(): string {
    return this.emailForm.getRawValue().email.trim();
  }

  /** Mostra o bastante para a pessoa reconhecer o endereço. */
  protected maskedEmail(): string {
    const [name, domain] = this.email.split('@');
    return `${name.slice(0, 2)}****@${domain}`;
  }

  protected mismatch(): boolean {
    const { password, confirmation } = this.passwordForm.getRawValue();
    return this.passwordForm.controls.confirmation.touched && password !== confirmation;
  }

  protected sendCode(): void {
    if (this.emailForm.invalid) {
      this.emailForm.markAllAsTouched();
      return;
    }
    this.run(this.auth.forgotPassword(this.email), () => {
      this.code.set('');
      this.step.set('code');
    });
  }

  protected resendCode(): void {
    this.run(this.auth.forgotPassword(this.email), () => {
      this.code.set('');
      this.snackbar.show('Pedimos um novo código. O anterior deixou de valer.', 'info');
    });
  }

  protected verifyCode(): void {
    if (this.code().length !== 6) {
      this.notice.set('Informe os 6 dígitos do código.');
      return;
    }
    this.run(
      this.auth.verifyResetCode(this.email, this.code()),
      () => this.step.set('password'),
      () => this.code.set(''),
    );
  }

  protected resetPassword(): void {
    const { password, confirmation } = this.passwordForm.getRawValue();
    if (this.passwordForm.invalid || password !== confirmation) {
      this.passwordForm.markAllAsTouched();
      return;
    }
    this.run(
      this.auth.resetPassword(this.email, this.code(), password),
      () => {
        this.passwordForm.reset();
        this.code.set('');
        this.step.set('done');
      },
      (error) => {
        // O código venceu entre as etapas: volta para pedir outro.
        if (error.status === 400 && error.error?.detail) {
          this.code.set('');
          this.step.set('code');
        }
      },
    );
  }

  private run(
    call: Observable<void>,
    success: () => void,
    failure?: (error: HttpErrorResponse) => void,
  ): void {
    if (this.pending()) {
      return;
    }
    this.notice.set('');
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: success,
      error: (error: HttpErrorResponse) => {
        this.notice.set(errorMessage(error));
        failure?.(error);
      },
    });
  }
}

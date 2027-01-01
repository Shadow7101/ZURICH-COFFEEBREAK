import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { Auth, Profile } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { Snackbar } from '../../../Services/snackbar';
import { PageIcon } from '../page-icon';
import { birthDate } from '../birth-date';
import { CpfField } from '../cpf-field';
import { MaskedField } from '../orders/masked-field';
import { PhoneField } from '../phone-field';
import { FormSkeleton } from '../skeleton/skeleton';
import { SplitButton } from '../split-button/split-button';


type Field = 'firstName' | 'lastName' | 'mobilePhone' | 'position' | 'birthDate' | 'cpf';

/** Os próprios dados do usuário logado: não depende de permissão em Usuários. */
@Component({
  imports: [
    PageIcon,
    PhoneField,
    ReactiveFormsModule,
    SplitButton,
    FormSkeleton,
    CpfField,
    MaskedField,
  ],
  selector: 'app-profile',
  styleUrls: ['../content.css', '../form.css'],
  templateUrl: './profile.html',
})
export class ProfilePage {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly snackbar = inject(Snackbar);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly form = this.formBuilder.group({
    firstName: ['', [Validators.required, Validators.maxLength(80)]],
    lastName: ['', [Validators.required, Validators.maxLength(80)]],
    mobilePhone: [''],
    birthDate: ['', birthDate],
    cpf: [''],
    position: ['', [Validators.required, Validators.maxLength(80)]],
  });
  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version = '';

  constructor() {
    this.auth.profile().subscribe({
      next: (profile) => {
        this.fill(profile);
        this.ready.set(true);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected invalid(name: Field): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected submit(close = false): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.pending()) {
      return;
    }

    const value = this.form.getRawValue();
    const data = {
      ...value,
      mobilePhone: value.mobilePhone.trim() || null,
      birthDate: value.birthDate || null,
      cpf: value.cpf || null,
      version: this.version,
    };
    this.notice.set('');
    this.pending.set(true);
    this.auth
      .updateProfile(data)
      .pipe(finalize(() => this.pending.set(false)))
      .subscribe({
        next: () => {
          this.snackbar.show('Perfil salvo.');
          this.auth.reload(); // o nome e as iniciais do menu
          if (close) {
            this.back();
            return;
          }
          // Para salvar de novo é preciso a versão nova.
          this.auth.profile().subscribe({
            next: (profile) => this.fill(profile),
            error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
          });
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }

  protected back(): void {
    void this.router.navigateByUrl('/home');
  }

  private fill(profile: Profile): void {
    this.version = profile.version;
    this.form.patchValue({
      ...profile,
      mobilePhone: profile.mobilePhone ?? '',
      birthDate: profile.birthDate ?? '',
      cpf: profile.cpf ?? '',
    });
  }
}

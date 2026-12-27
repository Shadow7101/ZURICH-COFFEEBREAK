import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, Observable } from 'rxjs';
import { Access } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { PASSWORD_RULE, passwordPolicy } from '../../../Services/password-policy';
import { PROTECTED_USER_ID, Users } from '../../../Services/users';

type Field = 'firstName' | 'lastName' | 'email' | 'position' | 'password';

/** Cadastro e alteração. Os limites acompanham os do UserRequest da API. */
@Component({
  imports: [ReactiveFormsModule],
  selector: 'app-user-form',
  styleUrls: ['../content.css', './user-form.css'],
  templateUrl: './user-form.html',
})
export class UserForm implements OnInit {
  private readonly users = inject(Users);
  private readonly auth = inject(Auth);
  private readonly access = inject(Access);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Vazio para um cadastro novo. */
  readonly userId = input('');
  readonly saved = output<void>();
  readonly cancelled = output<void>();

  protected readonly rule = PASSWORD_RULE;
  protected readonly form = this.formBuilder.group({
    firstName: ['', [Validators.required, Validators.maxLength(80)]],
    lastName: ['', [Validators.required, Validators.maxLength(80)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(120)]],
    position: ['', [Validators.required, Validators.maxLength(80)]],
    password: ['', passwordPolicy],
    mustChangePassword: true,
    isAdmin: false,
  });

  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: string | undefined;

  /** A própria senha é trocada em "Trocar senha", que exige a atual. */
  protected readonly isSelf = computed(() => this.userId() === this.auth.user()?.id);
  /** Só um administrador marca outro, e o Admin do sistema não perde o perfil. */
  protected readonly canSetAdmin = computed(
    () => !!this.access.data()?.isAdministrator && this.userId() !== PROTECTED_USER_ID,
  );

  ngOnInit(): void {
    const id = this.userId();
    if (!id) {
      this.form.controls.password.addValidators(Validators.required);
      this.form.controls.password.updateValueAndValidity();
      this.ready.set(true);
      return;
    }

    this.users.get(id).subscribe({
      next: ({ version, ...user }) => {
        this.version = version;
        this.form.patchValue(user);
        this.ready.set(true);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected invalid(name: Field): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.pending()) {
      return;
    }

    const value = this.form.getRawValue();
    const data = { ...value, password: value.password || null, version: this.version };
    const id = this.userId();
    const call: Observable<unknown> = id ? this.users.update(id, data) : this.users.create(data);

    this.notice.set('');
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: () => {
        if (this.isSelf()) {
          this.auth.reload(); // o nome no cabeçalho pode ter mudado
        }
        this.saved.emit();
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }
}

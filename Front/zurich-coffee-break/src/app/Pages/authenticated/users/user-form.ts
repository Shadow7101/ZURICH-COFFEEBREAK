import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, concat, finalize, forkJoin, map, Observable, of, switchMap, toArray } from 'rxjs';
import { Access } from '../../../Services/access';
import { Auth } from '../../../Services/auth';
import { errorMessage } from '../../../Services/error-message';
import { PASSWORD_RULE, passwordPolicy } from '../../../Services/password-policy';
import { ADMINISTRATOR_ROLE_ID } from '../../../Services/roles';
import { Link, LinkOption, LINKS, UserLinks } from '../../../Services/user-links';
import { PROTECTED_USER_ID, UserDetail, Users } from '../../../Services/users';
import { Saved } from '../record-url';
import { SplitButton } from '../split-button/split-button';
import { FormSkeleton } from '../skeleton/skeleton';
import { PageIcon } from '../page-icon';
import { birthDate } from '../birth-date';
import { CpfField } from '../cpf-field';
import { MaskedField } from '../orders/masked-field';
import { PhoneField } from '../phone-field';
import { UserHistory } from './user-history';

const CREATE = 3;
const DELETE = 5;

interface Group {
  link: Link;
  options: LinkOption[];
}

type Field = 'firstName' | 'lastName' | 'email' | 'mobilePhone' | 'position' | 'birthDate' | 'cpf' | 'password';


/** Cadastro e alteração. Os limites acompanham os do UserRequest da API. */
@Component({
  imports: [
    PageIcon,
    PhoneField,
    ReactiveFormsModule,
    SplitButton,
    FormSkeleton,
    CpfField,
    MaskedField,
    UserHistory,
  ],
  selector: 'app-user-form',
  styleUrls: ['../content.css', '../form.css'],
  styles: `
    input[readonly] {
      color: var(--cor-texto-suave);
      cursor: default;
    }
    form[hidden] {
      display: none;
    }
    .abas {
      display: flex;
      flex-wrap: wrap;
      gap: 0.25rem;
      margin-bottom: 1rem;
      border-bottom: 1px solid var(--cor-borda);
    }
    .abas [role='tab'] {
      background: none;
      border: 0;
      border-bottom: 2px solid transparent;
      border-radius: 0;
    }
    .abas [role='tab'][aria-selected='true'] {
      font-weight: 600;
      border-bottom-color: var(--cor-primaria);
    }
  `,
  templateUrl: './user-form.html',
})
export class UserForm implements OnInit {
  private readonly users = inject(Users);
  private readonly links = inject(UserLinks);
  private readonly auth = inject(Auth);
  private readonly access = inject(Access);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  /** Vazio para um cadastro novo. */
  readonly userId = input('');
  /** Começou a gravar: avisos anteriores deixam de valer. */
  readonly saving = output<void>();
  /** `warning` fala dos vínculos recusados, ou vem vazio. */
  readonly saved = output<Saved & { warning: string }>();
  readonly cancelled = output<void>();

  protected readonly rule = PASSWORD_RULE;
  protected readonly tab = signal<'data' | 'history'>('data');
  protected readonly form = this.formBuilder.group({
    firstName: ['', [Validators.required, Validators.maxLength(80)]],
    lastName: ['', [Validators.required, Validators.maxLength(80)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(120)]],
    mobilePhone: [''],
    birthDate: ['', birthDate],
    cpf: [''],
    position: ['', [Validators.required, Validators.maxLength(80)]],
    password: ['', passwordPolicy],
    mustChangePassword: true,
    isAdmin: false,
  });

  protected readonly ready = signal(false);
  protected readonly pending = signal(false);
  protected readonly notice = signal('');
  private version: string | undefined;

  protected readonly groups = signal<Group[]>([]);
  /** Vínculos gravados e marcados na tela, como "chave:id". */
  private readonly linked = new Set<string>();
  private readonly checked = signal(new Set<string>());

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
    }

    forkJoin({
      user: id ? this.users.get(id) : of<UserDetail | null>(null),
      // Sem poder vincular não há o que oferecer; sem poder listar, ficam só os atuais.
      options: forkJoin(
        LINKS.map((link) =>
          this.allowed(link, CREATE)
            ? this.links.options(link).pipe(catchError(() => of<LinkOption[]>([])))
            : of<LinkOption[]>([]),
        ),
      ),
    }).subscribe({
      next: ({ user, options }) => {
        if (user) {
          this.version = user.version;
          this.form.patchValue({
            ...user,
            mobilePhone: user.mobilePhone ?? '',
            birthDate: user.birthDate ?? '',
            cpf: user.cpf ?? '',
          });
        }
        this.groups.set(
          LINKS.map((link, index) => {
            const current = user?.[link.key] ?? [];
            current.forEach((item) => this.linked.add(`${link.key}:${item.id}`));
            const missing = current.filter((c) => !options[index].some((o) => o.id === c.id));
            return {
              link,
              options: ([...options[index], ...missing] as LinkOption[]).filter(
                // Desabilitado não é oferecido; o já vinculado continua, para poder ser retirado.
                (o) =>
                  o.id !== ADMINISTRATOR_ROLE_ID &&
                  (o.isActive !== false || current.some((c) => c.id === o.id)),
              ),
            };
          }).filter((group) => group.options.length),
        );
        this.checked.set(new Set(this.linked));
        this.ready.set(true);
      },
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  protected isChecked(link: Link, id: string): boolean {
    return this.checked().has(`${link.key}:${id}`);
  }

  /** Vincular exige criar; desvincular exige excluir. */
  protected locked(link: Link, id: string): boolean {
    return !this.allowed(link, this.linked.has(`${link.key}:${id}`) ? DELETE : CREATE);
  }

  protected toggle(link: Link, id: string, checked: boolean): void {
    this.checked.update((current) => {
      const next = new Set(current);
      if (checked) {
        next.add(`${link.key}:${id}`);
      } else {
        next.delete(`${link.key}:${id}`);
      }
      return next;
    });
  }

  private allowed(link: Link, action: number): boolean {
    return !!this.access
      .data()
      ?.permissions.some((p) => p.url === link.url && p.securityActionId === action);
  }

  private linkCalls(userId: string): Observable<unknown>[] {
    return this.groups().flatMap(({ link, options }) =>
      options.flatMap(({ id }) => {
        const before = this.linked.has(`${link.key}:${id}`);
        const now = this.isChecked(link, id);
        if (before === now) {
          return [];
        }
        return [now ? this.links.add(link, userId, id) : this.links.remove(link, userId, id)];
      }),
    );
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
      birthDate: value.birthDate || null,
      cpf: value.cpf || null,
      password: value.password || null,
      version: this.version,
    };
    const id = this.userId();
    const save: Observable<string> = id
      ? this.users.update(id, data).pipe(map(() => id))
      : this.users.create(data).pipe(map((created) => created.id));

    this.notice.set('');
    this.saving.emit();
    this.pending.set(true);
    let savedId = id;
    save
      .pipe(
        switchMap((userId) => {
          savedId = userId;
          const calls = this.linkCalls(userId);
          if (!calls.length) {
            return of('');
          }
          // A conta já foi gravada: uma recusa aqui não pode reabrir o cadastro.
          return concat(...calls).pipe(
            toArray(),
            map(() => ''),
            catchError((error: HttpErrorResponse) =>
              of(`Os dados foram salvos, mas nem todos os vínculos: ${errorMessage(error)}`),
            ),
          );
        }),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: (warning) => {
          if (this.isSelf()) {
            this.auth.reload(); // o nome no cabeçalho pode ter mudado
            this.access.reload(); // e os vínculos mudam as permissões
          }
          this.saved.emit({ id: savedId, close, warning });
        },
        error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
      });
  }
}

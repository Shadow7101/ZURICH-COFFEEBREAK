import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { Access } from '../../../Services/access';
import { ADMINISTRATOR_ROLE_ID } from '../../../Services/roles';
import { PrivilegesPage } from './privileges';
import { Snackbar } from '../../../Services/snackbar';

const saved = (action: number, scopeId: number) => ({
  id: `p${action}`,
  resourceId: 'users',
  securityActionId: action,
  scopeId,
  version: 'AAAAAAAAB9E=',
});

describe('Permissões', () => {
  let fixture: ComponentFixture<PrivilegesPage>;
  let page: HTMLElement;
  let api: HttpTestingController;

  async function setup(actions = [1, 3, 4, 5]) {
    const access = {
      isAdministrator: true,
      menu: [],
      permissions: actions.map((securityActionId) => ({ url: '/privileges', securityActionId })),
    };
    await TestBed.configureTestingModule({
      imports: [PrivilegesPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Access, useValue: { data: signal(access), reload: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PrivilegesPage);
    page = fixture.nativeElement as HTMLElement;
    api = TestBed.inject(HttpTestingController);

    api
      .expectOne((r) => r.url === '/api/roles')
      .flush({
        items: [
          { id: ADMINISTRATOR_ROLE_ID, name: 'Administrador' },
          { id: 'vendas', name: 'Vendas' },
        ],
      });
    api
      .expectOne((r) => r.url === '/api/resources')
      .flush({
        items: [
          {
            id: 'users',
            name: 'Usuários',
            url: '/users',
            moduleId: 'adm',
            moduleName: 'Administração',
          },
          {
            id: 'countries',
            name: 'Países',
            url: '/countries',
            moduleId: 'loc',
            moduleName: 'Localidades',
          },
        ],
      });
    await fixture.whenStable();
  }

  afterEach(() => api.verify());

  const cell = (action: number) =>
    page.querySelector<HTMLSelectElement>(`[data-cell="/users|${action}"]`)!;

  async function set(field: HTMLSelectElement, value: string) {
    field.value = value;
    field.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  async function answerRole(privileges = [saved(1, 2), saved(2, 2)]) {
    api.expectOne('/api/roles/vendas').flush({ privileges });
    await fixture.whenStable();
  }

  async function openRole() {
    await set(page.querySelector<HTMLSelectElement>('.perfil select')!, 'vendas');
    await answerRole();
  }

  it('mostra o escopo gravado e não oferece o Administrador', async () => {
    await setup();
    await openRole();

    expect(page.querySelector('.perfil')!.textContent).not.toContain('Administrador');
    expect(cell(1).value).toBe('2');
    expect(cell(3).value).toBe('0');
  });

  it('salva concedendo, alterando e retirando', async () => {
    await setup();
    await openRole();

    await set(cell(3), '4');
    await set(cell(1), '3');
    await set(cell(2), '0');
    expect(page.textContent).toContain('3 alteração(ões)');
    page.querySelector<HTMLButtonElement>('.principal')!.click();

    const create = api.expectOne('/api/privileges');
    expect(create.request.body).toEqual({
      roleId: 'vendas',
      resourceId: 'users',
      securityActionId: 3,
      scopeId: 4,
    });
    create.flush({ id: 'novo' });

    const update = api.expectOne('/api/privileges/p1');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body).toMatchObject({ scopeId: 3, version: 'AAAAAAAAB9E=' });
    update.flush(null);

    const remove = api.expectOne('/api/privileges/p2');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);
    await fixture.whenStable();
    await answerRole();

    expect(TestBed.inject(Snackbar).current()?.text).toContain('Permissões salvas');
  });

  it('para na primeira recusa e mostra o motivo', async () => {
    await setup();
    await openRole();
    await set(cell(3), '4');
    await set(cell(1), '3');
    page.querySelector<HTMLButtonElement>('.principal')!.click();

    api
      .expectOne('/api/privileges')
      .flush({ detail: 'Você não tem permissão.' }, { status: 403, statusText: 'x' });
    await fixture.whenStable();
    await answerRole();

    expect(page.querySelector('.aviso')!.textContent).toContain('não tem permissão');
  });

  it('filtra por módulo sem perder as alterações pendentes', async () => {
    await setup();
    await openRole();
    await set(cell(3), '4');
    const filter = page.querySelector<HTMLSelectElement>('.modulo select')!;
    const rows = () => page.querySelectorAll('tbody tr');

    await set(filter, 'loc');
    expect(rows().length).toBe(1);
    expect(rows()[0].textContent).toContain('Países');
    expect(page.textContent).toContain('1 alteração(ões)');

    await set(filter, '');
    expect(rows().length).toBe(2);
    expect(cell(3).value).toBe('4');
  });

  it('quem só consulta não altera', async () => {
    await setup([1]);
    await openRole();

    expect(cell(1).disabled).toBe(true);
    expect(page.querySelector('.principal')).toBeNull();
  });
});

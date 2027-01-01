import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { UserHistory } from './user-history';

describe('Histórico de alterações do usuário', () => {
  const data = (position: string, lastName = 'Silva') => ({
    firstName: 'João',
    lastName,
    position,
    cpf: '52998224725',
    birthDate: '1990-05-20',
    mobilePhone: null,
  });

  async function render(entries: object[]) {
    await TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(UserHistory);
    fixture.componentRef.setInput('userId', 'u1');
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne('/api/users/u1/history').flush(entries);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const rows = () => [...element.querySelectorAll('.comparar tbody tr')];
    const changed = () =>
      rows()
        .filter((row) => row.classList.contains('alterado'))
        .map((row) => row.querySelector('th')!.textContent!.replace('alterado', '').trim());
    return { fixture, element, changed };
  }

  const entry = (version: number, before: object, after: object, fields: string[]) => ({
    version,
    changedAt: '2027-01-01T12:00:00Z',
    changedByName: 'Admin',
    previousData: before,
    newData: after,
    changedFields: fields,
  });

  it('compara duas versões quaisquer, destacando o que mudou', async () => {
    const { fixture, element, changed } = await render([
      entry(3, data('Supervisor'), data('Supervisor', 'Santos'), ['lastName']),
      entry(2, data('Analista'), data('Supervisor'), ['position']),
    ]);

    expect([...element.querySelectorAll('li h3')].map((h) => h.textContent!.trim())).toEqual([
      'Versão 3',
      'Versão 2',
    ]);
    expect(changed()).toEqual(['Sobrenome']);
    expect(element.textContent).toContain('529.982.247-25');
    expect(element.textContent).toContain('20/05/1990');

    const select = element.querySelector<HTMLSelectElement>('select.de')!;
    select.value = '1';
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(changed()).toEqual(['Sobrenome', 'Cargo']);
  });

  it('avisa quando não há alterações', async () => {
    const { element } = await render([]);

    expect(element.textContent).toContain('Nenhuma alteração registrada');
  });
});

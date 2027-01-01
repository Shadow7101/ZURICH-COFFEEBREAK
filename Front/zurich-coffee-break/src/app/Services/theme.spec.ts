import { TestBed } from '@angular/core/testing';
import { Theme } from './theme';

describe('tema', () => {
  const scheme = () => document.documentElement.style.colorScheme;

  beforeEach(() => {
    localStorage.clear();
    document.documentElement.style.colorScheme = '';
    TestBed.resetTestingModule();
  });

  it('segue o sistema até o usuário escolher, e guarda a escolha', () => {
    const theme = TestBed.inject(Theme);
    expect(scheme()).toBe('');

    const before = theme.current();
    theme.toggle();

    expect(theme.current()).not.toBe(before);
    expect(scheme()).toBe(theme.current());
    expect(localStorage.getItem('theme')).toBe(theme.current());
  });

  it('aplica a escolha guardada', () => {
    localStorage.setItem('theme', 'dark');

    expect(TestBed.inject(Theme).current()).toBe('dark');
    expect(scheme()).toBe('dark');
  });
});

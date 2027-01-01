import { pageSizeFor, rememberPageSize } from './page-size';

describe('preferência de registros por página', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  it('guarda um tamanho para cada tela', () => {
    rememberPageSize('/users', 10);
    rememberPageSize('/products', 50);

    expect(pageSizeFor('/users')).toBe(10);
    expect(pageSizeFor('/products')).toBe(50);
    expect(pageSizeFor('/orders')).toBe(20);
  });

  it('ignora um valor guardado que não está entre as opções', () => {
    localStorage.setItem('pageSize:/users', '5000');

    expect(pageSizeFor('/users')).toBe(20);
  });
});

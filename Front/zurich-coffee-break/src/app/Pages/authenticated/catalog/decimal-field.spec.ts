import { maskDecimal, parseDecimal } from './decimal-field';

describe('valor com vírgula decimal', () => {
  it('troca o ponto por vírgula e aceita uma só', () => {
    expect(maskDecimal('12.')).toBe('12,');
    expect(maskDecimal('12.5')).toBe('12,5');
    expect(maskDecimal('12,5.')).toBe('12,5');
    expect(maskDecimal('R$ 1.234,56')).toBe('1234,56');
  });

  it('converte para o número da API', () => {
    expect(parseDecimal('12,50')).toBe(12.5);
    expect(parseDecimal('12,')).toBe(12);
    expect(parseDecimal(',5')).toBe(0.5);
  });

  it('recusa em vez de arredondar ou gravar vazio', () => {
    expect(parseDecimal(',')).toBeNull();
    expect(parseDecimal('1,234')).toBeNull();
    expect(parseDecimal('')).toBeNull();
  });
});

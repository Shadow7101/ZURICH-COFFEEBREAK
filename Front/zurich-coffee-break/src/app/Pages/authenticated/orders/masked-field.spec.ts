import { applyMask, parseMask } from './masked-field';

describe('máscara de data e hora', () => {
  it('coloca os separadores à medida que se digita', () => {
    expect(applyMask('date', '2601')).toBe('26/01');
    expect(applyMask('date', '26012027')).toBe('26/01/2027');
    expect(applyMask('time', 'a1030')).toBe('10:30');
  });

  it('converte para o formato da API', () => {
    expect(parseMask('date', '26/01/2027')).toBe('2027-01-26');
    expect(parseMask('time', '23:59')).toBe('23:59');
  });

  it('recusa valor incompleto ou inexistente', () => {
    expect(parseMask('date', '26/01')).toBe('');
    expect(parseMask('date', '31/02/2027')).toBe('');
    expect(parseMask('time', '24:00')).toBe('');
  });
});

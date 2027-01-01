import { TestBed } from '@angular/core/testing';
import { ItemDialog } from './item-dialog';

describe('Imagem no modal do item', () => {
  it('mostra a imagem do produto escolhido', async () => {
    const fixture = TestBed.createComponent(ItemDialog);
    fixture.componentRef.setInput('products', [
      { id: 'p1', name: 'Pão de queijo', imageVersion: '2027-01-01T10:00:00Z' },
      { id: 'p2', name: 'Suco' },
    ]);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const choose = (id: string) => {
      const select = element.querySelector('select')!;
      select.value = id;
      select.dispatchEvent(new Event('change'));
      fixture.detectChanges();
    };
    expect(element.querySelector('figure')!.textContent).toContain('Escolha um produto');

    choose('p1');
    const image = element.querySelector('img')!;
    expect(image.getAttribute('src')).toBe(
      '/api/orders/options/products/p1/image?v=2027-01-01T10%3A00%3A00Z',
    );
    expect(image.getAttribute('alt')).toBe('Imagem de Pão de queijo');

    choose('p2');
    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('figure')!.textContent).toContain('Sem imagem');
  });
});

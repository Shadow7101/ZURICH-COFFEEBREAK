import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SplitButton } from './split-button';

@Component({
  imports: [SplitButton],
  template: `
    <form (submit)="$event.preventDefault(); calls.push('salvar')">
      <app-split-button
        label="Salvar"
        secondaryLabel="Salvar e fechar"
        (secondary)="calls.push('fechar')"
      />
    </form>
    <p>fora</p>
  `,
})
class Host {
  readonly calls: string[] = [];
}

describe('botão dividido', () => {
  it('salva pela ação principal e oferece a secundária no menu', async () => {
    const fixture = TestBed.createComponent(Host);
    const page = fixture.nativeElement as HTMLElement;
    const click = async (selector: string) => {
      page.querySelector<HTMLElement>(selector)!.click();
      await fixture.whenStable();
    };
    await fixture.whenStable();
    expect(page.querySelector('.menu')).toBeNull();

    await click('.acao');
    await click('.seta');
    await click('.menu button');
    expect(fixture.componentInstance.calls).toEqual(['salvar', 'fechar']);
    expect(page.querySelector('.menu')).toBeNull();

    await click('.seta');
    await click('p');
    expect(page.querySelector('.menu')).toBeNull();
  });
});

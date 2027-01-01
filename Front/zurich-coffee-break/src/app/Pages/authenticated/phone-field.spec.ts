import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { PhoneField } from './phone-field';

@Component({
  imports: [PhoneField, ReactiveFormsModule],
  template: '<app-phone-field inputId="celular" [formControl]="control" />',
})
class Host {
  readonly control = new FormControl('', { nonNullable: true });
}

describe('campo de celular', () => {
  async function render(value: string) {
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.control.setValue(value);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 50));
    fixture.detectChanges();
    const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>('#celular')!;
    const type = (text: string) => {
      input.value = text;
      input.dispatchEvent(new Event('input'));
    };
    return { control: fixture.componentInstance.control, input, type };
  }

  it('mostra o número sem o código do país, que fica ao lado', async () => {
    const { input, control } = await render('+351 912 345 678');

    expect(input.value.replace(/\D/g, '')).toBe('912345678');
    expect(control.value).toBe('+351 912 345 678'); // abrir não muda o que está gravado
  });

  it('devolve o número digitado com o código do Brasil', async () => {
    const { control, type } = await render('');

    type('11912345678');
    expect(control.value.replace(/\D/g, '')).toBe('5511912345678');
    expect(control.value.startsWith('+55 ')).toBe(true);
    expect(control.valid).toBe(true);

    type('12');
    expect(control.valid).toBe(false);

    type('');
    expect(control.value).toBe('');
    expect(control.valid).toBe(true);
  });
});

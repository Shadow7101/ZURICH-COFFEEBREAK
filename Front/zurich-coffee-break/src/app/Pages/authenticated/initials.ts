import { Pipe, PipeTransform } from '@angular/core';

/** Iniciais do primeiro e do último nome, para o círculo ao lado de uma pessoa. */
@Pipe({ name: 'initials' })
export class Initials implements PipeTransform {
  transform(name: string): string {
    const words = name.trim().split(/\s+/);
    const last = words.length > 1 ? words[words.length - 1] : '';
    return (words[0].charAt(0) + last.charAt(0)).toUpperCase();
  }
}

import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { finalize, from, Observable, switchMap } from 'rxjs';
import { Access } from '../../../Services/access';
import { errorMessage } from '../../../Services/error-message';
import { Snackbar } from '../../../Services/snackbar';
import { ConfirmDialog } from '../confirm-dialog/confirm-dialog';

/** Os mesmos limites da API. */
const TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const MAX_BYTES = 2 * 1024 * 1024;
/** Maior lado guardado: sobra para a tela e deixa o arquivo pequeno. */
const MAX_SIDE = 800;
const UPDATE = 4;

/**
 * Reduz e regrava a imagem no navegador, o que também descarta os metadados da foto (EXIF). Sem
 * suporte, ou com um arquivo que não abre, segue o original: quem confere é a API.
 */
async function shrink(file: File): Promise<Blob> {
  if (typeof createImageBitmap !== 'function') {
    return file;
  }
  try {
    const bitmap = await createImageBitmap(file);
    const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height));
    const canvas = document.createElement('canvas');
    canvas.width = Math.max(1, Math.round(bitmap.width * scale));
    canvas.height = Math.max(1, Math.round(bitmap.height * scale));
    canvas.getContext('2d')!.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    bitmap.close();
    const blob = await new Promise<Blob | null>((done) => canvas.toBlob(done, 'image/webp', 0.85));
    return blob ?? file;
  } catch {
    return file;
  }
}

/** Imagem do produto na alteração: grava na hora, sem depender do Salvar do formulário. */
@Component({
  imports: [ConfirmDialog],
  selector: 'app-product-image',
  styleUrl: '../form.css',
  styles: `
    :host {
      display: grid;
      align-content: start;
      gap: 0.75rem;
      padding: 1.5rem;
      background: var(--cor-cartao);
      border: 1px solid var(--cor-borda);
      border-radius: var(--raio-controle);
    }
    h2 {
      margin: 0;
      font-size: 1rem;
    }
    .quadro {
      display: grid;
      place-items: center;
      aspect-ratio: 1;
      overflow: hidden;
      border: 1px dashed var(--cor-borda-campo);
      border-radius: var(--raio-controle);
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: contain;
    }
    p,
    small {
      margin: 0;
      color: var(--cor-texto-suave);
    }
    .aviso {
      color: var(--cor-erro);
    }
  `,
  template: `
    <h2>Imagem do produto</h2>
    <div class="quadro">
      @if (source(); as url) {
        <img [src]="url" [alt]="'Imagem de ' + name()" />
      } @else {
        <p>Sem imagem</p>
      }
    </div>

    <p class="aviso" role="alert">{{ notice() }}</p>

    @if (canChange()) {
      <div class="botoes">
        <input
          #file
          type="file"
          hidden
          [accept]="accept"
          (change)="upload(file.files?.[0]); file.value = ''"
        />
        <button type="button" class="enviar-imagem" [disabled]="pending()" (click)="file.click()">
          {{ pending() ? 'Enviando…' : current() ? 'Trocar imagem' : 'Enviar imagem' }}
        </button>
        @if (current()) {
          <button
            type="button"
            class="remover-imagem"
            [disabled]="pending()"
            (click)="confirming.set(true)"
          >
            Remover
          </button>
        }
      </div>
      <small>JPEG, PNG ou WebP. A imagem é gravada assim que é escolhida.</small>
    }

    @if (confirming()) {
      <app-confirm-dialog
        heading="Remover imagem"
        [message]="'Remover a imagem de ' + name() + '?'"
        action="Remover"
        [danger]="true"
        (confirmed)="remove()"
        (cancelled)="confirming.set(false)"
      />
    }
  `,
})
export class ProductImage {
  private readonly http = inject(HttpClient);
  private readonly access = inject(Access);
  private readonly snackbar = inject(Snackbar);

  readonly productId = input.required<string>();
  readonly name = input('');
  /** Marca da última gravação; vazia quando o produto não tem imagem. */
  readonly version = input<string | null | undefined>(null);

  protected readonly accept = TYPES.join(',');
  /** Depois de enviar ou remover, vale o que foi feito aqui, sem reler o produto. */
  protected readonly current = linkedSignal(() => this.version() ?? null);
  protected readonly pending = signal(false);
  protected readonly confirming = signal(false);
  protected readonly notice = signal('');
  protected readonly source = computed(() => {
    const version = this.current();
    return version ? `${this.url()}?v=${encodeURIComponent(version)}` : null;
  });
  // Só decide o que aparece: a API confere cada chamada.
  protected readonly canChange = computed(
    () =>
      !!this.access
        .data()
        ?.permissions.some((p) => p.url === '/products' && p.securityActionId === UPDATE),
  );

  protected upload(file: File | undefined): void {
    if (!file || this.pending()) {
      return;
    }
    if (!TYPES.includes(file.type)) {
      this.notice.set('Envie uma imagem JPEG, PNG ou WebP.');
      return;
    }
    const call = from(shrink(file)).pipe(
      switchMap((image) => {
        if (image.size > MAX_BYTES) {
          throw new HttpErrorResponse({
            status: 400,
            error: { detail: 'A imagem deve ter no máximo 2 MB.' },
          });
        }
        const data = new FormData();
        data.append('file', image, file.name);
        return this.http.put<void>(this.url(), data);
      }),
    );
    this.run(call, () => {
      this.current.set(new Date().toISOString());
      this.snackbar.show('Imagem gravada.');
    });
  }

  protected remove(): void {
    this.confirming.set(false);
    this.run(this.http.delete<void>(this.url()), () => {
      this.current.set(null);
      this.snackbar.show('Imagem removida.');
    });
  }

  private run(call: Observable<void>, done: () => void): void {
    this.notice.set('');
    this.pending.set(true);
    call.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: done,
      error: (error: HttpErrorResponse) => this.notice.set(errorMessage(error)),
    });
  }

  private url(): string {
    return `/api/products/${this.productId()}/image`;
  }
}

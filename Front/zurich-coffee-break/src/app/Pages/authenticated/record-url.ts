import { DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, UrlMatcher } from '@angular/router';

/*
 * Telas de listagem e formulário no mesmo componente: `/x` é a listagem, `/x/new` o cadastro novo e
 * `/x/:id` um registro.
 */

/** O que um formulário avisa depois de gravar. */
export interface Saved<T = string> {
  id: T;
  /** Voltar à listagem; sem isso, o registro continua aberto. */
  close: boolean;
}

/**
 * Os três endereços numa rota só, para o Angular reaproveitar a listagem (com página, busca e
 * filtros) ao abrir e fechar um registro.
 */
export function listMatcher(path: string): UrlMatcher {
  return ([first, id, ...rest]) => {
    if (first?.path !== path || rest.length) {
      return null;
    }
    return id ? { consumed: [first, id], posParams: { id } } : { consumed: [first] };
  };
}

/** Liga a tela ao endereço. Chame na criação do componente. */
export function recordUrl() {
  const router = inject(Router);
  const route = inject(ActivatedRoute);
  const destroyRef = inject(DestroyRef);

  return {
    /**
     * Avisa o que mostrar, também no Voltar e no Avançar do navegador: `null` é a listagem, vazio é
     * um cadastro novo.
     */
    watch(show: (id: string | null) => void): void {
      route.paramMap.pipe(takeUntilDestroyed(destroyRef)).subscribe((params) => {
        const id = params.get('id');
        show(id === 'new' ? '' : id);
      });
    },

    /** `list` é o endereço da listagem; sem `id`, abre um cadastro novo. */
    open(list: string, id: string | number, replaceUrl = false): void {
      void router.navigate([list, id || 'new'], { replaceUrl });
    },

    /**
     * Volta à listagem. Ao sair de um cadastro novo, use `replaceUrl`: o formulário em branco não
     * fica no histórico, onde o Voltar levaria a cadastrar de novo.
     */
    close(list: string, replaceUrl: boolean): void {
      void router.navigate([list], { replaceUrl });
    },
  };
}

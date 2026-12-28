import { HttpErrorResponse } from '@angular/common/http';

/** Texto para o usuário a partir de um erro da API. */
export function errorMessage(error: HttpErrorResponse): string {
  if (error.status === 429) {
    return 'Muitas tentativas. Aguarde alguns minutos e tente novamente.';
  }
  if (error.status === 0 || error.status >= 500) {
    return 'Não foi possível falar com o servidor. Tente novamente.';
  }
  // Validação dos campos: a API devolve as mensagens por campo.
  if (error.status === 400 && error.error?.errors) {
    return Object.values<string[]>(error.error.errors).flat().join(' ');
  }
  // Recusas de segurança trazem "code"; as demais trazem a mensagem da regra em "detail".
  if (!error.error?.code && error.error?.detail) {
    return error.error.detail;
  }
  return 'Não foi possível concluir. Recarregue a página e tente novamente.';
}

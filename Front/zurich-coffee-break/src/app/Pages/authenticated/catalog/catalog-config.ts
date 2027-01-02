/** Descrição dos cadastros de tela única (Coffee Break e feriados), configurada por recurso. */

export interface Option {
  isActive?: boolean;
  id: string | number;
  name: string;
}

export interface Column {
  key: string;
  label: string;
  format?: 'money' | 'active' | 'date' | 'yesNo';
  /** A API só ordena pelos campos do item. */
  sortable?: boolean;
}

export interface Field {
  key: string;
  label: string;
  type: 'text' | 'textarea' | 'email' | 'number' | 'decimal' | 'select' | 'checkbox' | 'date';
  required?: boolean;
  maxLength?: number;
  min?: number;
  max?: number;
  step?: number;
  /** Endereço que devolve a lista, ou a lista pronta. */
  options?: string | Option[];
  /** Valor de um cadastro novo. */
  initial?: string | number | boolean;
  /** Não muda depois do cadastro. */
  fixed?: boolean;
  /** O usuário de fornecedor vê, mas não altera. */
  lockedForSupplier?: boolean;
}

export interface Filter {
  param: string;
  label: string;
  options: string;
}

export interface CatalogConfig {
  /** A alteração mostra a imagem do registro, com envio e remoção (só produtos). */
  image?: boolean;
  /** Url do recurso; a API é `/api` + url. */
  url: string;
  title: string;
  newLabel: string;
  columns: Column[];
  fields: Field[];
  filters?: Filter[];
  /** Ordenação inicial; o padrão é o nome. */
  sort?: string;
  /** A tela do fornecedor tem também as unidades atendidas e os usuários. */
  supplierLinks?: boolean;
  /** A listagem habilita e desabilita o registro, sem abrir a edição. */
  toggleActive?: boolean;
  /** O usuário de fornecedor não grava nem exclui, qualquer que seja o privilégio. */
  internalOnly?: boolean;
}

const active: Field = { key: 'isActive', label: 'Ativo', type: 'checkbox', initial: true };
const status: Column = { key: 'isActive', label: 'Situação', format: 'active' };

const named = (url: string, title: string, newLabel: string): CatalogConfig => ({
  url,
  internalOnly: true,
  toggleActive: true,
  title,
  newLabel,
  columns: [
    { key: 'name', label: 'Nome', sortable: true },
    { key: 'description', label: 'Descrição' },
    status,
  ],
  fields: [
    { key: 'name', label: 'Nome', type: 'text', required: true, maxLength: 80 },
    { key: 'description', label: 'Descrição', type: 'text', maxLength: 255 },
    active,
  ],
});

export const BRANDS = named('/brands', 'Marcas', 'Nova marca');
export const CATEGORIES = named('/categories', 'Categorias', 'Nova categoria');

export const HOLIDAYS: CatalogConfig = {
  url: '/holidays',
  toggleActive: true,
  title: 'Feriados',
  newLabel: 'Novo feriado',
  sort: 'date',
  columns: [
    { key: 'date', label: 'Data', format: 'date', sortable: true },
    { key: 'name', label: 'Nome', sortable: true },
    status,
  ],
  fields: [
    { key: 'date', label: 'Data', type: 'date', required: true },
    { key: 'name', label: 'Nome', type: 'text', required: true, maxLength: 80 },
    active,
  ],
};

export const SUPPLIERS: CatalogConfig = {
  url: '/suppliers',
  internalOnly: true,
  title: 'Fornecedores',
  newLabel: 'Novo fornecedor',
  columns: [
    { key: 'name', label: 'Nome', sortable: true },
    { key: 'cnpj', label: 'CNPJ', sortable: true },
    { key: 'email', label: 'E-mail', sortable: true },
    status,
  ],
  fields: [
    { key: 'name', label: 'Nome fantasia', type: 'text', required: true, maxLength: 150 },
    { key: 'legalName', label: 'Razão social', type: 'text', required: true, maxLength: 200 },
    { key: 'cnpj', label: 'CNPJ', type: 'text', required: true, maxLength: 20 },
    { key: 'email', label: 'E-mail', type: 'email', required: true, maxLength: 254 },
    { key: 'phone', label: 'Telefone', type: 'text', maxLength: 20 },
    { key: 'description', label: 'Descrição', type: 'textarea', maxLength: 2000 },
    active,
  ],
  supplierLinks: true,
  toggleActive: true,
};

export const EVENT_LOCATIONS: CatalogConfig = {
  url: '/event-locations',
  toggleActive: true,
  title: 'Locais de evento',
  newLabel: 'Novo local',
  filters: [{ param: 'unitId', label: 'Unidade', options: '/api/orders/options/units' }],
  columns: [
    { key: 'name', label: 'Nome', sortable: true },
    { key: 'unitName', label: 'Unidade', sortable: true },
    { key: 'city', label: 'Cidade', sortable: true },
    { key: 'stateCode', label: 'UF' },
    { key: 'maxPeople', label: 'Capacidade', sortable: true },
    status,
  ],
  fields: [
    {
      key: 'unitId',
      label: 'Unidade',
      type: 'select',
      required: true,
      options: '/api/orders/options/units',
    },
    { key: 'name', label: 'Nome', type: 'text', required: true, maxLength: 150 },
    { key: 'location', label: 'Logradouro', type: 'text', required: true, maxLength: 200 },
    { key: 'number', label: 'Número', type: 'text', required: true, maxLength: 20 },
    { key: 'complement', label: 'Complemento', type: 'text', maxLength: 200 },
    { key: 'city', label: 'Cidade', type: 'text', required: true, maxLength: 80 },
    {
      key: 'stateId',
      label: 'Estado',
      type: 'select',
      required: true,
      options: '/api/lookups/states',
    },
    {
      key: 'maxPeople',
      label: 'Capacidade (pessoas)',
      type: 'number',
      required: true,
      min: 1,
      max: 100000,
    },
    active,
  ],
};

export const PRODUCTS: CatalogConfig = {
  url: '/products',
  title: 'Produtos',
  image: true,
  toggleActive: true,
  newLabel: 'Novo produto',
  filters: [
    { param: 'supplierId', label: 'Fornecedor', options: '/api/products/options/suppliers' },
    { param: 'categoryId', label: 'Categoria', options: '/api/products/options/categories' },
    { param: 'brandId', label: 'Marca', options: '/api/products/options/brands' },
  ],
  columns: [
    { key: 'name', label: 'Nome', sortable: true },
    { key: 'supplierName', label: 'Fornecedor', sortable: true },
    { key: 'categoryName', label: 'Categoria', sortable: true },
    { key: 'brandName', label: 'Marca', sortable: true },
    { key: 'unitPrice', label: 'Preço', format: 'money', sortable: true },
    { key: 'quantityPerPerson', label: 'Limite por pessoa', sortable: true },
    { key: 'hasImage', label: 'Foto', format: 'yesNo', sortable: true },
    status,
  ],
  fields: [
    {
      key: 'supplierId',
      label: 'Fornecedor',
      type: 'select',
      required: true,
      fixed: true,
      options: '/api/products/options/suppliers',
    },
    { key: 'name', label: 'Nome', type: 'text', required: true, maxLength: 150 },
    { key: 'brandId', label: 'Marca', type: 'select', required: true, options: '/api/products/options/brands' },
    {
      key: 'categoryId',
      label: 'Categoria',
      type: 'select',
      required: true,
      options: '/api/products/options/categories',
    },
    { key: 'unitPrice', label: 'Preço (R$)', type: 'decimal', required: true, min: 0 },
    {
      key: 'unitOfMeasure',
      label: 'Unidade de medida',
      type: 'select',
      required: true,
      initial: 1,
      options: [
        { id: 1, name: 'Unidade' },
        { id: 2, name: 'Pacote' },
        { id: 3, name: 'Bandeja' },
        { id: 4, name: 'Litro' },
      ],
    },
    {
      key: 'quantityPerPerson',
      label: 'Limite por participante',
      type: 'number',
      required: true,
      initial: 1,
      min: 1,
      max: 1000,
      lockedForSupplier: true,
    },
    { key: 'description', label: 'Descrição', type: 'textarea', maxLength: 2000 },
    active,
  ],
};

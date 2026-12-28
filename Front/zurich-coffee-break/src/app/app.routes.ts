import { Routes } from '@angular/router';
import {
  BRANDS,
  CATEGORIES,
  EVENT_LOCATIONS,
  HOLIDAYS,
  PRODUCTS,
  SUPPLIERS,
} from './Pages/authenticated/catalog/catalog-config';
import { authGuard, guestGuard, internalGuard, resourceGuard } from './Services/guards';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Login',
    canActivate: [guestGuard],
    loadComponent: () => import('./Pages/no-authenticated/login/login').then((m) => m.Login),
  },
  {
    path: 'remember',
    title: 'Recuperar senha',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./Pages/no-authenticated/remember/remember').then((m) => m.Remember),
  },
  {
    path: 'about',
    title: 'Sobre',
    loadComponent: () => import('./Pages/no-authenticated/about/about').then((m) => m.About),
  },
  {
    path: 'change-password',
    title: 'Trocar senha',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./Pages/authenticated/change-password/change-password').then((m) => m.ChangePassword),
  },
  // Área interna.
  {
    path: '',
    canActivate: [internalGuard],
    loadComponent: () => import('./Pages/authenticated/shell/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'home' },
      {
        path: 'home',
        title: 'Início',
        loadComponent: () => import('./Pages/authenticated/home/home').then((m) => m.Home),
      },
      {
        path: 'users',
        title: 'Usuários',
        canActivate: [resourceGuard],
        loadComponent: () => import('./Pages/authenticated/users/users').then((m) => m.UsersPage),
      },
      {
        path: 'units',
        title: 'Unidades',
        canActivate: [resourceGuard],
        loadComponent: () => import('./Pages/authenticated/units/units').then((m) => m.UnitsPage),
      },
      {
        path: 'modules',
        title: 'Módulos',
        canActivate: [resourceGuard],
        loadComponent: () =>
          import('./Pages/authenticated/modules/modules').then((m) => m.ModulesPage),
      },
      {
        path: 'resources',
        title: 'Recursos',
        canActivate: [resourceGuard],
        loadComponent: () =>
          import('./Pages/authenticated/resources/resources').then((m) => m.ResourcesPage),
      },
      {
        path: 'roles',
        title: 'Perfis',
        canActivate: [resourceGuard],
        loadComponent: () => import('./Pages/authenticated/roles/roles').then((m) => m.RolesPage),
      },
      {
        path: 'privileges',
        title: 'Permissões',
        canActivate: [resourceGuard],
        loadComponent: () =>
          import('./Pages/authenticated/privileges/privileges').then((m) => m.PrivilegesPage),
      },
      {
        path: 'teams',
        title: 'Equipes',
        canActivate: [resourceGuard],
        loadComponent: () => import('./Pages/authenticated/teams/teams').then((m) => m.TeamsPage),
      },
      {
        path: 'countries',
        title: 'Países',
        canActivate: [resourceGuard],
        loadComponent: () =>
          import('./Pages/authenticated/countries/countries').then((m) => m.CountriesPage),
      },
      {
        path: 'states',
        title: 'Estados',
        canActivate: [resourceGuard],
        loadComponent: () =>
          import('./Pages/authenticated/states/states').then((m) => m.StatesPage),
      },
      {
        path: 'holidays',
        title: 'Feriados',
        canActivate: [resourceGuard],
        data: { config: HOLIDAYS },
        loadComponent: () =>
          import('./Pages/authenticated/catalog/catalog').then((m) => m.CatalogPage),
      },
      {
        path: 'brands',
        title: 'Marcas',
        canActivate: [resourceGuard],
        data: { config: BRANDS },
        loadComponent: () =>
          import('./Pages/authenticated/catalog/catalog').then((m) => m.CatalogPage),
      },
      {
        path: 'categories',
        title: 'Categorias',
        canActivate: [resourceGuard],
        data: { config: CATEGORIES },
        loadComponent: () =>
          import('./Pages/authenticated/catalog/catalog').then((m) => m.CatalogPage),
      },
      {
        path: 'suppliers',
        title: 'Fornecedores',
        canActivate: [resourceGuard],
        data: { config: SUPPLIERS },
        loadComponent: () =>
          import('./Pages/authenticated/catalog/catalog').then((m) => m.CatalogPage),
      },
      {
        path: 'event-locations',
        title: 'Locais de evento',
        canActivate: [resourceGuard],
        data: { config: EVENT_LOCATIONS },
        loadComponent: () =>
          import('./Pages/authenticated/catalog/catalog').then((m) => m.CatalogPage),
      },
      {
        path: 'products',
        title: 'Produtos',
        canActivate: [resourceGuard],
        data: { config: PRODUCTS },
        loadComponent: () =>
          import('./Pages/authenticated/catalog/catalog').then((m) => m.CatalogPage),
      },
      {
        path: 'orders',
        title: 'Pedidos',
        canActivate: [resourceGuard],
        loadComponent: () =>
          import('./Pages/authenticated/orders/orders').then((m) => m.OrdersPage),
      },
      {
        path: 'orders/:id',
        title: 'Pedidos',
        canActivate: [resourceGuard],
        loadComponent: () =>
          import('./Pages/authenticated/orders/orders').then((m) => m.OrdersPage),
      },
      // Telas dos recursos do menu que ainda não foram construídas.
      {
        path: '**',
        canActivate: [resourceGuard],
        runGuardsAndResolvers: 'always', // confere de novo ao trocar de um recurso para outro
        loadComponent: () =>
          import('./Pages/authenticated/unavailable/unavailable').then((m) => m.Unavailable),
      },
    ],
  },
];

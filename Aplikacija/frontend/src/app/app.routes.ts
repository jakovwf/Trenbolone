import { Routes } from '@angular/router';
import { roleGuard } from './core/auth/role-guard';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./core/layout/public-layout/public-layout').then(m => m.PublicLayout),
    children: [
      { path: '', title: 'Početna', loadComponent: () => import('./features/public/home/home').then(m => m.Home) },
      { path: 'trainers', title: 'Treneri', loadComponent: () => import('./features/public/trainers/trainers-page/trainers-page').then(m => m.TrainersPage) },
      { path: 'trainers/:username', title: 'Profil trenera', loadComponent: () => import('./features/public/trainers/trainer-profile-page/trainer-profile-page').then(m => m.TrainerProfilePage) },
      { path: 'shop', title: 'Web prodavnica', loadComponent: () => import('./features/shop/shop').then(m => m.Shop) },
      { path: 'shop/memberships', title: 'Članarine', loadComponent: () => import('./features/shop/shop').then(m => m.Shop) },
      { path: 'shop/clanarine', redirectTo: 'shop/memberships' },
      { path: 'shop/:slug', title: 'Proizvod', loadComponent: () => import('./features/shop/product-page/product-page').then(m => m.ProductPage) },
      { path: 'cart', title: 'Korpa', loadComponent: () => import('./features/cart/cart-page/cart-page').then(m => m.CartPage) },
      { path: 'cart/delivery', title: 'Dostava', canActivate: [roleGuard], loadComponent: () => import('./features/cart/cart-delivery-page/cart-delivery-page').then(m => m.CartDeliveryPage) },
      { path: 'cart/confirmation', title: 'Potvrda porudžbine', canActivate: [roleGuard], loadComponent: () => import('./features/cart/cart-confirmation-page/cart-confirmation-page').then(m => m.CartConfirmationPage) },
    ],
  },
  {
    path: 'auth',
    canActivate: [roleGuard],
    data: { isGuest: true },
    children: [
      { path: 'login', title: 'Prijava', loadComponent: () => import('./features/auth/login/login').then(m => m.Login) },
      { path: 'register', title: 'Registracija', loadComponent: () => import('./features/auth/register/register').then(m => m.Register) },
    ],
  },
  {
    path: 'app',
    loadComponent: () => import('./core/layout/dashboard-layout/dashboard-layout').then(m => m.DashboardLayout),
    canActivate: [roleGuard], data: { roles: ['Korisnik'] },
    children: [
      { path: 'dashboard', title: 'Početna', loadComponent: () => import('./features/user/dashboard/dashboard').then(m => m.UserDashboard) },
      { path: 'account', title: 'Nalog', loadComponent: () => import('./features/profile/profile-page/profile-page').then(m => m.ProfilePage) },
      { path: 'trainings', title: 'Moji treninzi', loadComponent: () => import('./features/user/trainings-page/trainings-page').then(m => m.TrainingsPage) },
      { path: 'orders', title: 'Moje porudžbine', loadComponent: () => import('./features/user/orders-page/orders-page').then(m => m.OrdersPage) },
    ],
  },
  {
    path: 'admin',
    loadComponent: () => import('./core/layout/dashboard-layout/dashboard-layout').then(m => m.DashboardLayout),
    canActivate: [roleGuard], data: { roles: ['Admin'] },
    children: [
      { path: 'dashboard', title: 'Administracija', loadComponent: () => import('./features/admin/dashboard/dashboard').then(m => m.AdminDashboard) },
      { path: 'account', title: 'Nalog', loadComponent: () => import('./features/profile/profile-page/profile-page').then(m => m.ProfilePage) },
      { path: 'scan', title: 'Skeniranje QR koda', loadComponent: () => import('./features/gym/scan-page/scan').then(m => m.Scan) },
      { path: 'statistic', title: 'Statistika', loadComponent: () => import('./features/gym/stats-page/stats-page').then(m => m.StatsPage) },
      { path: 'faults', title: 'Kvarovi', loadComponent: () => import('./features/faults/faults-page/faults-page').then(m => m.FaultsPage) },
      { path: 'orders', title: 'Porudžbine', loadComponent: () => import('./features/orders/manage-orders-page/orders-page').then(m => m.OrdersPage) },
      { path: 'products', title: 'Proizvodi', loadComponent: () => import('./features/admin/products-page/products-page').then(m => m.AdminProductsPage) },
      { path: 'memberships', title: 'Članarine', loadComponent: () => import('./features/admin/memberships-page/memberships-page').then(m => m.AdminMembershipsPage) },
      { path: 'gym-settings', title: 'Teretana', loadComponent: () => import('./features/admin/gym-settings-page/gym-settings-page').then(m => m.GymSettingsPage) },
      { path: 'trainer-requests', title: 'Zahtevi trenera', loadComponent: () => import('./features/admin/trainer-requests-page/trainer-requests-page').then(m => m.AdminTrainerRequestsPage) },
      { path: 'workers', title: 'Radnici', loadComponent: () => import('./features/admin/workers-page/workers-page').then(m => m.WorkersPage) },
    ],
  },
  {
    path: 'trainer',
    loadComponent: () => import('./core/layout/dashboard-layout/dashboard-layout').then(m => m.DashboardLayout),
    canActivate: [roleGuard], data: { roles: ['Trener'] },
    children: [
      { path: 'dashboard', title: 'Početna', loadComponent: () => import('./features/trainer/dashboard/dashboard').then(m => m.TrainerDashboard) },
      { path: 'account', title: 'Nalog', loadComponent: () => import('./features/profile/profile-page/profile-page').then(m => m.ProfilePage) },
      { path: 'availability', title: 'Radno vreme', loadComponent: () => import('./features/trainer/availability-page/availability-page').then(m => m.AvailabilityPage) },
      { path: 'appointments', title: 'Zakazani treninzi', loadComponent: () => import('./features/trainer/appointments-page/appointments-page').then(m => m.AppointmentsPage) },
    ],
  },
  {
    path: 'staff',
    loadComponent: () => import('./core/layout/dashboard-layout/dashboard-layout').then(m => m.DashboardLayout),
    canActivate: [roleGuard], data: { roles: ['Radnik'] },
    children: [
      { path: 'dashboard', title: 'Početna', loadComponent: () => import('./features/worker/dashboard/dashboard').then(m => m.Dashboard) },
      { path: 'account', title: 'Nalog', loadComponent: () => import('./features/profile/profile-page/profile-page').then(m => m.ProfilePage) },
      { path: 'scan', title: 'Skeniranje QR koda', loadComponent: () => import('./features/gym/scan-page/scan').then(m => m.Scan) },
      { path: 'faults', title: 'Kvarovi', loadComponent: () => import('./features/faults/faults-page/faults-page').then(m => m.FaultsPage) },
      { path: 'orders', title: 'Porudžbine', loadComponent: () => import('./features/orders/manage-orders-page/orders-page').then(m => m.OrdersPage) },
    ],
  },
  { path: '**', redirectTo: '' },
];

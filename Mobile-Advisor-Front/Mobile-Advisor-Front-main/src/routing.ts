import type { UserRole } from './types';

export const ROLE_ROUTES: Record<UserRole, Record<string, string>> = {
  client: {
    home: '/client',
    newConsultation: '/client/consultations/new',
    experts: '/client/experts',
    consultations: '/client/consultations',
    payments: '/client/payments',
    messages: '/client/messages',
    account: '/client/account'
  },
  expert: {
    expertHome: '/expert',
    inbox: '/expert/inbox',
    expertConsultations: '/expert/consultations',
    expertEarnings: '/expert/earnings',
    messages: '/expert/messages',
    expertProfile: '/expert/profile',
    account: '/expert/account'
  },
  admin: {
    adminHome: '/admin',
    adminUsers: '/admin/users',
    adminExpertApplications: '/admin/expert-applications',
    adminExperts: '/admin/experts',
    adminConsultations: '/admin/consultations',
    adminPayments: '/admin/payments',
    account: '/admin/account'
  }
};

// The payment callback currently returns clients to /home.
export const CLIENT_ROUTE_ALIASES = ['/home'];

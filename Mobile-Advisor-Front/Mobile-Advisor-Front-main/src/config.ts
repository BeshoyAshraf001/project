import type { AppWorkspace } from './types';

// Keep browser traffic on the Vite origin; vite.config.ts proxies API and SignalR paths to ASP.NET.
export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || window.location.origin).replace(/\/$/, '');
export const GOOGLE_CLIENT_ID = (import.meta.env.VITE_GOOGLE_CLIENT_ID || '').trim();
export const EMPTY_STATE: AppWorkspace = {
  users: [], experts: [], consultations: [], messages: [],
  expertApplications: [], payments: [], payouts: []
};
export const SESSION_KEY = 'ma-session';
export const SESSION_EXPIRED_EVENT = 'mobile-advisor:session-expired';
export const MAX_CHAT_ATTACHMENT_SIZE = 2 * 1024 * 1024;
export const MAX_CONSULTATION_PHOTO_SIZE = 5 * 1024 * 1024;
export const MAX_CONSULTATION_PHOTOS = 5;
export const MAX_CV_SIZE = 5 * 1024 * 1024;
export const MAX_PROOF_SIZE = 5 * 1024 * 1024;
export const CONSULTATION_INACTIVITY_MS = 24 * 60 * 60 * 1000;
export const PAYMENT_WINDOW_MS = 30 * 60 * 1000;
export const EXPERT_ASSESSMENT_QUESTION = 'عميل معاه ميزانية 15 ألف جنيه وعايز موبايل للألعاب وبطارية قوية. إزاي هتساعده يختار؟ اشرح المعايير والترشيحات اللي هتقدمها له.';

export const PAGE_TITLES: Record<string, string> = {
  home: 'الرئيسية',
  newConsultation: 'استشارة جديدة',
  experts: 'اختيار خبير',
  consultations: 'استشاراتي',
  payments: 'مدفوعاتي',
  messages: 'المحادثات',
  expertHome: 'مساحة الخبير',
  inbox: 'الطلبات الواردة',
  expertConsultations: 'استشاراتي',
  expertEarnings: 'الأرباح والمستحقات',
  expertProfile: 'ملفي المهني',
  account: 'بيانات الحساب',
  adminHome: 'نظرة عامة',
  adminUsers: 'المستخدمون',
  adminExperts: 'إدارة الخبراء',
  adminExpertApplications: 'طلبات الخبراء',
  adminConsultations: 'الاستشارات',
  adminPayments: 'المدفوعات والمستحقات'
};

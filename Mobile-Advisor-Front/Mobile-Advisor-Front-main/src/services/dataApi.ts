import type {
  AppSession, AppWorkspace, ApplicationStatus, ChatMessage, ConsultationRecord,
  CreateConsultationPayload, ExpertApplication, ExpertRecord, PaymentRecord,
  UserRecord, UserRole
} from '../types';
import { API_BASE_URL, SESSION_EXPIRED_EVENT } from '../config';

export type ExpertApplicationInput = {
  name: string;
  email: string;
  phone: string;
  specialty: string;
  capabilities: string;
  questionAnswer: string;
  yearsExperience: number;
};

export type CreateExpertInput = Pick<ExpertRecord, 'name' | 'email' | 'specialty' | 'price'> & {
  phone: string;
  password: string;
  capabilities: string;
};

async function apiRequest<T = unknown>(path: string, { token, ...options }: RequestInit & { token?: string } = {}): Promise<T> {
  const isFormData = typeof FormData !== 'undefined' && options.body instanceof FormData;
  const apiPath = path.startsWith('/api/v1/') ? path : `/api/v1/app${path}`;
  const headers = new Headers(options.headers);

  if (!isFormData && options.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (token) headers.set('Authorization', `Bearer ${token}`);

  const response = await fetch(`${API_BASE_URL}${apiPath}`, { ...options, headers });
  const result = response.status === 204 ? null : await response.json().catch(() => null);
  if (response.status === 401 && !apiPath.includes('/auth/')) {
    window.dispatchEvent(new Event(SESSION_EXPIRED_EVENT));
  }
  if (!response.ok) throw new Error(result?.message || 'تعذر إكمال الطلب. حاول مرة أخرى.');
  return result as T;
}

async function apiFileRequest(path: string, session: AppSession): Promise<string | null> {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    headers: { Authorization: `Bearer ${session.token}` }
  });
  if (response.status === 401) window.dispatchEvent(new Event(SESSION_EXPIRED_EVENT));
  if (response.status === 404) return null;
  if (!response.ok) {
    const result = await response.json().catch(() => null);
    throw new Error(result?.message || 'تعذر تحميل الملف.');
  }
  return URL.createObjectURL(await response.blob());
}

export const dataApi = {
  authenticate(mode: 'login' | 'register', credentials: { email: string; password: string; name?: string; phone?: string; role?: UserRole }) {
    return apiRequest<any>(`/auth/${mode}`, { method: 'POST', body: JSON.stringify(credentials) });
  },

  authenticateWithGoogle(credential: string) {
    return apiRequest<any>('/auth/google', { method: 'POST', body: JSON.stringify({ credential }) });
  },

  requestPasswordReset(phone: string) {
    return apiRequest('/auth/password-reset/request', { method: 'POST', body: JSON.stringify({ phone }) });
  },

  confirmPasswordReset(phone: string, code: string, password: string) {
    return apiRequest('/auth/password-reset/confirm', { method: 'POST', body: JSON.stringify({ phone, code, password }) });
  },

  async loadWorkspace(session: AppSession): Promise<AppWorkspace> {
    const endpoint = session.role === 'admin' ? '/admin/dashboard' : '/workspace';
    const workspace = await apiRequest<Partial<AppWorkspace>>(endpoint, { token: session.token });
    return {
      users: workspace.users ?? [],
      experts: workspace.experts ?? [],
      consultations: workspace.consultations ?? [],
      messages: workspace.messages ?? [],
      expertApplications: workspace.expertApplications ?? [],
      payments: workspace.payments ?? [],
      payouts: workspace.payouts ?? []
    };
  },

  createPaymobCheckout(consultationId: string, session: AppSession) {
    return apiRequest<{ orderId: number; paymentUrl: string }>('/api/v1/payments/checkout', {
      method: 'POST',
      token: session.token,
      body: JSON.stringify({ consultationId })
    }).then(({ paymentUrl }) => ({ checkoutUrl: paymentUrl }));
  },

  requestPaymentRefund(paymentId: string, session: AppSession) {
    return apiRequest<{ payment: PaymentRecord }>(`/admin/payments/${encodeURIComponent(paymentId)}/refund`, {
      method: 'POST', token: session.token
    });
  },

  submitExpertApplication(application: ExpertApplicationInput, cvFile: File, proofFile: File | null, session: AppSession) {
    const body = new FormData();
    Object.entries(application).forEach(([key, value]) => body.append(key, String(value)));
    body.append('cv', cvFile);
    if (proofFile) body.append('proof', proofFile);
    return apiRequest<ExpertApplication>('/expert-applications', { method: 'POST', token: session.token, body });
  },

  reviewExpertApplication(id: string, status: Exclude<ApplicationStatus, 'pending'>, reason: string, session: AppSession) {
    return apiRequest<{ application: ExpertApplication; expert: ExpertRecord | null }>(`/admin/expert-applications/${encodeURIComponent(id)}`, {
      method: 'PATCH', token: session.token, body: JSON.stringify({ status, reason })
    });
  },

  deleteExpertApplication(id: string, session: AppSession) {
    return apiRequest<void>(`/admin/expert-applications/${encodeURIComponent(id)}`, { method: 'DELETE', token: session.token });
  },

  getExpertApplicationFile(expertId: number, kind: 'cv' | 'proof', session: AppSession) {
    return apiFileRequest(`/api/v1/app/admin/expert-applications/${expertId}/files/${kind}`, session);
  },

  createConsultation(payload: CreateConsultationPayload, session: AppSession): Promise<ConsultationRecord> {
    const body = new FormData();
    Object.entries(payload).forEach(([key, value]) => {
      if (key === 'photos' && Array.isArray(value)) {
        value.forEach(file => body.append('photos', file, file.name));
      } else {
        body.append(key, String(value));
      }
    });
    return apiRequest('/consultations', { method: 'POST', token: session.token, body });
  },

  getConsultationAttachment(consultationId: string, attachmentId: string, session: AppSession) {
    return apiFileRequest(`/api/v1/app/consultations/${encodeURIComponent(consultationId)}/attachments/${encodeURIComponent(attachmentId)}`, session);
  },

  updateConsultation(id: string, changes: Partial<ConsultationRecord>, session: AppSession): Promise<Partial<ConsultationRecord>> {
    return apiRequest(`/consultations/${encodeURIComponent(id)}`, { method: 'PATCH', token: session.token, body: JSON.stringify(changes) });
  },

  sendMessage(consultationId: string, text: string, attachment: File | null, session: AppSession): Promise<ChatMessage> {
    const body = new FormData();
    body.append('text', text);
    if (attachment) body.append('attachment', attachment);
    return apiRequest(`/consultations/${encodeURIComponent(consultationId)}/messages`, {
      method: 'POST', token: session.token, body
    });
  },

  createExpert(payload: CreateExpertInput, session: AppSession): Promise<ExpertRecord> {
    return apiRequest('/experts', { method: 'POST', token: session.token, body: JSON.stringify(payload) });
  },

  updateExpert(id: string, changes: Partial<ExpertRecord>, session: AppSession): Promise<{ expert: ExpertRecord }> {
    return apiRequest(`/experts/${encodeURIComponent(id)}`, { method: 'PATCH', token: session.token, body: JSON.stringify(changes) });
  },

  updateUser(id: string, changes: { active: boolean }, session: AppSession): Promise<Partial<UserRecord>> {
    return apiRequest(`/admin/users/${encodeURIComponent(id)}`, { method: 'PATCH', token: session.token, body: JSON.stringify(changes) });
  },

  deleteUser(user: Pick<UserRecord, 'id' | 'email'>, session: AppSession) {
    return apiRequest<void>(`/admin/users/${encodeURIComponent(user.id || user.email)}`, { method: 'DELETE', token: session.token });
  },

  rateExpert(id: string, rating: number, consultationId: string, session: AppSession): Promise<{ rating: number; reviews: number }> {
    return apiRequest(`/experts/${encodeURIComponent(id)}/reviews`, {
      method: 'POST', token: session.token, body: JSON.stringify({ rating, consultationId })
    });
  }
};

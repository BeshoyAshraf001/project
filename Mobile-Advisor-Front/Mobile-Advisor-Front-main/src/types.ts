export type UserRole = 'client' | 'expert' | 'admin';
export type ConsultationKind = 'new' | 'used' | 'general';
export type ConsultationStatus =
  | 'بانتظار اختيار خبير'
  | 'بانتظار رد الخبير'
  | 'بانتظار دفع العميل'
  | 'نشطة'
  | 'بانتظار تأكيد العميل'
  | 'مكتملة'
  | 'مرفوضة'
  | 'ملغاة';
export type ApplicationStatus = 'pending' | 'approved' | 'rejected';
export type PaymentStatus = 'unpaid' | 'pending' | 'paid' | 'failed' | 'refund_requested' | 'refunded';

export interface AppSession {
  id: string;
  email: string;
  name: string;
  phone: string;
  role: UserRole;
  token: string;
  expiresAt?: string;
}

export interface LocalAccount {
  id: string;
  email: string;
  name: string;
  phone: string;
  role: UserRole;
  active?: boolean;
}

export interface UserRecord {
  id: string;
  email: string;
  name: string;
  phone?: string;
  role: UserRole;
  active: boolean;
}

export interface ExpertRecord {
  id: string;
  profileId?: number;
  email: string;
  name: string;
  specialty: string;
  capabilities?: string;
  price: number;
  rating: number | null;
  reviews: number;
  active: boolean;
  requiresPricing?: boolean;
}

export interface ConsultationRecord {
  id: string;
  title: string;
  type?: ConsultationKind;
  status: ConsultationStatus;
  budget?: number | string;
  use?: string;
  model?: string;
  askingPrice?: number | string;
  condition?: string;
  topic?: string;
  details?: string;
  clientId?: string;
  clientEmail?: string;
  clientName?: string;
  expertId?: string;
  expertEmail?: string;
  expertName?: string;
  expertPrice?: number;
  currency?: string;
  paymentStatus?: PaymentStatus;
  paymentExpiresAt?: string;
  createdAt: string;
  acceptedAt?: string;
  lastActivityAt?: string;
  rated?: boolean;
  attachments?: ConsultationAttachment[];
}

export interface ConsultationAttachment {
  id: string;
  fileName: string;
  contentType: string;
  fileSize: number;
  mediaUrl: string;
}

export interface ChatMessage {
  id: string;
  consultationId: string;
  senderId: string;
  senderRole: 'client' | 'expert';
  senderName: string;
  text: string;
  mediaUrl?: string;
  mediaType?: string;
  mediaName?: string;
  createdAt: string;
}

export interface ExpertApplication {
  id: string;
  expertId?: number;
  userId?: string;
  email: string;
  name: string;
  phone?: string;
  specialty: string;
  capabilities: string;
  questionAnswer?: string;
  yearsExperience?: number;
  status: ApplicationStatus;
  rejectionReason?: string;
  cvName?: string;
  proofName?: string;
  createdAt: string;
}

export interface PaymentRecord {
  id: string;
  consultationId: string;
  consultationTitle?: string;
  clientName?: string;
  expertName?: string;
  amount: number;
  currency: string;
  status: PaymentStatus;
  providerReference?: string;
  createdAt: string;
  platformFee?: number;
  netAmount?: number;
}

export interface PayoutRecord {
  id: string;
  status: string;
  amount?: number;
  netAmount?: number;
  grossAmount?: number;
  platformFee?: number;
  currency?: string;
  expertId?: string;
  expertName?: string;
  providerReference?: string;
  createdAt?: string;
}

export interface AppWorkspace {
  users: UserRecord[];
  experts: ExpertRecord[];
  consultations: ConsultationRecord[];
  messages: ChatMessage[];
  expertApplications: ExpertApplication[];
  payments: PaymentRecord[];
  payouts: PayoutRecord[];
}

export type CreateConsultationPayload =
  | { type: 'new'; budget: number; use: string; details: string }
  | { type: 'used'; model: string; budget: number; askingPrice: number; condition: string; details: string; photos: File[] }
  | { type: 'general'; topic: string; details: string };

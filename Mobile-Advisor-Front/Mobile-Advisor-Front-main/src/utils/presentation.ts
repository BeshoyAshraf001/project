import type { ConsultationRecord } from '../types';
import { PAYMENT_WINDOW_MS } from '../config';

export function initialOf(name = ''): string {
  return name.trim().charAt(0) || '؟';
}

export function normalizePhone(value: string): string {
  return value
    .replace(/[٠-٩]/g, digit => String(digit.charCodeAt(0) - 1632))
    .replace(/[۰-۹]/g, digit => String(digit.charCodeAt(0) - 1776))
    .replace(/\D/g, '')
    .slice(0, 11);
}

export function formatDate(value: string | undefined, short = false): string {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const locale = document.documentElement.lang === 'en' ? 'en-US' : 'ar-EG';
  const options: Intl.DateTimeFormatOptions = short
    ? { hour: '2-digit', minute: '2-digit' }
    : { day: 'numeric', month: 'short' };
  return new Intl.DateTimeFormat(locale, options).format(date);
}

export function formatMoney(value: number | string | null | undefined, currency = 'EGP'): string {
  if (value == null || !Number.isFinite(Number(value))) return '—';
  const locale = document.documentElement.lang === 'en' ? 'en-US' : 'ar-EG';
  return new Intl.NumberFormat(locale, {
    style: 'currency', currency: currency || 'EGP', maximumFractionDigits: 2
  }).format(Number(value));
}

export function paymentStatusLabel(status?: string): string {
  return ({
    unpaid: 'غير مدفوع',
    pending: 'قيد التأكيد',
    paid: 'مدفوع',
    failed: 'فشل الدفع',
    refund_pending: 'الاسترداد قيد المعالجة',
    refund_requested: 'طلب استرداد',
    refunded: 'مسترد',
    disputed: 'قيد المراجعة'
  } as Record<string, string>)[status || ''] || status || 'غير متاح';
}

export function payoutStatusLabel(status?: string): string {
  return ({
    pending: 'مستحق قيد المراجعة',
    available: 'متاح للصرف',
    processing: 'قيد التحويل',
    on_hold: 'معلّق للمراجعة',
    paid: 'تم التحويل',
    failed: 'تعذر التحويل'
  } as Record<string, string>)[status || ''] || status || 'غير متاح';
}

export function getPaymentDeadline(consultation?: ConsultationRecord | null): number | null {
  if (!consultation) return null;
  const deadline = Date.parse(consultation.paymentExpiresAt || '');
  if (Number.isFinite(deadline)) return deadline;
  const acceptedAt = Date.parse(consultation.acceptedAt || '');
  return Number.isFinite(acceptedAt) ? acceptedAt + PAYMENT_WINDOW_MS : null;
}

export function isPaymentExpired(consultation?: ConsultationRecord | null): boolean {
  const deadline = getPaymentDeadline(consultation);
  return deadline !== null && deadline <= Date.now();
}

export function canReadConsultationChat(consultation?: ConsultationRecord | null): boolean {
  if (!consultation || !['نشطة', 'بانتظار تأكيد العميل', 'مكتملة'].includes(consultation.status)) return false;
  return Number(consultation.expertPrice) <= 0 || consultation.paymentStatus === 'paid';
}

export function canSendConsultationChat(consultation?: ConsultationRecord | null): boolean {
  return canReadConsultationChat(consultation)
    && ['نشطة', 'بانتظار تأكيد العميل'].includes(consultation!.status);
}

export function formatDuration(milliseconds: number): string {
  const totalSeconds = Math.ceil(milliseconds / 1000);
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;
  return [hours, minutes, seconds].map(value => String(value).padStart(2, '0')).join(':');
}

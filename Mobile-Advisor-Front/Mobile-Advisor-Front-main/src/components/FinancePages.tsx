import type { PaymentRecord, PayoutRecord } from '../types';
import { EmptyState, PageHeading, PanelHeading, PaymentReadinessNotice, StatCard } from './common';
import { formatDate, formatMoney, paymentStatusLabel, payoutStatusLabel } from '../utils/presentation';
import { Activity, Wallet, Users } from 'lucide-react';

type RefreshProps = { onRefresh: () => void; refreshing: boolean };

export function ClientPayments({ payments, onRefresh, refreshing }: RefreshProps & { payments: PaymentRecord[] }) {
  return <div className="page-content">
    <PageHeading title="مدفوعاتي" description="راجع حالة مدفوعات استشاراتك واسترداداتها."/>
    <PaymentReadinessNotice/>
    <div className="toolbar payment-toolbar"><span>تأكيد الدفع النهائي يأتي من الخادم بعد إشعار Paymob.</span><button className="button button-quiet" onClick={onRefresh} disabled={refreshing}>{refreshing ? 'جاري التحديث...' : 'تحديث الحالة'}</button></div>
    {payments.length ? <div className="panel admin-table-wrap"><table className="admin-table"><thead><tr><th>الاستشارة</th><th>المبلغ</th><th>الحالة</th><th>التاريخ</th><th>رقم العملية</th></tr></thead><tbody>{payments.map(payment => <tr key={payment.id}><td><b>{payment.consultationTitle || payment.consultationId || 'استشارة'}</b></td><td>{formatMoney(payment.amount, payment.currency)}</td><td><span className="status-tag">{paymentStatusLabel(payment.status)}</span></td><td>{formatDate(payment.createdAt) || '—'}</td><td>{payment.providerReference || payment.id}</td></tr>)}</tbody></table></div>
      : <div className="panel"><EmptyState title="لا توجد مدفوعات بعد" description="ستظهر هنا المدفوعات التي أكدها الخادم، وليس مجرد الرجوع من صفحة الدفع."/></div>}
  </div>;
}

export function ExpertEarnings({ payments, payouts, onRefresh, refreshing }: RefreshProps & { payments: PaymentRecord[]; payouts: PayoutRecord[] }) {
  const paidTotal = payments.filter(item => item.status === 'paid').reduce((sum, item) => sum + Number(item.amount || 0), 0);
  return <div className="page-content">
    <PageHeading title="الأرباح والمستحقات" description="تابع الدفعات المؤكدة. صافي المستحقات والتحويلات يحتاجان نظام صرف غير مربوط حاليًا."/>
    <PaymentReadinessNotice/>
    <div className="stats-grid two"><StatCard label="إجمالي الدفعات المؤكدة" value={formatMoney(paidTotal)} icon={<Wallet/>}/><StatCard label="الدفعات المسجلة" value={payments.length} icon={<Activity/>}/></div>
    <div className="toolbar payment-toolbar"><span>{payouts.length ? `سجلات التحويل: ${payouts.length}` : 'صرف الأرباح واحتساب عمولة المنصة غير مفعّلين بعد.'}</span><button className="button button-quiet" onClick={onRefresh} disabled={refreshing}>{refreshing ? 'جاري التحديث...' : 'تحديث البيانات'}</button></div>
    <section className="panel payment-section"><PanelHeading title="دفعات استشاراتك"/>{payments.length ? <div className="admin-table-wrap"><table className="admin-table"><thead><tr><th>الاستشارة</th><th>المبلغ</th><th>الحالة</th><th>التاريخ</th></tr></thead><tbody>{payments.map(payment => <tr key={payment.id}><td>{payment.consultationTitle || payment.consultationId || 'استشارة'}</td><td>{formatMoney(payment.amount, payment.currency)}</td><td><span className="status-tag">{paymentStatusLabel(payment.status)}</span></td><td>{formatDate(payment.createdAt) || '—'}</td></tr>)}</tbody></table></div> : <EmptyState title="لا توجد دفعات مسجلة" description="ستظهر هنا حالة دفعات استشاراتك بعد أن يؤكدها الخادم."/>}</section>
    <section className="panel payment-section"><PanelHeading title="سجل التحويلات"/>{payouts.length ? <div className="admin-table-wrap"><table className="admin-table"><thead><tr><th>رقم التحويل</th><th>الصافي</th><th>الحالة</th><th>التاريخ</th></tr></thead><tbody>{payouts.map(payout => <tr key={payout.id}><td>{payout.providerReference || payout.id}</td><td>{formatMoney(payout.netAmount ?? payout.amount, payout.currency)}</td><td><span className="status-tag">{payoutStatusLabel(payout.status)}</span></td><td>{formatDate(payout.createdAt) || '—'}</td></tr>)}</tbody></table></div> : <EmptyState title="نظام التحويلات غير مفعّل" description="لا يوجد حاليًا ربط بنكي أو مزود لصرف مستحقات الخبراء."/>}</section>
  </div>;
}

export function AdminPayments({ payments, payouts, onRefund, onRefresh, refreshing }: RefreshProps & { payments: PaymentRecord[]; payouts: PayoutRecord[]; onRefund: (payment: PaymentRecord) => void }) {
  const pendingCount = payments.filter(item => ['pending', 'refund_requested'].includes(item.status)).length;
  return <div className="page-content">
    <PageHeading title="المدفوعات والمستحقات" description="تابع عمليات Paymob وطلبات الاسترداد. تحويل مستحقات الخبراء غير مفعّل حاليًا."/>
    <PaymentReadinessNotice/>
    <div className="stats-grid three"><StatCard label="إجمالي العمليات" value={payments.length} icon={<Wallet/>}/><StatCard label="مدفوعات/استردادات قيد المعالجة" value={pendingCount} icon={<Activity/>}/><StatCard label="سجلات التحويلات" value={payouts.length} icon={<Users/>}/></div>
    <div className="toolbar payment-toolbar"><span>لا تُحوّل أموالًا من الواجهة؛ يسجل الخادم نتيجة كل عملية ويربطها بمعرّف مزود الدفع.</span><button className="button button-quiet" onClick={onRefresh} disabled={refreshing}>{refreshing ? 'جاري التحديث...' : 'تحديث البيانات'}</button></div>
    <section className="panel payment-section"><PanelHeading title="مدفوعات العملاء"/>{payments.length ? <div className="admin-table-wrap"><table className="admin-table"><thead><tr><th>الاستشارة</th><th>العميل</th><th>الخبير</th><th>المبلغ</th><th>الحالة</th><th>الإجراء</th></tr></thead><tbody>{payments.map(payment => <tr key={payment.id}><td><b>{payment.consultationTitle || payment.consultationId || 'استشارة'}</b><small>{payment.providerReference || payment.id}</small></td><td>{payment.clientName || '—'}</td><td>{payment.expertName || '—'}</td><td>{formatMoney(payment.amount, payment.currency)}</td><td><span className="status-tag">{paymentStatusLabel(payment.status)}</span></td><td>{payment.status === 'paid' ? <button className="table-action table-action-danger" onClick={() => onRefund(payment)}>طلب استرداد</button> : '—'}</td></tr>)}</tbody></table></div> : <EmptyState title="لا توجد مدفوعات" description="ستظهر العمليات المؤكدة من الخادم هنا."/>}</section>
    <section className="panel payment-section"><PanelHeading title="تحويل مستحقات الخبراء"/>{payouts.length ? <div className="admin-table-wrap"><table className="admin-table"><thead><tr><th>الخبير</th><th>الإجمالي</th><th>العمولة</th><th>صافي المستحق</th><th>الحالة</th><th>التاريخ</th></tr></thead><tbody>{payouts.map(payout => <tr key={payout.id}><td>{payout.expertName || payout.expertId || 'خبير'}</td><td>{formatMoney(payout.grossAmount, payout.currency)}</td><td>{formatMoney(payout.platformFee, payout.currency)}</td><td>{formatMoney(payout.netAmount ?? payout.amount, payout.currency)}</td><td><span className="status-tag">{payoutStatusLabel(payout.status)}</span></td><td>{formatDate(payout.createdAt) || '—'}</td></tr>)}</tbody></table></div> : <EmptyState title="نظام التحويلات غير مفعّل" description="يحتاج صرف المستحقات إلى سياسة عمولة وبيانات استلام وربط بمزود تحويل."/>}</section>
  </div>;
}

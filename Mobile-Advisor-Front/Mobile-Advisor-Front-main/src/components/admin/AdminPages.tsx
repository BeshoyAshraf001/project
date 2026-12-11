import { useEffect, useState } from 'react';
import type { AppSession, AppWorkspace, ConsultationRecord, ExpertApplication, ExpertRecord, PaymentRecord, UserRecord, ApplicationStatus } from '../../types';
import { dataApi } from '../../services/dataApi';
import { AppPreferences } from '../Preferences';
import { ConsultationRows } from '../client/ClientPages';
import { PAGE_TITLES } from '../../config';
import { AccountDetails, EmptyState, ErrorBanner, FormField, PageHeading, PanelHeading, PaymentReadinessNotice, SearchToolbar, StatCard, ValidatedForm, type NavigationItem } from '../common';
import { formatDate, formatMoney, initialOf, normalizePhone, paymentStatusLabel, payoutStatusLabel } from '../../utils/presentation';
import { Activity, BadgeCheck, Check, ChevronLeft, FileText, LogOut, Menu, MessageCircle, Plus, Search, ShieldCheck, Trash2, User, Users, Wallet, X } from 'lucide-react';
export function AdminApp(props) {
  const {
    session, language, onLanguageChange, theme, onThemeChange, db, page, go, goBack, query, setQuery, error, setError, onLogout,
    onAddExpert, onReviewExpertApplication, onSetExpertPrice, onDeleteExpertApplication, onToggleUser, onDeleteUser, onChangeConsultation, showExpertForm,
    setShowExpertForm, expertForm, setExpertForm, addExpert, onRefundPayment, onRefreshPayments, refreshing,
    mobileNav, setMobileNav, toast
  } = props;
  const nav: NavigationItem[] = [['adminHome', 'نظرة عامة', Activity], ['adminUsers', 'المستخدمون', Users], ['adminExpertApplications', 'طلبات الخبراء', FileText], ['adminExperts', 'الخبراء', BadgeCheck], ['adminConsultations', 'الاستشارات', MessageCircle], ['adminPayments', 'المدفوعات', Wallet], ['account', 'بيانات الحساب', User]];

  return (
    <div className="admin-layout">
      {mobileNav && <button className="nav-scrim" onClick={() => setMobileNav(false)} aria-label="إغلاق القائمة"/>}
      <aside className={`admin-sidebar ${mobileNav ? 'open' : ''}`}>
        <div className="admin-brand"><span className="admin-brand-icon"><ShieldCheck size={21}/></span><span><b>Mobile Advisor</b><small>مركز إدارة المنصة</small></span><button className="icon-button close-admin" onClick={() => setMobileNav(false)} aria-label="إغلاق القائمة"><X/></button></div>
        <div className="admin-label">بوابة الإدارة</div>
        <nav className="admin-nav">{nav.map(([id, label, Icon]) => <button key={id} className={page === id ? 'selected' : ''} onClick={() => go(id)}><Icon size={18}/>{label}</button>)}</nav>
        <div className="admin-spacer"/>
        <div className="admin-identity"><span className="avatar admin-avatar">{initialOf(session.name)}</span><span><b>{session.name}</b><small>مسؤول النظام</small></span></div>
        <button className="admin-logout" onClick={onLogout}><LogOut size={17}/> تسجيل الخروج</button>
      </aside>
      <main className="admin-main">
        <header className="admin-topbar"><button className="icon-button mobile-menu" onClick={() => setMobileNav(true)} aria-label="فتح القائمة"><Menu/></button><button className="back-button" onClick={goBack} aria-label="الرجوع للصفحة السابقة" title="رجوع"><ChevronLeft size={19}/></button><div><span className="admin-kicker">إدارة المنصة</span><h1>{PAGE_TITLES[page]}</h1></div><AppPreferences language={language} onLanguageChange={onLanguageChange} theme={theme} onThemeChange={onThemeChange}/><span className="admin-secure"><ShieldCheck size={16}/> دخول مسؤول</span></header>
        {error && <ErrorBanner message={error} onClose={() => setError('')}/>}
        {page === 'adminHome' && <AdminOverview db={db} go={go}/>}
        {page === 'adminUsers' && <AdminUsers users={db.users} query={query} setQuery={setQuery} onToggle={onToggleUser} onDelete={onDeleteUser}/>}
        {page === 'adminExpertApplications' && <AdminExpertApplications session={session} applications={db.expertApplications} experts={db.experts} query={query} setQuery={setQuery} onReview={onReviewExpertApplication} onSetPrice={onSetExpertPrice} onDelete={onDeleteExpertApplication}/>}
        {page === 'adminExperts' && <AdminExperts experts={db.experts} query={query} setQuery={setQuery} onAdd={onAddExpert}/>}
        {page === 'adminConsultations' && <AdminConsultations consultations={db.consultations} users={db.users} query={query} setQuery={setQuery} onStatus={onChangeConsultation}/>}
        {page === 'adminPayments' && <AdminPayments payments={db.payments} payouts={db.payouts} onRefund={onRefundPayment} onRefresh={onRefreshPayments} refreshing={refreshing}/>}
        {page === 'account' && <AccountDetails session={session}/>}
        {showExpertForm && <ExpertForm form={expertForm} setForm={setExpertForm} onSubmit={addExpert} onClose={() => setShowExpertForm(false)}/>}
        {toast && <div className="toast admin-toast"><Check size={16}/>{toast}</div>}
      </main>
    </div>
  );
}

export function AdminOverview({ db, go }) {
  const clients = db.users.filter(user => user.role === 'client').length;
  const experts = db.experts.length;
  const active = db.consultations.filter(item => ['نشطة', 'بانتظار تأكيد العميل'].includes(item.status)).length;
  return <div className="page-content"><section className="admin-welcome"><div><span className="admin-kicker">ملخص المنصة</span><h2>نظرة عامة</h2><p>الأرقام بتتحدث من بيانات المنصة المتاحة.</p></div><ShieldCheck size={42}/></section><div className="stats-grid"><StatCard label="العملاء" value={clients} icon={<Users/>}/><StatCard label="الخبراء" value={experts} icon={<BadgeCheck/>}/><StatCard label="إجمالي الاستشارات" value={db.consultations.length} icon={<MessageCircle/>}/><StatCard label="استشارات نشطة" value={active} icon={<Activity/>}/></div><div className="admin-shortcuts"><button onClick={() => go('adminUsers')}><Users/> إدارة المستخدمين <ChevronLeft/></button><button onClick={() => go('adminExperts')}><BadgeCheck/> إدارة الخبراء <ChevronLeft/></button><button onClick={() => go('adminConsultations')}><FileText/> متابعة الاستشارات <ChevronLeft/></button></div><section className="panel recent-panel"><PanelHeading title="أحدث الاستشارات" action="كل الاستشارات" onAction={() => go('adminConsultations')}/><ConsultationRows items={db.consultations.slice(0, 5)} onSelect={() => go('adminConsultations')}/></section></div>;
}

export function AdminUsers({ users, query, setQuery, onToggle, onDelete }) {
  const visible = users.filter(user => `${user.name} ${user.email} ${user.role}`.toLowerCase().includes(query.toLowerCase()));
  function confirmDelete(user) {
    if (window.confirm(`هل أنت متأكد من حذف حساب ${user.name || user.email}؟ لا يمكن التراجع عن هذا الإجراء.`)) onDelete(user);
  }
  return <div className="page-content"><PageHeading title="المستخدمون" description="الحسابات التي سجلت في المنصة."/><SearchToolbar query={query} setQuery={setQuery} placeholder="ابحث بالاسم أو البريد"/><div className="panel admin-table-wrap"><table className="admin-table"><thead><tr><th>الحساب</th><th>النوع</th><th>الحالة</th><th>إجراء</th></tr></thead><tbody>{visible.map(user => <tr key={user.id || user.email}><td><b>{user.name}</b><small>{user.email}</small></td><td>{user.role === 'expert' ? 'خبير' : 'عميل'}</td><td>{user.active === false ? 'موقوف' : 'نشط'}</td><td><div className="user-actions"><button className="table-action" onClick={() => onToggle(user)}>{user.active === false ? 'تفعيل' : 'إيقاف'}</button>{user.role !== 'admin' && <button className="table-action table-action-danger" onClick={() => confirmDelete(user)}><Trash2 size={14}/> حذف</button>}</div></td></tr>)}</tbody></table>{!visible.length && <EmptyState title="مفيش مستخدمين مطابقين" description="الحسابات الجديدة هتظهر هنا بعد التسجيل."/>}</div></div>;
}

export function AdminExpertApplications({ session, applications, experts, query, setQuery, onReview, onSetPrice, onDelete }) {
  const visible = applications.filter(application =>
    `${application.name} ${application.email} ${application.specialty} ${application.status}`.toLowerCase().includes(query.toLowerCase())
  );
  const pendingCount = applications.filter(application => application.status === 'pending').length;
  return <div className="page-content">
    <PageHeading title="طلبات الخبراء" description="راجع خبرات المتقدم وسيرته الذاتية. بعد القبول، حدد سعر الاستشارة بحد أقصى 1000 جنيه."/>
    <div className="application-summary"><b>{pendingCount}</b><span>طلبات بانتظار المراجعة</span></div>
    <SearchToolbar query={query} setQuery={setQuery} placeholder="ابحث بالاسم أو البريد أو التخصص"/>
    {visible.length ? <div className="application-review-list">{visible.map(application => <ExpertApplicationReviewCard
      key={application.id}
      session={session}
      application={application}
      expert={experts.find(item => item.email === application.email)}
      onReview={onReview}
      onSetPrice={onSetPrice}
      onDelete={onDelete}
    />)}</div>
      : <div className="panel"><EmptyState title="لا توجد طلبات" description="طلبات انضمام الخبراء الجديدة هتظهر هنا بعد إرسالها."/></div>}
  </div>;
}

export function ExpertApplicationReviewCard({ session, application, expert, onReview, onSetPrice, onDelete }) {
  const [rejectionReason, setRejectionReason] = useState('');
  const [price, setPrice] = useState(expert?.price && Number(expert.price) > 0 ? String(expert.price) : '');
  const [cvHref, setCvHref] = useState('');
  const [proofHref, setProofHref] = useState('');
  const [fileError, setFileError] = useState('');
  const statusLabels = { pending: 'قيد المراجعة', approved: 'مقبول', rejected: 'مرفوض' };
  useEffect(() => {
    let active = true;
    const urls: string[] = [];
    async function load(kind, fileName, setUrl) {
      if (!application.expertId || !fileName) return;
      try {
        const url = await dataApi.getExpertApplicationFile(application.expertId, kind, session);
        if (!url) return;
        if (active) {
          urls.push(url);
          setUrl(url);
        } else {
          URL.revokeObjectURL(url);
        }
      } catch (loadError) {
        if (active) setFileError(loadError.message || 'تعذر تحميل ملف الطلب.');
      }
    }
    void load('cv', application.cvName, setCvHref);
    void load('proof', application.proofName, setProofHref);
    return () => {
      active = false;
      urls.forEach(URL.revokeObjectURL);
    };
  }, [application.expertId, application.cvName, application.proofName, session]);
  const cvLink = cvHref || application.cvUrl || application.cvDataUrl;
  const proofLink = proofHref || application.proofUrl || application.proofDataUrl;
  function confirmDelete() {
    if (window.confirm(`هل أنت متأكد من حذف طلب ${application.name || application.email}؟`)) onDelete(application);
  }
  return <article className="panel application-review-card">
    <div className="application-review-heading">
      <div><h3>{application.name}</h3><span>{application.email}{application.phone ? ` · ${application.phone}` : ''}</span></div>
      <span className={`status-tag application-${application.status}`}>{statusLabels[application.status] || application.status}</span>
    </div>
    <dl className="application-review-details">
      <div><dt>التخصص</dt><dd>{application.specialty}</dd></div>
      <div><dt>سنوات الخبرة</dt><dd>{application.yearsExperience}</dd></div>
      <div><dt>الخبرات والخدمات</dt><dd>{application.capabilities}</dd></div>
      {proofLink && <div><dt>الشهادة أو ملف الأعمال</dt><dd><a href={proofLink} target="_blank" rel="noopener noreferrer" download={application.proofName || undefined}>عرض الملف{application.proofName ? `: ${application.proofName}` : ''}</a></dd></div>}
      {!proofLink && application.portfolioUrl && <div><dt>رابط أعمال أو شهادات</dt><dd><a href={application.portfolioUrl} target="_blank" rel="noopener noreferrer">{application.portfolioUrl}</a></dd></div>}
      <div className="application-answer"><dt>إجابة سؤال التقييم</dt><dd>{application.questionAnswer}</dd></div>
    </dl>
    {fileError && <p className="form-error" role="alert">{fileError}</p>}
    {cvLink
      ? <a className="button button-quiet application-cv-link" href={cvLink} target="_blank" rel="noopener noreferrer" download={application.cvName || undefined}><FileText size={16}/> عرض السيرة الذاتية</a>
      : <p className="form-error">ملف السيرة الذاتية غير متاح.</p>}
    {application.status === 'pending' && <div className="application-review-actions">
      <FormField label="سبب الرفض" hint="اختياري"><textarea rows={2} value={rejectionReason} onChange={event => setRejectionReason(event.target.value)} placeholder="يمكن توضيح سبب الرفض للمتقدم..."/></FormField>
      <div className="row-actions">
        <button className="button button-primary" onClick={() => onReview(application, 'approved')}>قبول الخبير</button>
        <button className="button button-quiet" onClick={() => onReview(application, 'rejected', rejectionReason)}>رفض الطلب</button>
      </div>
    </div>}
    {application.status === 'approved' && <ValidatedForm className="application-review-actions" onSubmit={() => onSetPrice(application, price)}>
      <FormField label="سعر الاستشارة بالجنيه المصري" hint="حد أقصى 1000 جنيه. راعِ الخبرة والسيرة الذاتية عند تحديد السعر.">
        <input type="number" min="1" max="1000" step="1" value={price} onChange={event => setPrice(event.target.value)} placeholder="مثال: 200" required/>
      </FormField>
      <button className="button button-primary">حفظ السعر وإتاحة الخبير</button>
    </ValidatedForm>}
    {application.status === 'rejected' && application.rejectionReason && <p className="application-rejection-reason">سبب الرفض: {application.rejectionReason}</p>}
    <div className="application-delete-actions"><button className="table-action table-action-danger" onClick={confirmDelete}><Trash2 size={14}/> حذف الطلب</button></div>
  </article>;
}

export function AdminExperts({ experts, query, setQuery, onAdd }) {
  const visible = experts.filter(expert => `${expert.name} ${expert.email} ${expert.specialty}`.toLowerCase().includes(query.toLowerCase()));
  return <div className="page-content"><PageHeading title="إدارة الخبراء" description="راجع التخصصات وأسعار الاستشارات المسجلة."/><div className="toolbar"><SearchToolbar query={query} setQuery={setQuery} placeholder="ابحث عن خبير"/><button className="button button-primary" onClick={onAdd}><Plus size={17}/> إضافة خبير</button></div>{visible.length ? <div className="expert-grid admin-expert-grid">{visible.map(expert => <article className="expert-card" key={expert.id}><div className="expert-head"><span className="expert-avatar">{initialOf(expert.name)}</span><span><b>{expert.name}</b><small>{expert.email}</small></span></div><p>{expert.specialty}</p><div className="expert-meta"><span>{expert.rating ? `★ ${expert.rating} (${expert.reviews || 0})` : 'لا توجد تقييمات بعد'}</span><b>{Number(expert.price) || 0} ج.م</b></div><span className="status-tag">{expert.active === false ? 'غير نشط' : 'نشط'}</span></article>)}</div> : <div className="panel"><EmptyState title="لسه مفيش خبراء" description="أضف خبيرًا لإتاحته للعملاء في صفحة اختيار الخبراء." action={onAdd} actionText="إضافة خبير"/></div>}</div>;
}

export function AdminConsultations({ consultations, users, query, setQuery, onStatus }) {
  const visible = consultations.filter(item => `${item.title} ${item.clientName} ${item.expertName} ${item.id}`.toLowerCase().includes(query.toLowerCase()));
  return <div className="page-content"><PageHeading title="الاستشارات" description="مراجعة الطلبات وتحديث حالتها."/><SearchToolbar query={query} setQuery={setQuery} placeholder="ابحث بعنوان الاستشارة أو العميل"/><div className="panel admin-table-wrap"><table className="admin-table"><thead><tr><th>الطلب</th><th>العميل</th><th>الخبير</th><th>الحالة</th></tr></thead><tbody>{visible.map(item => <tr key={item.id}><td><b>{item.title}</b><small>{item.id}</small></td><td>{item.clientName || users.find(user => user.email === item.clientEmail)?.name || '—'}</td><td>{item.expertName || 'غير محدد'}</td><td><select value={item.status} onChange={event => onStatus(item, { status: event.target.value })}><option>بانتظار اختيار خبير</option><option>بانتظار رد الخبير</option><option>بانتظار دفع العميل</option><option disabled={item.paymentStatus !== 'paid' && item.status !== 'نشطة'}>نشطة</option><option>بانتظار تأكيد العميل</option><option>مكتملة</option><option>ملغاة</option></select></td></tr>)}</tbody></table>{!visible.length && <EmptyState title="مفيش استشارات" description="طلبات العملاء هتظهر في الصفحة دي."/>}</div></div>;
}

export function AdminPayments({ payments, payouts, onRefund, onRefresh, refreshing }) {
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

export function ExpertForm({ form, setForm, onSubmit, onClose }) {
  function update(key, value) { setForm(current => ({ ...current, [key]: value })); }
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><ValidatedForm className="modal-card" onSubmit={onSubmit}><button type="button" className="modal-close" onClick={onClose} aria-label="إغلاق"><X/></button><span className="eyebrow">إدارة الخبراء</span><h2>إضافة خبير</h2><FormField label="الاسم"><input required value={form.name} onChange={event => update('name', event.target.value)}/></FormField><FormField label="البريد الإلكتروني"><input required type="email" value={form.email} onChange={event => update('email', event.target.value)}/></FormField><FormField label="رقم الهاتف"><input required inputMode="numeric" pattern="[0-9]{11}" maxLength={11} value={form.phone} onChange={event => update('phone', normalizePhone(event.target.value))}/></FormField><FormField label="كلمة مرور مؤقتة"><input required type="password" minLength={8} autoComplete="new-password" value={form.password} onChange={event => update('password', event.target.value)}/></FormField><FormField label="التخصص"><input required value={form.specialty} onChange={event => update('specialty', event.target.value)}/></FormField><FormField label="سعر الاستشارة"><input type="number" min="0" max="1000" step="1" value={form.price} onChange={event => update('price', event.target.value)}/></FormField><button className="button button-primary full-width"><Plus size={17}/> حفظ الخبير</button></ValidatedForm></div>;
}

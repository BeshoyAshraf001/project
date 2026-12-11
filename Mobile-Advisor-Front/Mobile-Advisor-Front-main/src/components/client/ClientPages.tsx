import { useEffect, useRef, useState } from 'react';
import type { AppSession, ChatMessage, ConsultationKind, ConsultationRecord, CreateConsultationPayload, ExpertRecord, PaymentRecord, UserRole } from '../../types';
import { dataApi } from '../../services/dataApi';
import { MAX_CONSULTATION_PHOTO_SIZE, MAX_CONSULTATION_PHOTOS, PAYMENT_WINDOW_MS } from '../../config';
import { EmptyState, FormField, PageHeading, PanelHeading, PaymentReadinessNotice, StatCard, ValidatedForm } from '../common';
import { formatDate, formatDuration, formatMoney, getPaymentDeadline, initialOf, isPaymentExpired, paymentStatusLabel } from '../../utils/presentation';
import { Activity, ArrowLeft, BadgeCheck, Check, ChevronLeft, CircleHelp, FileText, ImagePlus, MessageCircle, Mic, Plus, Search, Send, ShieldCheck, Smartphone, Star, Trash2, Wallet, X, Zap } from 'lucide-react';
export function ClientHome({ session, consultations, go, onStartConsultation, onSelect, onPay }) {
  const active = consultations.filter(item => ['نشطة', 'بانتظار رد الخبير', 'بانتظار دفع العميل', 'بانتظار تأكيد العميل'].includes(item.status)).length;
  return (
    <div className="page-content">
      <section className="welcome-row"><div><span className="eyebrow">أهلًا بيك</span><h2>{session.name}، خلّي اختيار موبايلك أسهل.</h2><p>شارك احتياجك وميزانيتك، وخبير يساعدك توصل للاختيار المناسب.</p></div><button className="button button-primary" onClick={() => onStartConsultation('new')}><Plus size={18}/> استشارة جديدة</button></section>
      <section className="hero-panel"><div><span className="hero-tag"><Zap size={15}/> نصيحة على مقاسك</span><h2>موبايل جديد ولا مستعمل؟<br/>اختاره وأنت مطمّن.</h2><p>اكتب طلبك، شوف أسعار الخبراء وتقييماتهم، واختار اللي يناسبك.</p><button className="button button-light" onClick={() => onStartConsultation('new')}>ابدأ استشارتك <ArrowLeft size={17}/></button></div><div className="hero-phone"><Smartphone size={82}/><span><ShieldCheck size={18}/> اختيار بثقة</span></div></section>
      <div className="section-title"><div><span className="eyebrow">خدماتنا</span><h2>إزاي نقدر نساعدك؟</h2></div></div>
      <div className="service-grid">
        <button className="service-card" onClick={() => onStartConsultation('new')}><span className="service-icon green"><Smartphone/></span><b>اختيار موبايل جديد</b><p>ترشيحات مناسبة لميزانيتك واستخدامك.</p><span className="service-link">ابدأ الطلب <ArrowLeft size={15}/></span></button>
        <button className="service-card" onClick={() => onStartConsultation('used')}><span className="service-icon amber"><Search/></span><b>تقييم موبايل مستعمل</b><p>رأي خبير في الموديل والحالة والسعر المطلوب.</p><span className="service-link">ابدأ الطلب <ArrowLeft size={15}/></span></button>
        <button className="service-card" onClick={() => onStartConsultation('general')}><span className="service-icon blue"><MessageCircle/></span><b>استشارة عامة</b><p>اسأل خبيرًا عن أي موضوع يخص الهواتف واختيارها.</p><span className="service-link">ابدأ الاستشارة <ArrowLeft size={15}/></span></button>
        <button className="service-card" onClick={() => go('messages')}><span className="service-icon blue"><MessageCircle/></span><b>تابع استشاراتك</b><p>{active ? `عندك ${active} استشارة قيد المتابعة.` : 'كل طلباتك ورسائلك في مكان واحد.'}</p><span className="service-link">افتح استشاراتي <ArrowLeft size={15}/></span></button>
      </div>
      <section className="panel recent-panel"><PanelHeading title="آخر استشاراتك" action="عرض الكل" onAction={() => go('consultations')}/><ConsultationRows items={consultations.slice(0, 3)} onSelect={onSelect} onPay={onPay} audience="client"/></section>
    </div>
  );
}

export function ConsultationForm({ kind, setKind, form, setForm, onSubmit, error, setError }) {
  function update(key, value) { setForm(current => ({ ...current, [key]: value })); setError(''); }
  return (
    <div className="page-content narrow-page">
      <PageHeading title="استشارة جديدة" description="اكتب تفاصيل احتياجك عشان نوصلك بالخبير المناسب."/>
      <ValidatedForm className="panel consultation-form" onSubmit={onSubmit}>
        <div className="choice-grid">
          <button type="button" className={`choice-card ${kind === 'new' ? 'chosen' : ''}`} onClick={() => setKind('new')}><Smartphone/><span><b>موبايل جديد</b><small>ترشيح حسب الميزانية والاستخدام</small></span></button>
          <button type="button" className={`choice-card ${kind === 'used' ? 'chosen' : ''}`} onClick={() => setKind('used')}><Search/><span><b>موبايل مستعمل</b><small>تقييم سعر وحالة جهاز</small></span></button>
          <button type="button" className={`choice-card ${kind === 'general' ? 'chosen' : ''}`} onClick={() => setKind('general')}><MessageCircle/><span><b>استشارة عامة</b><small>اسأل عن أي موضوع</small></span></button>
        </div>
        {kind === 'new' ? <>
          <FormField label="الميزانية المتوقعة" hint="بالجنيه المصري"><input type="number" min="1" max="100000000" step="1" inputMode="numeric" value={form.budget} onChange={event => update('budget', event.target.value)} placeholder="مثال: 20000" required/></FormField>
          <FormField label="طريقة الاستخدام"><select value={form.use} onChange={event => update('use', event.target.value)} required><option value="">اختار الاستخدام الأساسي</option><option>تصوير ومحتوى</option><option>ألعاب وأداء</option><option>استخدام يومي وبطارية</option><option>شغل ودراسة</option><option>استخدام عام</option></select></FormField>
          <FormField label="تفاصيل إضافية"><textarea rows={4} maxLength={2000} value={form.details} onChange={event => update('details', event.target.value)} placeholder="اكتب أي تفاصيل تساعد الخبير..."/></FormField>
        </> : kind === 'used' ? <>
          <FormField label="موديل الموبايل"><input maxLength={100} value={form.model} onChange={event => update('model', event.target.value)} placeholder="الشركة والموديل" required/></FormField>
          <FormField label="السعر المطلوب" hint="بالجنيه المصري"><input type="number" min="1" max="100000000" step="1" inputMode="numeric" value={form.askingPrice} onChange={event => update('askingPrice', event.target.value)} placeholder="بالجنيه المصري" required/></FormField>
          <FormField label="صور الجهاز" hint="من 1 إلى 5 صور JPG أو PNG أو WebP، حتى 5 ميجابايت للصورة"><input type="file" accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp" multiple required onChange={event => { const files = Array.from(event.target.files || []); update('photos', files); setError(files.length > MAX_CONSULTATION_PHOTOS ? 'يمكن رفع 5 صور كحد أقصى.' : ''); }}/>{form.photos.length > 0 && <small className="selected-file">تم اختيار {form.photos.length} صورة</small>}</FormField>
          <FormField label="حالة الجهاز"><input maxLength={2000} value={form.condition} onChange={event => update('condition', event.target.value)} placeholder="الحالة الظاهرية أو أي عيوب"/></FormField>
          <FormField label="تفاصيل إضافية"><textarea rows={4} maxLength={2000} value={form.details} onChange={event => update('details', event.target.value)} placeholder="اكتب أي تفاصيل تساعد الخبير..."/></FormField>
        </> : <>
          <FormField label="موضوع الاستشارة"><input maxLength={2000} value={form.topic} onChange={event => update('topic', event.target.value)} placeholder="مثال: مقارنة بين موبايلين" required/></FormField>
          <FormField label="سؤالك وتفاصيل الاستشارة"><textarea rows={5} maxLength={2000} value={form.details} onChange={event => update('details', event.target.value)} placeholder="اكتب سؤالك وأي تفاصيل تساعد الخبير..." required/></FormField>
        </>}
        {error && <p className="form-error" role="alert">{error}</p>}
        <button className="button button-primary"><Plus size={17}/> إرسال الطلب واختيار خبير</button>
      </ValidatedForm>
    </div>
  );
}

export function ExpertSelection({ experts, query, setQuery, consultation, onChoose, onBack }) {
  return (
    <div className="page-content">
      <PageHeading title="اختار خبيرك" description="شوف التخصص وسعر الاستشارة قبل ما تختار."/>
      {consultation && <div className="request-summary"><b>{consultation.title}</b><span>{consultation.budget ? `الميزانية ${consultation.budget} ج.م` : consultation.model || consultation.topic || 'استشارة عامة'}</span></div>}
      <div className="toolbar"><label className="search-field"><Search size={17}/><input value={query} onChange={event => setQuery(event.target.value)} placeholder="ابحث بالاسم أو التخصص"/></label><button className="button button-quiet" onClick={onBack}>استشاراتي</button></div>
      {experts.length ? <div className="expert-grid">{experts.map(expert => <article className="expert-card" key={expert.id}><div className="expert-head"><span className="expert-avatar">{initialOf(expert.name)}</span><span><b>{expert.name}</b><small>{expert.specialty || 'خبير هواتف'}</small></span><BadgeCheck size={18}/></div>{expert.capabilities && <p>{expert.capabilities}</p>}<div className="expert-meta"><span><Star size={15}/>{expert.rating ? Number(expert.rating).toFixed(1) : 'جديد'} {expert.reviews ? `(${expert.reviews})` : ''}</span><b>{Number(expert.price) || 0} ج.م <small>للاستشارة</small></b></div><button className="button button-primary full-width" disabled={!consultation} onClick={() => onChoose(expert)}>{consultation ? 'اختار الخبير' : 'ابدأ بطلب استشارة'}</button></article>)}</div> : <EmptyState title="مفيش خبراء متاحين حاليًا" description="لما يتسجل خبراء في المنصة هيظهروا هنا مع تخصصاتهم وأسعارهم." action={onBack} actionText="العودة للاستشارات"/>}
    </div>
  );
}

export function ConsultationList({
  title, consultations, onSelect, onNew, onComplete, onRequestCompletion,
  onConfirmCompletion, onRejectCompletion, onPay, onRate, audience
}) {
  const emptyDescription = audience === 'expert'
    ? 'الاستشارات المسندة إليك ستظهر هنا.'
    : 'ابدأ بطلب جديد وهيظهر هنا لما يتسجل.';
  return <div className="page-content"><PageHeading title={title} description="تابع حالة الاستشارات وتفاصيلها."/><div className="panel"><ConsultationRows
    items={consultations}
    onSelect={onSelect}
    emptyAction={onNew}
    emptyActionText={audience === 'client' ? 'استشارة جديدة' : undefined}
    emptyDescription={emptyDescription}
    onComplete={onComplete}
    onRequestCompletion={onRequestCompletion}
    onConfirmCompletion={onConfirmCompletion}
    onRejectCompletion={onRejectCompletion}
    onPay={onPay}
    onRate={onRate}
    audience={audience}
  /></div></div>;
}

export function ConsultationRows({
  items, onSelect, emptyAction, emptyActionText, emptyDescription = 'ستظهر الاستشارات هنا عند توفرها.',
  onComplete, onRequestCompletion, onConfirmCompletion, onRejectCompletion, onPay, onRate, audience
}: {
  items: ConsultationRecord[];
  onSelect: (item: ConsultationRecord) => void;
  emptyAction?: () => void;
  emptyActionText?: string;
  emptyDescription?: string;
  onComplete?: (item: ConsultationRecord) => void;
  onRequestCompletion?: (item: ConsultationRecord) => void;
  onConfirmCompletion?: (item: ConsultationRecord) => void;
  onRejectCompletion?: (item: ConsultationRecord) => void;
  onPay?: (item: ConsultationRecord) => void;
  onRate?: (item: ConsultationRecord) => void;
  audience?: UserRole;
}) {
  if (!items.length) return <EmptyState title="مفيش استشارات لسه" description={emptyDescription} action={emptyAction} actionText={emptyActionText}/>;
  return <div className="consultation-list">{items.map(item => {
    const paymentExpired = isPaymentExpired(item);
    return <div className="consultation-item" key={item.id}><button className="consultation-row" onClick={() => onSelect(item)}><span className={`consultation-icon ${item.type === 'used' ? 'amber' : ''}`}>{item.type === 'used' ? <Search/> : item.type === 'general' ? <MessageCircle/> : <Smartphone/>}</span><span className="consultation-copy"><b>{item.title}</b><small>{item.expertName || 'بانتظار اختيار خبير'}{formatDate(item.createdAt) ? ` · ${formatDate(item.createdAt)}` : ''}</small></span><span className="status-tag">{item.status}</span><ChevronLeft size={18}/></button>
      {onComplete && item.status === 'نشطة' && <button className="inline-action" onClick={() => onComplete(item)}>إنهاء الاستشارة</button>}
      {onPay && item.status === 'بانتظار دفع العميل' && <button className="inline-action payment-action" onClick={() => onPay(item)}>{`ادفع الآن · ${formatMoney(item.expertPrice, item.currency || 'EGP')}`}</button>}
      {onRequestCompletion && item.status === 'نشطة' && <button className="inline-action" onClick={() => onRequestCompletion(item)}>طلب إنهاء الاستشارة</button>}
      {onConfirmCompletion && item.status === 'بانتظار تأكيد العميل' && <div className="inline-actions"><button className="inline-action" onClick={() => onConfirmCompletion(item)}>تأكيد إنهاء الاستشارة</button><button className="inline-action" onClick={() => onRejectCompletion(item)}>متابعة المحادثة</button></div>}
      {item.status === 'بانتظار تأكيد العميل' && audience === 'expert' && <small className="completion-note">بانتظار تأكيد العميل على إنهاء الاستشارة.</small>}
      {onRate && item.status === 'مكتملة' && !item.rated && item.expertId && <button className="inline-action" onClick={() => onRate(item)}>تقييم الخبير</button>}
    </div>;
  })}</div>;
}

export function RatingDialog({ consultation, value, setValue, onSubmit, onClose }) {
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><ValidatedForm className="modal-card" onSubmit={onSubmit}><button type="button" className="modal-close" onClick={onClose} aria-label="إغلاق"><X/></button><span className="eyebrow">رأيك يهمنا</span><h2>قيّم {consultation.expertName}</h2><p>تقييمك يساعد العملاء في اختيار الخبير المناسب.</p><FormField label="التقييم من ١ إلى ٥"><select value={value} onChange={event => setValue(event.target.value)}><option value="5">٥ — ممتاز</option><option value="4">٤ — جيد جدًا</option><option value="3">٣ — جيد</option><option value="2">٢ — مقبول</option><option value="1">١ — يحتاج تحسين</option></select></FormField><button className="button button-primary full-width"><Star size={16}/> إرسال التقييم</button></ValidatedForm></div>;
}

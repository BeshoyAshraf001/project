import { useEffect, useRef, useState } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import type { AppSession, ConsultationRecord, ExpertApplication, ExpertRecord, PaymentRecord, ApplicationStatus } from '../../types';
import { dataApi } from '../../services/dataApi';
import { API_BASE_URL, CONSULTATION_INACTIVITY_MS, EXPERT_ASSESSMENT_QUESTION, MAX_CHAT_ATTACHMENT_SIZE, MAX_CV_SIZE, MAX_PROOF_SIZE, SESSION_EXPIRED_EVENT } from '../../config';
import { EmptyState, FieldValidationMessage, FormField, PageHeading, PanelHeading, PaymentReadinessNotice, StatCard, ValidatedForm } from '../common';
import { canReadConsultationChat, canSendConsultationChat, formatDate, formatDuration, formatMoney, getPaymentDeadline, initialOf } from '../../utils/presentation';
import { ConsultationRows } from '../client/ClientPages';
import { Activity, ArrowLeft, BadgeCheck, Check, ChevronLeft, FileText, ImagePlus, LogOut, MessageCircle, Mic, Plus, Search, Send, ShieldCheck, Smartphone, Star, Trash2, User, Wallet, X, Zap } from 'lucide-react';
export function ExpertProfile({ form, setForm, onSubmit, saving }) {
  function update(key, value) { setForm(current => ({ ...current, [key]: value })); }
  return (
    <div className="page-content narrow-page">
      <PageHeading title="ملفي المهني" description="حدّث تخصصك وخدماتك. سعر الاستشارة يحدده المسؤول."/>
      <ValidatedForm className="panel consultation-form" onSubmit={onSubmit}>
        <FormField label="التخصص">
          <input required value={form.specialty} onChange={event => update('specialty', event.target.value)} placeholder="مثال: تقييم الهواتف المستعملة"/>
        </FormField>
        <FormField label="الإمكانيات والخدمات">
          <textarea rows={4} value={form.capabilities} onChange={event => update('capabilities', event.target.value)} placeholder="اكتب أنواع الأجهزة أو الخدمات التي تستطيع مساعدة العملاء فيها"/>
        </FormField>
        <button className="button button-primary" disabled={saving}>{saving ? 'جارٍ حفظ التعديلات...' : 'حفظ الملف المهني'}</button>
      </ValidatedForm>
    </div>
  );
}

export function Messages({ consultations, messages, selected, session, text, setText, onSelect, onSubmit, onPay, onCancelChat, onEndChat, onRefresh, onNew, onRealtimeMessage }) {
  const chatReadable = canReadConsultationChat(selected);
  const conversationOpen = canSendConsultationChat(selected);
  const thread = selected && chatReadable
    ? messages
        .filter(message => message.consultationId === selected.id)
        .sort((a, b) => Date.parse(a.createdAt || '') - Date.parse(b.createdAt || ''))
    : [];
  const [attachment, setAttachment] = useState(null);
  const [mediaError, setMediaError] = useState('');
  const [recording, setRecording] = useState(false);
  const [mediaUrls, setMediaUrls] = useState({});
  const [now, setNow] = useState(Date.now());
  const fileInput = useRef(null);
  const recorder = useRef(null);
  const mediaStream = useRef(null);
  const attachmentLimit = MAX_CHAT_ATTACHMENT_SIZE;
  const paymentPending = Boolean(selected?.expertId)
    && Number(selected?.expertPrice) > 0
    && selected?.paymentStatus !== 'paid';
  const paymentActionAvailable = selected?.status === 'بانتظار دفع العميل';
  const paymentDeadline = getPaymentDeadline(selected);
  const paymentRemaining = paymentActionAvailable && paymentDeadline ? Math.max(0, paymentDeadline - now) : null;
  const mediaSignature = chatReadable ? messages
    .filter(message => message.consultationId === selected?.id && message.mediaUrl)
    .map(message => `${message.id}:${message.mediaUrl}`).join('|') : '';
  const expiryBase = Date.parse(selected?.lastActivityAt || selected?.acceptedAt || selected?.createdAt || '');
  const remaining = chatReadable && Number.isFinite(expiryBase) && ['نشطة', 'بانتظار تأكيد العميل'].includes(selected?.status)
    ? Math.max(0, Math.min(CONSULTATION_INACTIVITY_MS, CONSULTATION_INACTIVITY_MS - (now - expiryBase)))
    : null;

  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(timer);
  }, []);

  useEffect(() => setNow(Date.now()), [selected?.id, selected?.status, selected?.paymentExpiresAt, selected?.lastActivityAt]);

  useEffect(() => {
    if (!API_BASE_URL || !session.token || !selected?.id || !chatReadable) return undefined;
    let active = true;
    const connection = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/consultation-chat`, { accessTokenFactory: () => session.token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Error)
      .build();
    connection.on('ReceiveMessage', message => onRealtimeMessage?.(message));
    connection.start()
      .then(() => active ? connection.invoke('JoinConsultation', selected.id) : undefined)
      .catch(() => {});
    return () => {
      active = false;
      connection.stop();
    };
  }, [session.token, selected?.id, chatReadable]);

  useEffect(() => {
    if (!API_BASE_URL || !session.token || !mediaSignature || !chatReadable) {
      setMediaUrls({});
      return undefined;
    }
    let active = true;
    const objectUrls = [];
    const mediaMessages = messages.filter(message => message.consultationId === selected?.id && message.mediaUrl);
    Promise.all(mediaMessages.map(async message => {
      try {
        const response = await fetch(new URL(message.mediaUrl, API_BASE_URL), {
          headers: { Authorization: `Bearer ${session.token}` }
        });
        if (response.status === 401) window.dispatchEvent(new Event(SESSION_EXPIRED_EVENT));
        if (!response.ok) return null;
        const objectUrl = URL.createObjectURL(await response.blob());
        objectUrls.push(objectUrl);
        return [message.id, objectUrl];
      } catch {
        return null;
      }
    })).then(items => {
      if (active) setMediaUrls(Object.fromEntries(items.filter(Boolean)));
    });
    return () => {
      active = false;
      objectUrls.forEach(url => URL.revokeObjectURL(url));
    };
  }, [mediaSignature, session.token, selected?.id, chatReadable]);

  useEffect(() => () => {
    if (recorder.current?.state === 'recording') recorder.current.stop();
    mediaStream.current?.getTracks().forEach(track => track.stop());
  }, []);

  function chooseImage(event) {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (!file) return;
    if (!file.type.startsWith('image/')) {
      setMediaError('اختار ملف صورة صالح.');
      return;
    }
    if (file.size > attachmentLimit) {
      setMediaError(`حجم الصورة يجب ألا يتجاوز ${attachmentLimit / 1024 / 1024} ميجابايت.`);
      return;
    }
    setMediaError('');
    setAttachment(file);
  }

  async function toggleRecording() {
    setMediaError('');
    if (recording) {
      recorder.current?.stop();
      return;
    }
    if (!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder) {
      setMediaError('تسجيل الصوت غير مدعوم في هذا المتصفح.');
      return;
    }
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      mediaStream.current = stream;
      const activeRecorder = new MediaRecorder(stream);
      const chunks = [];
      activeRecorder.ondataavailable = event => {
        if (event.data.size) chunks.push(event.data);
      };
      activeRecorder.onerror = () => setMediaError('تعذر تسجيل الصوت. حاول مرة أخرى.');
      activeRecorder.onstop = () => {
        stream.getTracks().forEach(track => track.stop());
        mediaStream.current = null;
        setRecording(false);
        const type = activeRecorder.mimeType || chunks[0]?.type || 'audio/webm';
        const blob = new Blob(chunks, { type });
        if (!blob.size) {
          setMediaError('التسجيل الصوتي فارغ. حاول مرة أخرى.');
          return;
        }
        if (blob.size > attachmentLimit) {
          setMediaError(`حجم التسجيل الصوتي يجب ألا يتجاوز ${attachmentLimit / 1024 / 1024} ميجابايت.`);
          return;
        }
        const extension = type.includes('ogg') ? 'ogg' : type.includes('mp4') ? 'm4a' : 'webm';
        setAttachment(new File([blob], `voice-message-${Date.now()}.${extension}`, { type }));
      };
      recorder.current = activeRecorder;
      activeRecorder.start();
      setRecording(true);
    } catch {
      mediaStream.current?.getTracks().forEach(track => track.stop());
      mediaStream.current = null;
      setMediaError('لم نتمكن من استخدام الميكروفون. تحقق من الأذونات وحاول مرة أخرى.');
    }
  }

  async function submitMessage(event) {
    const sent = await onSubmit(event, attachment);
    if (sent) {
      setAttachment(null);
      setMediaError('');
    }
  }

  return (
    <div className="page-content">
      <PageHeading title="المحادثات" description="رسائلك مرتبطة بطلب الاستشارة والخبير المختار."/>
      {consultations.length ? <div className="messages-layout">
        <aside className="thread-list"><h3>استشاراتك</h3>{consultations.map(item => <button key={item.id} className={`thread-item ${selected?.id === item.id ? 'selected' : ''}`} onClick={() => onSelect(item.id)}><span className="avatar">{initialOf(item.expertName || 'خ')}</span><span><b>{item.expertName || 'الخبير'}</b><small>{item.title}</small></span></button>)}</aside>
        <section className="chat-panel">
          <header>
            <span className="avatar">{initialOf(selected?.expertName || 'خ')}</span>
            <span><b>{selected?.expertName || 'محادثة الاستشارة'}</b><small>{selected?.title}</small></span>
            {selected && !['مكتملة', 'ملغاة', 'مرفوضة'].includes(selected.status) && conversationOpen && onEndChat && (
              <div className="chat-header-actions" style={{ marginInlineStart: 'auto', display: 'flex', gap: '8px' }}>
                <button type="button" className="button button-secondary" onClick={() => onEndChat(selected)}>
                  {session.role === 'client' ? 'إنهاء الشات' : 'طلب إنهاء الشات'}
                </button>
              </div>
            )}
          </header>
          {paymentPending && <div className="payment-required-notice"><b>{paymentActionAvailable ? 'الاستشارة جاهزة بعد الدفع' : 'المحادثة مغلقة حتى تأكيد الدفع'}</b><span>{paymentActionAvailable ? 'لن تبدأ المحادثة أو مهلة الاستشارة حتى يؤكد الخادم نجاح الدفع عبر Paymob.' : 'ابدأ المحادثة بعد قبول الخبير وتأكيد الدفع من الخادم.'}</span>{paymentRemaining !== null && <small>{paymentRemaining ? `مهلة الدفع المتبقية ${formatDuration(paymentRemaining)}` : 'انتهت جلسة الدفع السابقة. يمكنك بدء جلسة جديدة.'}</small>}{paymentActionAvailable && session.role === 'client' && <button className="button button-primary" onClick={() => onPay?.(selected)}>{paymentRemaining === 0 ? 'إعادة فتح الدفع' : `الدفع عبر Paymob · ${formatMoney(selected.expertPrice, selected.currency || 'EGP')}`}</button>}</div>}
          {remaining !== null && <div className="chat-expiry" role="status">تنتهي الاستشارة تلقائيًا بعد 24 ساعة من آخر رسالة · المتبقي {formatDuration(remaining)}</div>}
          {selected?.status === 'بانتظار تأكيد العميل' && <div className="chat-expiry">الخبير طلب إنهاء الاستشارة؛ يمكنك تأكيد الإنهاء أو متابعة المحادثة من صفحة الاستشارات.</div>}
          <div className="chat-messages">{thread.length ? thread.map(message => <div key={message.id} className={`chat-bubble ${message.senderId === session.id || message.senderId === session.email ? 'mine' : ''}`}>
            <b>{message.senderName}</b>
            {message.text && <span className="chat-message-text">{message.text}</span>}
            {message.mediaType?.startsWith('image/') && mediaUrls[message.id] && <img className="chat-image" src={mediaUrls[message.id]} alt={message.mediaName || 'صورة مرفقة'}/>}
            {message.mediaType?.startsWith('audio/') && mediaUrls[message.id] && <audio className="chat-audio" controls src={mediaUrls[message.id]}>المتصفح لا يدعم تشغيل الصوت.</audio>}
            {message.mediaUrl && <small className="chat-media-name">{message.mediaName}</small>}
            <small>{formatDate(message.createdAt, true)}</small>
          </div>) : paymentPending ? <EmptyState title="المحادثة بانتظار الدفع" description="هتبدأ المحادثة بعد تأكيد دفع الاستشارة من الخادم."/> : !chatReadable ? <EmptyState title="المحادثة لم تبدأ بعد" description="ستظهر الرسائل بعد تفعيل الاستشارة."/> : <EmptyState title="ابدأ المحادثة" description="لسه مفيش رسائل في الاستشارة دي. اكتب رسالتك هنا."/>}</div>
          {conversationOpen ? <ValidatedForm className="chat-compose" onSubmit={submitMessage}>
            <input ref={fileInput} className="visually-hidden" type="file" accept="image/*" onChange={chooseImage} aria-label="اختيار صورة"/>
            <button type="button" className="chat-media-button" onClick={() => fileInput.current?.click()} aria-label="إرفاق صورة" title="إرفاق صورة"><ImagePlus size={19}/></button>
            <button type="button" className={`chat-media-button ${recording ? 'recording' : ''}`} onClick={toggleRecording} aria-label={recording ? 'إيقاف التسجيل' : 'تسجيل صوتي'} title={recording ? 'إيقاف التسجيل' : 'تسجيل صوتي'}><Mic size={19}/></button>
            <input data-validation-key="نص الرسالة" value={text} onChange={event => setText(event.target.value)} placeholder="اكتب رسالة أو أرفق صورة/تسجيل..." aria-label="نص الرسالة" required={!attachment}/>
            <FieldValidationMessage field="نص الرسالة"/>
            <button className="button button-primary" disabled={!text.trim() && !attachment} aria-label="إرسال الرسالة"><Send size={17}/></button>
            <small className="chat-media-hint">حد المرفق {attachmentLimit / 1024 / 1024} ميجابايت</small>
            {attachment && <div className="chat-attachment"><span>{attachment.type.startsWith('image/') ? 'صورة' : 'تسجيل صوتي'}: {attachment.name}</span><button type="button" onClick={() => setAttachment(null)} aria-label="إزالة المرفق"><X size={15}/></button></div>}
            {recording && <span className="recording-label">جارٍ التسجيل... اضغط الميكروفون للإيقاف</span>}
            {mediaError && <span className="chat-media-error" role="alert">{mediaError}</span>}
          </ValidatedForm> : paymentPending ? <div className="chat-closed">المحادثة ستُفتح بعد تأكيد الدفع من الخادم.</div> : !chatReadable ? <div className="chat-closed">المحادثة مغلقة حتى تفعيل الاستشارة.</div> : <div className="chat-closed">انتهت هذه الاستشارة. يمكنك الرجوع للمحادثة وقراءة الرسائل السابقة.</div>}
        </section>
      </div> : <div className="panel"><EmptyState title={session.role === 'expert' ? 'مفيش محادثات متاحة' : 'مفيش محادثات مرتبطة باستشاراتك'} description={session.role === 'expert' ? 'المحادثات المرتبطة بالاستشارات المسندة إليك ستظهر هنا.' : 'اختار خبير في طلبك، وبعدها هتقدر تبعتله رسالة.'} action={onNew} actionText={session.role === 'client' ? 'استشارة جديدة' : undefined}/></div>}
    </div>
  );
}

export function ExpertHome({ session, expert, consultations, go }) {
  const pending = consultations.filter(item => item.status === 'بانتظار رد الخبير').length;
  const awaitingPayment = consultations.filter(item => item.status === 'بانتظار دفع العميل').length;
  const active = consultations.filter(item => ['نشطة', 'بانتظار تأكيد العميل'].includes(item.status)).length;
  const consultationPrice = !expert ? 'غير محدد'
    : expert.requiresPricing ? 'يحدده المسؤول'
      : `${Number(expert.price) || 0} ج.م`;
  return <div className="page-content">
    <PageHeading title={`أهلًا ${session.name}`} description="تابع الطلبات اللي وصلتك واستشاراتك الحالية."/>
    <div className="stats-grid"><StatCard label="طلبات جديدة" value={pending} icon={<FileText/>}/><StatCard label="بانتظار دفع العميل" value={awaitingPayment} icon={<Wallet/>}/><StatCard label="استشارات نشطة" value={active} icon={<MessageCircle/>}/><StatCard label="سعر الاستشارة" value={consultationPrice} icon={<Wallet/>}/></div>
    <section className="panel recent-panel"><PanelHeading title="طلبات تحتاج ردك" action="كل الطلبات" onAction={() => go('inbox')}/><ConsultationRows items={consultations.slice(0, 4)} emptyDescription="الطلبات الموجهة إليك ستظهر هنا." onSelect={item => { if (item.status === 'بانتظار رد الخبير') go('inbox'); else go('expertConsultations'); }}/></section>
  </div>;
}

export function ExpertInbox({ session, consultations, onAccept, onMessage }) {
  const [attachmentUrls, setAttachmentUrls] = useState<Record<string, string>>({});
  const attachments = consultations.flatMap(item => (item.attachments || []).map(attachment => ({ consultationId: item.id, attachment })));
  const attachmentSignature = attachments.map(({ consultationId, attachment }) => `${consultationId}:${attachment.id}`).join('|');
  useEffect(() => {
    let active = true;
    const urls: string[] = [];
    Promise.all(attachments.map(async ({ consultationId, attachment }) => {
      try {
        const url = await dataApi.getConsultationAttachment(consultationId, attachment.id, session);
        if (!url) return null;
        if (!active) {
          URL.revokeObjectURL(url);
          return null;
        }
        urls.push(url);
        return [`${consultationId}:${attachment.id}`, url] as const;
      } catch {
        return null;
      }
    })).then(results => {
      if (active) setAttachmentUrls(Object.fromEntries(results.filter(Boolean)));
    });
    return () => {
      active = false;
      urls.forEach(URL.revokeObjectURL);
    };
  }, [attachmentSignature, session.token]);
  return <div className="page-content">
    <PageHeading title="الطلبات الواردة" description="راجع تفاصيل الطلب وصور الجهاز قبل القبول."/>
    <div className="panel">
      {consultations.length ? consultations.map(item => <article className="inbox-row" key={item.id}>
        <div>
          <b>{item.title}</b>
          <p>{item.details || 'لم يضف العميل تفاصيل أخرى.'}</p>
          <small>{item.clientName} · {item.budget ? `${item.budget} ج.م` : item.model}</small>
          {item.attachments?.length ? <div className="inbox-attachments">
            <b>صور الجهاز</b>
            {item.attachments.map(attachment => {
              const href = attachmentUrls[`${item.id}:${attachment.id}`];
              return href ? <a key={attachment.id} href={href} target="_blank" rel="noopener noreferrer" download={attachment.fileName}>{attachment.fileName}</a> : null;
            })}
          </div> : null}
        </div>
        <div className="row-actions">
          <button className="button button-primary" onClick={() => onAccept(item)}>قبول الاستشارة</button>
          <button className="button button-quiet" onClick={() => onMessage(item)}>فتح المحادثة</button>
        </div>
      </article>) : <EmptyState title="مفيش طلبات جديدة" description="الطلبات الموجهة ليك هتظهر هنا."/>}
    </div>
  </div>;
}

export function ExpertApplicationGate({ session, application, onSubmit, onLogout, onReapply, onRefresh, refreshing, submitting, error, setError }) {
  if (application?.status === 'pending') {
    return <ApplicationStatusPage
      title="طلبك قيد المراجعة"
      description="وصلنا طلب انضمامك، هنحدّث حالة الطلب هنا بعد اتخاذ القرار."
      status="قيد المراجعة"
      onLogout={onLogout}
      onRefresh={onRefresh}
      refreshing={refreshing}
      error={error}
    />;
  }
  if (application?.status === 'rejected') {
    return <ApplicationStatusPage
      title="لم يتم قبول طلبك"
      description={application.rejectionReason || 'راجع بياناتك، ويمكنك تقديم طلب جديد بالمعلومات المطلوبة.'}
      status="غير مقبول"
      onLogout={onLogout}
      onReapply={onReapply}
    />;
  }
  return <ExpertApplicationForm
    session={session}
    onSubmit={onSubmit}
    onLogout={onLogout}
    submitting={submitting}
    error={error}
    setError={setError}
  />;
}

export function ApplicationStatusPage({ title, description, status, onLogout, onReapply, onRefresh, refreshing, error }: {
  title: string;
  description: string;
  status: string;
  onLogout: () => void;
  onReapply?: () => void;
  onRefresh?: () => void;
  refreshing?: boolean;
  error?: string;
}) {
  return <div className="auth-page application-status-page">
    <section className="auth-hero">
      <div className="brand auth-brand"><span className="brand-mark"><Smartphone size={22}/></span><span>Mobile Advisor</span></div>
      <div className="auth-pitch"><span className="eyebrow"><ShieldCheck size={16}/> طلب الانضمام</span><h1>{title}</h1><p>{description}</p></div>
    </section>
    <section className="auth-side"><div className="auth-card application-status-card">
      <span className="eyebrow">حالة الطلب</span><h2>{status}</h2><p>{description}</p>
      {error && <p className="form-error" role="alert">{error}</p>}
      {onRefresh && <button type="button" className="button button-primary full-width" onClick={onRefresh} disabled={refreshing}>{refreshing ? 'جاري التحديث...' : 'تحديث حالة الطلب'}</button>}
      {onReapply && <button type="button" className="button button-primary full-width" onClick={onReapply}>تقديم طلب جديد</button>}
      <button type="button" className="button button-quiet application-logout" onClick={onLogout}><LogOut size={16}/> تسجيل الخروج</button>
    </div></section>
  </div>;
}

export function ExpertApplicationForm({ session, onSubmit, onLogout, submitting, error, setError }) {
  const [form, setForm] = useState({
    specialty: '',
    yearsExperience: '',
    capabilities: '',
    questionAnswer: ''
  });
  const [cvFile, setCvFile] = useState(null);
  const [proofFile, setProofFile] = useState(null);

  function update(key, value) {
    setForm(current => ({ ...current, [key]: value }));
    setError('');
  }

  function handleSubmit(event) {
    event.preventDefault();
    if (!cvFile) {
      setError('ارفع السيرة الذاتية عشان نقدر نراجع طلبك.');
      return;
    }
    if (form.questionAnswer.trim().length < 80) {
      setError('اكتب إجابة تفصيلية لا تقل عن 80 حرفًا على سؤال التقييم.');
      return;
    }
    onSubmit({ ...form, questionAnswer: form.questionAnswer.trim() }, cvFile, proofFile);
  }

  function selectCv(event) {
    const file = event.target.files?.[0] || null;
    setError('');
    if (!file) {
      setCvFile(null);
      return;
    }
    const extension = file.name.split('.').pop()?.toLowerCase();
    if (!['pdf', 'doc', 'docx'].includes(extension)) {
      event.target.value = '';
      setCvFile(null);
      setError('صيغة السيرة الذاتية يجب أن تكون PDF أو DOC أو DOCX.');
      return;
    }
    if (file.size > MAX_CV_SIZE) {
      event.target.value = '';
      setCvFile(null);
      setError('الحد الأقصى لحجم السيرة الذاتية 2 ميجابايت.');
      return;
    }
    setCvFile(file);
  }

  function selectProof(event) {
    const file = event.target.files?.[0] || null;
    setError('');
    if (!file) {
      setProofFile(null);
      return;
    }
    const extension = file.name.split('.').pop()?.toLowerCase();
    if (!['pdf', 'doc', 'docx', 'jpg', 'jpeg', 'png'].includes(extension)) {
      event.target.value = '';
      setProofFile(null);
      setError('صيغة ملف الشهادة أو الأعمال يجب أن تكون PDF أو DOC أو DOCX أو JPG أو PNG.');
      return;
    }
    if (file.size > MAX_PROOF_SIZE) {
      event.target.value = '';
      setProofFile(null);
      setError('الحد الأقصى لحجم ملف الشهادة أو الأعمال 1 ميجابايت.');
      return;
    }
    setProofFile(file);
  }

  return <div className="page-content narrow-page expert-application-page">
    <PageHeading title={`قدّم طلبك كخبير يا ${session.name}`} description="جاوب على سؤال التقييم، اكتب بيانات خبرتك، وارفع سيرتك الذاتية. مش هتظهر للعملاء إلا بعد مراجعة المسؤول."/>
    <button className="button button-quiet application-logout" onClick={onLogout}><LogOut size={16}/> تسجيل الخروج</button>
    <ValidatedForm className="panel application-form" onSubmit={handleSubmit}>
      <section className="assessment-question">
        <span className="eyebrow"><Zap size={15}/> سؤال التقييم</span>
        <h3>{EXPERT_ASSESSMENT_QUESTION}</h3>
        <FormField label="إجابتك" hint="اكتب 80 حرفًا على الأقل">
          <textarea rows={6} minLength={80} value={form.questionAnswer} onChange={event => update('questionAnswer', event.target.value)} placeholder="اشرح كيف ستفهم احتياج العميل، وتقارن الأجهزة، وتقدم ترشيحًا مناسبًا..." required/>
        </FormField>
      </section>
      <div className="application-details">
        <FormField label="التخصص"><input value={form.specialty} onChange={event => update('specialty', event.target.value)} placeholder="مثال: ترشيح أجهزة للألعاب" required/></FormField>
        <FormField label="سنوات الخبرة"><input type="number" min="0" step="1" value={form.yearsExperience} onChange={event => update('yearsExperience', event.target.value)} placeholder="عدد السنوات" required/></FormField>
        <FormField label="الخبرات والخدمات"><textarea rows={4} value={form.capabilities} onChange={event => update('capabilities', event.target.value)} placeholder="اكتب المجالات والخدمات اللي تقدر تساعد العملاء فيها..." required/></FormField>
        <FormField label="شهادة أو ملف أعمال" hint="اختياري · PDF أو DOC أو DOCX أو JPG أو PNG · بحد أقصى 1 ميجابايت">
          <input type="file" accept=".pdf,.doc,.docx,.jpg,.jpeg,.png,application/pdf,application/msword,application/vnd.openxmlformats-officedocument.wordprocessingml.document,image/jpeg,image/png" onChange={selectProof}/>
          {proofFile && <small className="selected-file">{proofFile.name}</small>}
        </FormField>
        <FormField label="السيرة الذاتية" hint="إلزامي · PDF أو DOC أو DOCX · بحد أقصى 2 ميجابايت">
          <input type="file" accept=".pdf,.doc,.docx,application/pdf,application/msword,application/vnd.openxmlformats-officedocument.wordprocessingml.document" onChange={selectCv} required/>
          {cvFile && <small className="selected-file">{cvFile.name}</small>}
        </FormField>
      </div>
      {error && <p className="form-error" role="alert">{error}</p>}
      <button className="button button-primary" disabled={submitting}>{submitting ? 'جاري إرسال الطلب...' : 'إرسال الطلب للمراجعة'}<ArrowLeft size={17}/></button>
    </ValidatedForm>
  </div>;
}

import { useEffect, useMemo, useRef, useState } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { Navigate, Route, Routes, useLocation, useNavigate } from 'react-router-dom';
import type { AppSession, AppWorkspace, ChatMessage, ConsultationKind, ConsultationRecord, CreateConsultationPayload, ExpertRecord, ExpertApplication, PaymentRecord, UserRole, UserRecord, ApplicationStatus } from './types';
import type { Language } from './localization';
import type { CreateExpertInput, ExpertApplicationInput } from './services/dataApi';
import type { NavigationItem } from './components/common';
import { dataApi } from './services/dataApi';
import { API_BASE_URL, CONSULTATION_INACTIVITY_MS, EMPTY_STATE, MAX_CHAT_ATTACHMENT_SIZE, MAX_CONSULTATION_PHOTO_SIZE, MAX_CONSULTATION_PHOTOS, PAYMENT_WINDOW_MS, PAGE_TITLES, SESSION_EXPIRED_EVENT } from './config';
import { AppPreferences, AppShellBoundary } from './components/Preferences';
import { AccountDetails, EmptyState, ErrorBanner, Sidebar } from './components/common';
import { AdminApp } from './components/admin/AdminPages';
import { ClientHome, ConsultationForm, ConsultationList, ExpertSelection, RatingDialog } from './components/client/ClientPages';
import { ExpertApplicationGate, ExpertHome, ExpertInbox, ExpertProfile, Messages } from './components/expert/ExpertPages';
import { ClientPayments, ExpertEarnings } from './components/FinancePages';
import { canSendConsultationChat, formatDuration, formatMoney, getPaymentDeadline, initialOf, isPaymentExpired, normalizePhone, paymentStatusLabel } from './utils/presentation';
import { CLIENT_ROUTE_ALIASES, ROLE_ROUTES } from './routing';
import { Activity, BadgeCheck, Check, ChevronLeft, FileText, Home, Menu, MessageCircle, Plus, Search, ShieldCheck, Smartphone, User, Users, Wallet, X } from 'lucide-react';
export function App({ session, onLogout, language, onLanguageChange, theme, onThemeChange }: {
  session: AppSession;
  onLogout: () => void;
  language: Language;
  onLanguageChange: (language: Language) => void;
  theme: 'light' | 'dark';
  onThemeChange: (theme: 'light' | 'dark') => void;
}) {
  const location = useLocation();
  const navigate = useNavigate();
  const [db, setDb] = useState<AppWorkspace>(EMPTY_STATE);
  const [loaded, setLoaded] = useState(false);
  const [mobileNav, setMobileNav] = useState(false);
  const [error, setError] = useState('');
  const [toast, setToast] = useState('');
  const [query, setQuery] = useState('');
  const [kind, setKind] = useState<ConsultationKind>('new');
  const [selectedId, setSelectedId] = useState('');
  const [messageText, setMessageText] = useState('');
  const [showExpertForm, setShowExpertForm] = useState(false);
  const [expertForm, setExpertForm] = useState({ name: '', email: '', phone: '', password: '', specialty: '', price: '' });
  const [expertProfileForm, setExpertProfileForm] = useState({ specialty: '', capabilities: '' });
  const [savingExpertProfile, setSavingExpertProfile] = useState(false);
  const [submittingApplication, setSubmittingApplication] = useState(false);
  const [resubmittingApplication, setResubmittingApplication] = useState(false);
  const [refreshingApplication, setRefreshingApplication] = useState(false);
  const [requestForm, setRequestForm] = useState({ budget: '', use: '', model: '', condition: '', askingPrice: '', topic: '', details: '', photos: [] as File[] });
  const [ratingTarget, setRatingTarget] = useState<ConsultationRecord | null>(null);
  const [ratingValue, setRatingValue] = useState('5');
  const expiringConsultations = useRef(new Set());
  const roleRoutes = ROLE_ROUTES[session.role];
  const homePage = session.role === 'admin' ? 'adminHome' : session.role === 'expert' ? 'expertHome' : 'home';
  const page = Object.entries(roleRoutes).find(([, path]) => path === location.pathname)?.[0] || homePage;
  const allowedPages = Object.keys(roleRoutes);

  useEffect(() => {
    let active = true;
    dataApi.loadWorkspace(session)
      .then(data => { if (active) { setDb({ ...EMPTY_STATE, ...data }); setLoaded(true); } })
      .catch(loadError => { if (active) { setError(loadError.message); setLoaded(true); } });
    return () => { active = false; };
  }, [session]);

  useEffect(() => {
    if (!API_BASE_URL || !session.token || session.role !== 'admin') return undefined;
    const timer = setInterval(() => {
      void refreshWorkspace({ silent: true });
    }, 5000);
    return () => clearInterval(timer);
  }, [session.role, session.token]);

  useEffect(() => {
    if (!API_BASE_URL || !session.token) return undefined;

    let active = true;
    let retryTimer: ReturnType<typeof setTimeout>;
    const connection = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/consultation-chat`, { accessTokenFactory: () => session.token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Error)
      .build();

    connection.on('ConsultationStatusChanged', receiveRealtimeStatus);
    connection.on('AdminDashboardUpdated', () => {
      if (active && session.role === 'admin') void refreshWorkspace({ silent: true });
    });
    connection.onreconnected(() => {
      if (active) void refreshWorkspace({ silent: session.role === 'admin' });
    });

    async function connect() {
      try {
        await connection.start();
      } catch (connectionError) {
        if (!active) return;
        if (connectionError?.statusCode === 401) {
          window.dispatchEvent(new Event(SESSION_EXPIRED_EVENT));
          return;
        }
        retryTimer = setTimeout(connect, 5000);
      }
    }

    connection.onclose(() => {
      if (active) retryTimer = setTimeout(connect, 5000);
    });
    void connect();

    return () => {
      active = false;
      clearTimeout(retryTimer);
      void connection.stop();
    };
  }, [session.role, session.token]);

  useEffect(() => {
    if (!loaded) return undefined;
    function closeExpiredConsultations() {
      const now = Date.now();
      db.consultations
        .filter(item => ['نشطة', 'بانتظار تأكيد العميل'].includes(item.status))
        .forEach(item => {
          const lastActivity = Date.parse(item.lastActivityAt || item.acceptedAt || item.createdAt);
          if (!Number.isFinite(lastActivity) || now - lastActivity < CONSULTATION_INACTIVITY_MS
            || expiringConsultations.current.has(item.id)) return;
          expiringConsultations.current.add(item.id);
          changeConsultation(item, {
            status: 'مكتملة',
            completedAt: new Date(now).toISOString(),
            completionReason: 'inactive'
          }).finally(() => expiringConsultations.current.delete(item.id));
        });
    }
    closeExpiredConsultations();
    const timer = setInterval(closeExpiredConsultations, 30000);
    return () => clearInterval(timer);
  }, [db.consultations, loaded]);

  useEffect(() => {
    if (!toast) return undefined;
    const timer = setTimeout(() => setToast(''), 2800);
    return () => clearTimeout(timer);
  }, [toast]);

  useEffect(() => {
    const query = new URLSearchParams(location.search);
    const paymobSuccess = query.get('success');
    const paymobPending = query.get('pending');
    const paymentResult = query.get('payment') || (paymobSuccess !== null
      ? paymobPending === 'true' ? 'pending' : paymobSuccess === 'true' ? 'success' : 'failed'
      : null);
    if (!paymentResult) return;

    const consultationId = query.get('consultationId') || query.get('merchant_order_id');

    window.history.replaceState(window.history.state, '', `${location.pathname}${location.hash}`);
    notify(paymentResult === 'success'
      ? 'وصلنا رد Paymob؛ جارٍ التحقق من تأكيد الدفع من الخادم.'
      : paymentResult === 'pending'
        ? 'الدفع ما زال قيد المعالجة لدى Paymob.'
        : 'لم يكتمل الدفع. يمكنك المحاولة مرة أخرى.');

    let active = true;
    let timeout: ReturnType<typeof setTimeout>;
    let attempts = 0;
    const checkPayment = async () => {
      const workspace = await refreshWorkspace();
      if (!active) return;
      const consultation = workspace?.consultations.find(item => item.id === consultationId);
      if (consultation?.paymentStatus === 'paid') {
        setSelectedId(consultation.id);
        go('messages');
        notify('تم تأكيد الدفع وفتح المحادثة المباشرة.');
        return;
      }
      if (consultation?.paymentStatus === 'failed' || attempts++ >= 14) return;
      timeout = setTimeout(checkPayment, 2000);
    };
    void checkPayment();
    return () => {
      active = false;
      clearTimeout(timeout);
    };
  }, [location.hash, location.pathname, location.search, navigate]);

  const clientConsultations = useMemo(() => db.consultations.filter(item =>
    item.clientId === session.id || item.clientEmail === session.email
  ), [db.consultations, session.email, session.id]);
  const expertConsultations = useMemo(() => db.consultations.filter(item =>
    item.expertId === session.id || item.expertEmail === session.email
  ), [db.consultations, session.email, session.id]);
  const currentConsultations = session.role === 'admin'
    ? db.consultations
    : session.role === 'expert' ? expertConsultations : clientConsultations;
  const selectedConsultation = currentConsultations.find(item => item.id === selectedId) || currentConsultations[0];
  const visibleExperts = db.experts.filter(expert =>
    expert.active !== false && `${expert.name} ${expert.specialty}`.toLowerCase().includes(query.toLowerCase())
  );
  const expert = db.experts.find(item => item.email === session.email);

  useEffect(() => {
    if (!expert) return;
    setExpertProfileForm({
      specialty: expert.specialty || '',
      capabilities: expert.capabilities || ''
    });
  }, [expert?.capabilities, expert?.specialty]);

  function notify(text) { setToast(text); }
  function go(nextPage: string, consultationKind: ConsultationKind = 'new') {
    const targetPage = allowedPages.includes(nextPage) ? nextPage : homePage;
    if (targetPage === 'newConsultation') setKind(consultationKind);
    navigate(roleRoutes[targetPage]);
    setMobileNav(false);
    setError('');
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }
  function goBack() {
    if (window.history.state?.idx > 0) navigate(-1);
    else navigate(roleRoutes[homePage], { replace: true });
    setMobileNav(false);
    setError('');
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }
  function updateState(mutator) { setDb(current => mutator(current)); }

  async function submitConsultation(event) {
    event.preventDefault();
    const budget = Number(requestForm.budget);
    const askingPrice = Number(requestForm.askingPrice);
    if (kind === 'new' && (!requestForm.budget || budget <= 0 || !requestForm.use)) {
      setError('حدد الميزانية وطريقة استخدام الموبايل.');
      return;
    }
    if (kind === 'new' && (!Number.isInteger(budget) || budget > 100_000_000)) {
      setError('الميزانية يجب أن تكون رقمًا صحيحًا أكبر من صفر.');
      return;
    }
    if (kind === 'used') {
      if (!requestForm.model.trim()) {
        setError('اكتب موديل الموبايل المستعمل المطلوب تقييمه.');
        return;
      }
      if (!requestForm.askingPrice || !Number.isInteger(askingPrice) || askingPrice <= 0 || askingPrice > 100_000_000) {
        setError('السعر المطلوب لازم يكون رقمًا صحيحًا بين 1 و100,000,000.');
        return;
      }
      if (!requestForm.photos.length) {
        setError('ارفع صورة واحدة على الأقل للموبايل المستعمل.');
        return;
      }
      if (requestForm.photos.length > MAX_CONSULTATION_PHOTOS
        || requestForm.photos.some(file => file.size <= 0 || file.size > MAX_CONSULTATION_PHOTO_SIZE
          || !['image/jpeg', 'image/jpg', 'image/png', 'image/webp'].includes(file.type))) {
        setError('ارفع حتى 5 صور JPG أو PNG أو WebP، بحجم أقصى 5 ميجابايت للصورة.');
        return;
      }
    }
    if (kind === 'general' && (!requestForm.topic.trim() || !requestForm.details.trim())) {
      setError('اكتب موضوع الاستشارة وتفاصيل سؤالك.');
      return;
    }
    setError('');
    const details = requestForm.details.trim();
    const payload: CreateConsultationPayload = kind === 'new'
      ? { type: kind, budget: Number(requestForm.budget), use: requestForm.use, details }
      : kind === 'used'
        ? { type: kind, model: requestForm.model.trim(), budget: Number(requestForm.askingPrice), askingPrice: Number(requestForm.askingPrice),
            condition: requestForm.condition.trim(), details, photos: requestForm.photos }
        : { type: kind, topic: requestForm.topic.trim(), details };
    try {
      const consultation = await dataApi.createConsultation(payload, session);
      updateState(current => ({ ...current, consultations: [consultation, ...current.consultations] }));
      setSelectedId(consultation.id);
      setRequestForm({ budget: '', use: '', model: '', condition: '', askingPrice: '', topic: '', details: '', photos: [] });
      go('experts');
    } catch (requestError) {
      setError(requestError.message);
    }
  }

  async function changeConsultation(consultation, changes) {
    try {
      const result = await dataApi.updateConsultation(consultation.id, changes, session);
      const updated = { ...consultation, ...changes, ...(result || {}) };
      updateState(current => ({ ...current, consultations: current.consultations.map(item => item.id === consultation.id ? updated : item) }));
      setSelectedId(updated.id);
      return updated;
    } catch (requestError) {
      setError(requestError.message);
      return null;
    }
  }

  async function chooseExpert(expert) {
    if (!selectedConsultation) return;
    const updated = await changeConsultation(selectedConsultation, {
      expertId: expert.id,
      expertEmail: expert.email,
      expertName: expert.name,
      expertPrice: Number(expert.price) || 0,
      status: 'بانتظار رد الخبير'
    });
    if (updated) notify(`تم إرسال طلبك إلى ${expert.name}`);
  }

  async function sendMessage(event, attachment) {
    event.preventDefault();
    const text = messageText.trim();
    if (!selectedConsultation || (!text && !attachment)
      || !canSendConsultationChat(selectedConsultation)) return false;
    const attachmentLimit = MAX_CHAT_ATTACHMENT_SIZE;
    if (attachment && attachment.size > attachmentLimit) {
      setError(`حجم الصورة أو التسجيل الصوتي يجب ألا يتجاوز ${attachmentLimit / 1024 / 1024} ميجابايت.`);
      return false;
    }
    if (attachment && !attachment.type.startsWith('image/') && !attachment.type.startsWith('audio/')) {
      setError('يمكن إرسال الصور أو التسجيلات الصوتية فقط.');
      return false;
    }
    try {
      const message = await dataApi.sendMessage(selectedConsultation.id, text, attachment, session);
      const createdAt = message.createdAt || new Date().toISOString();
      updateState(current => ({
        ...current,
        messages: current.messages.some(item => item.id === message.id)
          ? current.messages
          : [...current.messages, { ...message, createdAt }],
        consultations: current.consultations.map(item =>
          item.id === selectedConsultation.id && ['نشطة', 'بانتظار تأكيد العميل'].includes(item.status)
            ? { ...item, lastActivityAt: createdAt }
            : item
        )
      }));
      setMessageText('');
      return true;
    } catch (requestError) {
      setError(requestError.message);
      return false;
    }
  }

  async function addExpert(event) {
    event.preventDefault();
    if (!expertForm.name.trim() || !expertForm.email.trim() || !expertForm.specialty.trim()) return;
    const price = Number(expertForm.price);
    if (expertForm.price !== '' && (!Number.isInteger(price) || price < 0 || price > 1000)) {
      setError('سعر الاستشارة يجب أن يكون من 0 إلى 1000 جنيه.');
      return;
    }
    if (db.experts.some(item => item.email === expertForm.email.trim().toLowerCase())) {
      setError('البريد الإلكتروني مسجل كخبير بالفعل.');
      return;
    }

    const profile: CreateExpertInput = {
      email: expertForm.email.trim().toLowerCase(),
      name: expertForm.name.trim(),
      specialty: expertForm.specialty.trim(),
      phone: expertForm.phone.trim(),
      password: expertForm.password,
      capabilities: '',
      price: price || 0
    };
    try {
      const saved = await dataApi.createExpert(profile, session);
      updateState(current => ({
        ...current,
        experts: [...current.experts.filter(item => item.email !== saved.email), saved],
        users: [...current.users.filter(item => item.email !== saved.email), { ...saved, role: 'expert' }]
      }));
      setExpertForm({ name: '', email: '', phone: '', password: '', specialty: '', price: '' });
      setShowExpertForm(false);
      notify('تمت إضافة الخبير.');
    } catch (requestError) {
      setError(requestError.message);
    }
  }

  async function submitExpertApplication(application, cvFile, proofFile) {
    setError('');
    setSubmittingApplication(true);
    try {
      const submitted = await dataApi.submitExpertApplication({
        ...application,
        name: session.name,
        email: session.email,
        phone: session.phone
      }, cvFile, proofFile, session);
      const saved = submitted;
      if (!saved || typeof saved !== 'object' || !saved.id || saved.status !== 'pending') {
        throw new Error('لم نستلم تأكيدًا صحيحًا لإرسال الطلب. حاول مرة أخرى.');
      }
      updateState(current => ({
        ...current,
        expertApplications: [
          ...current.expertApplications.filter(item => item.email !== session.email),
          saved
        ]
      }));
      setResubmittingApplication(false);
      notify('تم إرسال طلبك للمراجعة.');
    } catch (requestError) {
      setError(requestError.message || 'تعذر إرسال طلب الانضمام.');
    } finally {
      setSubmittingApplication(false);
    }
  }

  async function refreshWorkspace({ silent = false }: { silent?: boolean } = {}) {
    if (!silent) {
      setError('');
      setRefreshingApplication(true);
    }
    try {
      const data = await dataApi.loadWorkspace(session);
      setDb({ ...EMPTY_STATE, ...data });
      return data;
    } catch (requestError) {
      if (!silent) setError(requestError.message || 'تعذر تحديث حالة الطلب.');
      return null;
    } finally {
      if (!silent) setRefreshingApplication(false);
    }
  }

  async function startPaymobCheckout(consultation) {
    setError('');
    if (consultation.status !== 'بانتظار دفع العميل') return;
    try {
      const checkout = await dataApi.createPaymobCheckout(consultation.id, session);
      if (typeof checkout?.checkoutUrl !== 'string' || !checkout.checkoutUrl) {
        throw new Error('لم يُرجع الخادم رابط دفع صالحًا.');
      }
      const checkoutUrl = new URL(checkout.checkoutUrl);
      if (checkoutUrl.protocol !== 'https:' && !['localhost', '127.0.0.1'].includes(checkoutUrl.hostname)) {
        throw new Error('رابط الدفع غير آمن. لم يتم تحويلك إلى صفحة الدفع.');
      }
      window.location.assign(checkoutUrl.toString());
    } catch (requestError) {
      setError(requestError.message || 'تعذر بدء الدفع عبر Paymob.');
    }
  }

  async function refundPayment(payment) {
    if (payment.status !== 'paid' || !window.confirm(`هل تريد طلب استرداد دفعة ${formatMoney(payment.amount, payment.currency)}؟`)) return;
    setError('');
    try {
      const result = await dataApi.requestPaymentRefund(payment.id, session);
      if (!result?.payment) {
        throw new Error('لم يُرجع الخادم حالة الاسترداد الجديدة.');
      }
      updateState(current => ({
        ...current,
        payments: current.payments.map(item => item.id === payment.id ? { ...item, ...result.payment } : item)
      }));
      notify('تم إرسال طلب الاسترداد إلى الخادم.');
    } catch (requestError) {
      setError(requestError.message || 'تعذر طلب استرداد الدفعة.');
    }
  }

  async function reviewExpertApplication(application, status, reason = '') {
    setError('');
    try {
      const result = await dataApi.reviewExpertApplication(application.id, status, reason, session);
      const updatedApplication = result?.application || {
        ...application,
        status,
        rejectionReason: status === 'rejected' ? reason.trim() : ''
      };
      const approvedExpert = result?.expert || (status === 'approved' ? {
        id: application.email,
        email: application.email,
        name: application.name,
        specialty: application.specialty,
        capabilities: application.capabilities,
        price: 0,
        rating: null,
        reviews: 0,
        active: false,
        requiresPricing: true
      } : null);
      updateState(current => ({
        ...current,
        expertApplications: current.expertApplications.map(item => item.id === application.id ? updatedApplication : item),
        experts: approvedExpert
          ? [...current.experts.filter(item => item.email !== approvedExpert.email), approvedExpert]
          : current.experts
      }));
      notify(status === 'approved' ? 'تم قبول الخبير. حدد سعر الاستشارة من صفحة طلبات الخبراء.' : 'تم رفض طلب الانضمام.');
    } catch (requestError) {
      setError(requestError.message || 'تعذر تحديث حالة الطلب.');
    }
  }

  async function setExpertPrice(application, value) {
    const price = Number(value);
    if (value === '' || !Number.isInteger(price) || price < 1 || price > 1000) {
      setError('حدد سعرًا صحيحًا من 1 إلى 1000 جنيه.');
      return;
    }
    const currentExpert = db.experts.find(item => item.email === application.email);
    if (!currentExpert) {
      setError('تعذر العثور على ملف الخبير لتحديث سعره.');
      return;
    }
    setError('');
    const changes = { price, active: true, requiresPricing: false };
    try {
      const result = await dataApi.updateExpert(currentExpert.id || currentExpert.email, changes, session);
      const updatedExpert = { ...currentExpert, ...(result?.expert || result || {}), ...changes };
      updateState(current => ({
        ...current,
        experts: current.experts.map(item => item.email === application.email ? updatedExpert : item)
      }));
      notify('تم حفظ سعر الاستشارة وإتاحة الخبير للعملاء.');
    } catch (requestError) {
      setError(requestError.message || 'تعذر حفظ سعر الاستشارة.');
    }
  }

  async function deleteExpertApplication(application) {
    setError('');
    try {
      await dataApi.deleteExpertApplication(application.id, session);
      updateState(current => ({
        ...current,
        expertApplications: current.expertApplications.filter(item => item.id !== application.id)
      }));
      notify('تم حذف طلب الانضمام.');
    } catch (requestError) {
      setError(requestError.message || 'تعذر حذف طلب الانضمام.');
    }
  }

  async function updateExpertProfile(event) {
    event.preventDefault();
    if (!expert) {
      setError('تعذر العثور على ملف الخبير.');
      return;
    }
    const specialty = expertProfileForm.specialty.trim();
    if (!specialty) {
      setError('اكتب تخصصك المهني.');
      return;
    }

    const changes = {
      specialty,
      capabilities: expertProfileForm.capabilities.trim()
    };
    setSavingExpertProfile(true);
    setError('');
    try {
      const result = await dataApi.updateExpert(expert.id || expert.email, changes, session);
      const updatedExpert = { ...expert, ...(result || {}), ...changes };
      updateState(current => ({
        ...current,
        experts: current.experts.map(item => item.email === session.email ? updatedExpert : item),
        users: current.users.map(item => item.email === session.email ? { ...item, ...changes } : item)
      }));
      notify('تم تحديث ملفك المهني.');
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setSavingExpertProfile(false);
    }
  }

  async function toggleUser(user) {
    try {
      const changes = { active: user.active === false };
      await dataApi.updateUser(user.id || user.email, changes, session);
      updateState(current => ({
        ...current,
        users: current.users.map(item => item.email === user.email ? { ...item, ...changes } : item),
        experts: current.experts.map(item => item.email === user.email ? { ...item, ...changes } : item)
      }));
    } catch (requestError) {
      setError(requestError.message);
    }
  }

  async function deleteUser(user) {
    setError('');
    try {
      await dataApi.deleteUser(user, session);
      const matchesUser = item => (user.email && item.email === user.email) || (user.id && item.id === user.id);
      updateState(current => ({
        ...current,
        users: current.users.filter(item => !matchesUser(item)),
        experts: current.experts.filter(item => !matchesUser(item)),
        expertApplications: current.expertApplications.filter(item => !matchesUser(item))
      }));
      notify('تم حذف المستخدم.');
    } catch (requestError) {
      setError(requestError.message || 'تعذر حذف المستخدم.');
    }
  }

  async function submitRating(event) {
    event.preventDefault();
    if (!ratingTarget?.expertId) return;
    try {
      const rating = Number(ratingValue);
      const result = await dataApi.rateExpert(ratingTarget.expertId, rating, ratingTarget.id, session);
      updateState(current => ({
        ...current,
        experts: current.experts.map(item => item.id === ratingTarget.expertId || item.email === ratingTarget.expertEmail
          ? { ...item, rating: result.rating, reviews: result.reviews }
          : item),
        consultations: current.consultations.map(item => item.id === ratingTarget.id ? { ...item, rated: true } : item)
      }));
      setRatingTarget(null);
      notify('شكرًا على تقييمك.');
    } catch (requestError) {
      setError(requestError.message);
    }
  }

  function receiveRealtimeMessage(message) {
    updateState(current => ({
      ...current,
      messages: current.messages.some(item => item.id === message.id)
        ? current.messages
        : [...current.messages, message],
      consultations: current.consultations.map(item => item.id === message.consultationId
        ? { ...item, lastActivityAt: message.createdAt || item.lastActivityAt }
        : item)
    }));
  }

  function receiveRealtimeStatus(update) {
    updateState(current => ({
      ...current,
      consultations: current.consultations.map(item => item.id === update.consultationId
        ? {
            ...item,
            status: update.status,
            paymentStatus: update.paymentStatus || item.paymentStatus,
            lastActivityAt: update.lastActivityAt || item.lastActivityAt,
            acceptedAt: update.acceptedAt || item.acceptedAt
          }
        : item)
    }));

    if (session.role === 'client' && update.status === 'بانتظار دفع العميل') {
      setSelectedId(update.consultationId);
      go('payments');
      notify('الخبير وافق على الاستشارة. جاري تحويلك لصفحة الدفع...');
      void startPaymobCheckout({ id: update.consultationId, status: update.status });
    }
    if (session.role === 'client' && update.paymentStatus === 'paid') {
      setSelectedId(update.consultationId);
      go('messages');
      notify('تم تأكيد الدفع وفتح المحادثة المباشرة.');
    }
    void refreshWorkspace();
  }

  if (!loaded) return <div className="loading-screen"><span className="loader"/><p>بنجهز مساحة العمل...</p></div>;

  if (session.role === 'admin') {
    const adminScreen = <AdminApp
      session={session}
      language={language}
      onLanguageChange={onLanguageChange}
      theme={theme}
      onThemeChange={onThemeChange}
      db={db}
      page={page}
      go={go}
      query={query}
      setQuery={setQuery}
      error={error}
      setError={setError}
      onLogout={onLogout}
      goBack={goBack}
      onAddExpert={() => setShowExpertForm(true)}
      onReviewExpertApplication={reviewExpertApplication}
      onSetExpertPrice={setExpertPrice}
      onDeleteExpertApplication={deleteExpertApplication}
      onToggleUser={toggleUser}
      onDeleteUser={deleteUser}
      onChangeConsultation={changeConsultation}
      onRefundPayment={refundPayment}
      onRefreshPayments={refreshWorkspace}
      refreshing={refreshingApplication}
      showExpertForm={showExpertForm}
      setShowExpertForm={setShowExpertForm}
      expertForm={expertForm}
      setExpertForm={setExpertForm}
      addExpert={addExpert}
      mobileNav={mobileNav}
      setMobileNav={setMobileNav}
      toast={toast}
    />;
    return <Routes>
      {Object.values(roleRoutes).map(path => <Route key={path} path={path} element={adminScreen}/>) }
      <Route path="*" element={<Navigate to={roleRoutes[homePage]} replace/>}/>
    </Routes>;
  }

  const expertApplication = db.expertApplications.find(item => item.email === session.email);
  if (session.role === 'expert' && (resubmittingApplication || (expertApplication?.status !== 'approved' && !(expert && !expertApplication)))) {
    return <ExpertApplicationGate
      session={session}
      application={resubmittingApplication ? null : expertApplication}
      onSubmit={submitExpertApplication}
      onLogout={onLogout}
      onReapply={() => setResubmittingApplication(true)}
      onRefresh={refreshWorkspace}
      refreshing={refreshingApplication}
      submitting={submittingApplication}
      error={error}
      setError={setError}
    />;
  }

  const navigation: NavigationItem[] = session.role === 'expert'
    ? [['expertHome', 'لوحة الخبير', Activity], ['inbox', 'الطلبات الواردة', FileText], ['expertConsultations', 'استشاراتي', MessageCircle], ['expertEarnings', 'الأرباح', Wallet], ['messages', 'المحادثات', MessageCircle], ['expertProfile', 'ملفي المهني', User], ['account', 'بيانات الحساب', User]]
    : [['home', 'الرئيسية', Home], ['newConsultation', 'استشارة جديدة', Plus], ['consultations', 'استشاراتي', FileText], ['payments', 'مدفوعاتي', Wallet], ['messages', 'المحادثات', MessageCircle], ['account', 'بيانات الحساب', User]];

  const pageScreen = (
    <div className="app-shell">
      <Sidebar
        role={session.role}
        session={session}
        expert={expert}
        navigation={navigation}
        page={page}
        go={go}
        open={mobileNav}
        onClose={() => setMobileNav(false)}
        onLogout={onLogout}
      />
      <main className="main-content">
        <header className="topbar">
          <button className="icon-button mobile-menu" aria-label="فتح القائمة" onClick={() => setMobileNav(true)}><Menu/></button>
          <button className="back-button" onClick={goBack} aria-label="الرجوع للصفحة السابقة" title="رجوع"><ChevronLeft size={19}/></button>
          <div className="breadcrumb"><span>{session.role === 'expert' ? 'مساحة الخبير' : 'مساحة العميل'}</span><ChevronLeft size={15}/><b>{PAGE_TITLES[page]}</b></div>
          <AppPreferences language={language} onLanguageChange={onLanguageChange} theme={theme} onThemeChange={onThemeChange}/>
          <button type="button" className="topbar-user" onClick={() => go('account')} aria-label="الانتقال إلى بيانات الحساب" title="بيانات الحساب">
            <span>{session.name}</span><span className="avatar">{initialOf(session.name)}</span>
          </button>
        </header>

        {error && <ErrorBanner message={error} onClose={() => setError('')}/>}
        {page === 'home' && <ClientHome session={session} consultations={clientConsultations} go={go} onStartConsultation={type => go('newConsultation', type)} onSelect={item => { setSelectedId(item.id); if (item.status === 'بانتظار دفع العميل') { void startPaymobCheckout(item); return; } go(item.expertId ? 'messages' : 'experts'); }} onPay={startPaymobCheckout}/>}
        {page === 'newConsultation' && <ConsultationForm
          kind={kind}
          setKind={setKind}
          form={requestForm}
          setForm={setRequestForm}
          onSubmit={submitConsultation}
          error={error}
          setError={setError}
        />}
        {page === 'experts' && <ExpertSelection
          experts={visibleExperts}
          query={query}
          setQuery={setQuery}
          consultation={selectedConsultation}
          onChoose={chooseExpert}
          onBack={() => go('consultations')}
        />}
        {(page === 'consultations' || page === 'expertConsultations') && <ConsultationList
          title={PAGE_TITLES[page]}
          consultations={currentConsultations}
          onSelect={item => { setSelectedId(item.id); if (session.role === 'client' && item.status === 'بانتظار دفع العميل') { void startPaymobCheckout(item); return; } go(item.expertId ? 'messages' : 'experts'); }}
          onNew={session.role === 'client' ? () => go('newConsultation') : undefined}
          onComplete={session.role === 'client' ? item => changeConsultation(item, {
            status: 'مكتملة', completedAt: new Date().toISOString(), completionReason: 'client'
          }) : undefined}
          onRequestCompletion={session.role === 'expert' ? item => changeConsultation(item, {
            status: 'بانتظار تأكيد العميل', completionRequestedAt: new Date().toISOString()
          }) : undefined}
          onConfirmCompletion={session.role === 'client' ? item => changeConsultation(item, {
            status: 'مكتملة', completedAt: new Date().toISOString(), completionReason: 'client'
          }) : undefined}
          onRejectCompletion={session.role === 'client' ? item => changeConsultation(item, {
            status: 'نشطة', completionRequestedAt: null
          }) : undefined}
          onPay={session.role === 'client' ? startPaymobCheckout : undefined}
          onRate={session.role === 'client' ? item => { setRatingTarget(item); setRatingValue('5'); } : undefined}
          audience={session.role}
        />}
        {page === 'messages' && <Messages
          consultations={currentConsultations.filter(item => item.expertId)}
          messages={db.messages}
          selected={selectedConsultation?.expertId ? selectedConsultation : null}
          session={session}
          text={messageText}
          setText={setMessageText}
          onSelect={setSelectedId}
          onSubmit={sendMessage}
          onPay={session.role === 'client' ? startPaymobCheckout : undefined}
          onEndChat={session.role === 'client'
            ? item => changeConsultation(item, { status: 'مكتملة', completionRequestedAt: null, completedBy: 'client' })
            : item => changeConsultation(item, { status: 'بانتظار تأكيد العميل', completionRequestedAt: new Date().toISOString() })}
          onRefresh={refreshWorkspace}
          onNew={session.role === 'client' ? () => go('newConsultation') : undefined}
          onRealtimeMessage={receiveRealtimeMessage}
        />}
        {page === 'payments' && <ClientPayments payments={db.payments} onRefresh={refreshWorkspace} refreshing={refreshingApplication}/>}
        {page === 'account' && <AccountDetails session={session}/>}
        {page === 'expertHome' && <ExpertHome session={session} expert={expert} consultations={expertConsultations} go={go}/>}
        {page === 'expertEarnings' && <ExpertEarnings payments={db.payments} payouts={db.payouts} onRefresh={refreshWorkspace} refreshing={refreshingApplication}/>}
        {page === 'expertProfile' && (expert
          ? <ExpertProfile form={expertProfileForm} setForm={setExpertProfileForm} onSubmit={updateExpertProfile} saving={savingExpertProfile}/>
          : <div className="page-content"><EmptyState title="ملف الخبير غير متاح" description="لم يتم العثور على بيانات الملف المهني لهذا الحساب."/></div>)}
        {page === 'inbox' && <ExpertInbox session={session} consultations={expertConsultations.filter(item => item.status === 'بانتظار رد الخبير')} onAccept={item => {
          const acceptedAt = new Date().toISOString();
          return changeConsultation(item, {
            status: 'بانتظار دفع العميل',
            acceptedAt,
            paymentExpiresAt: new Date(Date.parse(acceptedAt) + PAYMENT_WINDOW_MS).toISOString(),
            paymentStatus: 'unpaid'
          });
        }} onMessage={item => { setSelectedId(item.id); go('messages'); }}/>}
        {ratingTarget && <RatingDialog consultation={ratingTarget} value={ratingValue} setValue={setRatingValue} onSubmit={submitRating} onClose={() => setRatingTarget(null)}/>}
        {toast && <div className="toast"><Check size={16}/>{toast}</div>}
      </main>
    </div>
  );

  return <Routes>
    {Object.values(roleRoutes).map(path => <Route key={path} path={path} element={pageScreen}/>) }
    {session.role === 'client' && CLIENT_ROUTE_ALIASES.map(path => <Route key={path} path={path} element={pageScreen}/>) }
    <Route path="*" element={<Navigate to={roleRoutes[homePage]} replace/>}/>
  </Routes>;
}

import { useEffect, useState } from 'react';
import type { AppSession, UserRole } from '../types';
import type { Language } from '../localization';
import { dataApi } from '../services/dataApi';
import { GOOGLE_CLIENT_ID, SESSION_EXPIRED_EVENT, SESSION_KEY } from '../config';
import { App } from '../App';
import { FieldValidationMessage, ValidatedForm } from '../components/common';
import { AppPreferences, AppShellBoundary } from '../components/Preferences';
import { normalizePhone } from '../utils/presentation';
import { GoogleSignInButton } from './GoogleSignInButton';
import { ArrowLeft, Check, ShieldCheck, Smartphone, Zap } from 'lucide-react';

function getPasswordValidationError(password: string, email = ''): string {
  if (password.length < 8) return 'كلمة المرور يجب ألا تقل عن 8 أحرف.';
  if (!/\p{Ll}/u.test(password)) return 'أضف حرفًا صغيرًا إلى كلمة المرور.';
  if (!/\p{Lu}/u.test(password)) return 'أضف حرفًا كبيرًا إلى كلمة المرور.';
  if (!/[^\p{L}\p{N}\s]/u.test(password)) return 'أضف رمزًا مثل ! أو # إلى كلمة المرور.';
  if (email.trim() && password.toLowerCase().includes(email.trim().toLowerCase())) {
    return 'لا تستخدم بريدك الإلكتروني داخل كلمة المرور.';
  }
  if (/123456|password/i.test(password)) return 'تجنب الأنماط الشائعة مثل password أو 123456.';
  return '';
}

export function normalizeSession(response: any, fallback: any): AppSession {
  const user = response?.user || response;
  return {
    id: user.id || user.userId || fallback.email,
    email: user.email || fallback.email,
    name: user.name || user.fullName || fallback.name,
    phone: user.phone || fallback.phone || '',
    role: user.role || fallback.role,
    token: response?.accessToken || response?.access_token || response?.token || user.token || user.access_token || '',
    expiresAt: response?.expiresAt || response?.expires_at || user.expiresAt || user.expires_at
  };
}
export function AuthGate() {
  const [language, setLanguage] = useState<Language>(() => localStorage.getItem('ma-language') === 'en' ? 'en' : 'ar');
  const [theme, setTheme] = useState<'light' | 'dark'>(() => localStorage.getItem('ma-theme') === 'dark' ? 'dark' : 'light');
  const [session, setSession] = useState<AppSession | null>(() => {
    try {
      const stored = localStorage.getItem(SESSION_KEY);
      const saved = stored ? JSON.parse(stored) as AppSession : null;
      if (saved?.expiresAt && Date.parse(saved.expiresAt) <= Date.now()) {
        localStorage.removeItem(SESSION_KEY);
        return null;
      }
      return saved?.token ? saved : null;
    } catch {
      return null;
    }
  });
  const [mode, setMode] = useState<'login' | 'register'>('register');
  const [adminLogin, setAdminLogin] = useState(false);
  const [recoveryStep, setRecoveryStep] = useState('');
  const [recoveryPhone, setRecoveryPhone] = useState('');
  const [recoveryCode, setRecoveryCode] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [notice, setNotice] = useState('');
  const [form, setForm] = useState<{ name: string; email: string; phone: string; password: string; role: UserRole }>({ name: '', email: '', phone: '', password: '', role: 'client' });
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    function handleExpiredSession() {
      localStorage.removeItem(SESSION_KEY);
      setSession(null);
      setMode('login');
      setAdminLogin(false);
      setError('');
      setNotice('انتهت جلسة الدخول. سجّل الدخول مرة أخرى للمتابعة.');
    }

    window.addEventListener(SESSION_EXPIRED_EVENT, handleExpiredSession);
    return () => window.removeEventListener(SESSION_EXPIRED_EVENT, handleExpiredSession);
  }, []);

  function changeLanguage(nextLanguage: Language) {
    localStorage.setItem('ma-language', nextLanguage);
    setLanguage(nextLanguage);
  }

  function changeTheme(nextTheme: 'light' | 'dark') {
    localStorage.setItem('ma-theme', nextTheme);
    setTheme(nextTheme);
  }

  function changeField(key, value) {
    setForm(current => ({ ...current, [key]: value }));
    setError('');
    setNotice('');
  }

  async function submit(event) {
    event.preventDefault();
    setError('');
    setNotice('');
    if (recoveryStep) {
      if (recoveryStep === 'phone' && !recoveryPhone.trim()) {
        setError('اكتب رقم الهاتف المرتبط بحسابك.');
        return;
      }
      if (recoveryStep === 'phone' && !/^\d{11}$/.test(recoveryPhone)) {
        setError('رقم الهاتف يجب أن يتكون من 11 رقمًا.');
        return;
      }
      if (recoveryStep === 'code') {
        const passwordError = getPasswordValidationError(newPassword);
        if (passwordError) {
          setError(passwordError);
          return;
        }
        if (newPassword !== confirmPassword) {
          setError('كلمتا المرور غير متطابقتين.');
          return;
        }
      }
      setBusy(true);
      try {
        if (recoveryStep === 'phone') {
          await dataApi.requestPasswordReset(recoveryPhone.trim());
          setRecoveryStep('code');
          setNotice('إذا كان الرقم مرتبطًا بحساب، سيصلك رمز التحقق برسالة SMS.');
        } else {
          await dataApi.confirmPasswordReset(recoveryPhone.trim(), recoveryCode.trim(), newPassword);
          setRecoveryStep('');
          setMode('login');
          setAdminLogin(false);
          setForm(current => ({ ...current, email: '', phone: recoveryPhone.trim(), password: '' }));
          setRecoveryCode('');
          setNewPassword('');
          setConfirmPassword('');
          setNotice('تم تغيير كلمة المرور. سجّل الدخول بكلمة المرور الجديدة.');
        }
      } catch (requestError) {
        setError(requestError.message || 'تعذر استعادة كلمة المرور.');
      } finally {
        setBusy(false);
      }
      return;
    }
    if (!form.email.trim() || !form.password) {
      setError('اكتب البريد أو اسم المستخدم وكلمة المرور للمتابعة.');
      return;
    }
    if (mode === 'register' && form.name.trim().length < 3) {
      setError('الاسم يجب ألا يقل عن 3 أحرف.');
      return;
    }
    if ((mode === 'register' || adminLogin) && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(form.email.trim())) {
      setError('أدخل بريدًا إلكترونيًا صحيحًا.');
      return;
    }
    if (mode === 'register' && !form.phone.trim()) {
      setError('اكتب رقم هاتفك لإنشاء الحساب.');
      return;
    }
    if (mode === 'register' && !/^\d{11}$/.test(form.phone)) {
      setError('رقم الهاتف يجب أن يتكون من 11 رقمًا.');
      return;
    }
    if (mode === 'register') {
      const passwordError = getPasswordValidationError(form.password, form.email);
      if (passwordError) {
        setError(passwordError);
        return;
      }
    }
    setBusy(true);
    const requestedRole = mode === 'register' ? form.role : adminLogin ? 'admin' : 'client';
    const credentials = {
      ...form,
      email: form.email.trim().toLowerCase(),
      phone: form.phone.trim(),
      role: requestedRole
    };
    try {
      const result = await dataApi.authenticate(mode, credentials);
      const nextSession = normalizeSession(result, {
        email: credentials.email,
        name: form.name.trim() || credentials.email.split('@')[0],
        role: requestedRole
      });
      if (!nextSession.token) throw new Error('لم يُرجع الخادم رمز دخول صالحًا. حاول تسجيل الدخول مرة أخرى.');
      localStorage.setItem(SESSION_KEY, JSON.stringify(nextSession));
      setSession(nextSession);
    } catch (requestError) {
      setError(requestError.message || 'تعذر تسجيل الدخول.');
    } finally {
      setBusy(false);
    }
  }

  async function loginWithGoogle(credential: string) {
    setError('');
    setNotice('');
    setBusy(true);
    try {
      const result = await dataApi.authenticateWithGoogle(credential);
      const nextSession = normalizeSession(result, { email: '', name: '', role: 'client' });
      if (!nextSession.token || !nextSession.email) throw new Error('لم يُرجع الخادم جلسة دخول صالحة.');
      localStorage.setItem(SESSION_KEY, JSON.stringify(nextSession));
      setSession(nextSession);
    } catch (requestError) {
      setError(requestError.message || 'تعذر تسجيل الدخول باستخدام Google.');
    } finally {
      setBusy(false);
    }
  }

  function enterAdmin() {
    setMode('login');
    setAdminLogin(true);
    setForm(current => ({ ...current, role: 'admin', email: '', password: '' }));
    setError('');
    setNotice('');
    setRecoveryStep('');
  }

  function startPasswordRecovery() {
    setRecoveryStep('phone');
    setRecoveryPhone('');
    setRecoveryCode('');
    setNewPassword('');
    setConfirmPassword('');
    setError('');
    setNotice('');
  }

  function cancelPasswordRecovery() {
    setRecoveryStep('');
    setRecoveryCode('');
    setNewPassword('');
    setConfirmPassword('');
    setError('');
    setNotice('');
  }

  function logout() {
    localStorage.removeItem(SESSION_KEY);
    setSession(null);
    setMode('login');
    setAdminLogin(false);
    setForm({ name: '', email: '', phone: '', password: '', role: 'client' });
    setRecoveryStep('');
  }

  if (session) return <AppShellBoundary language={language} theme={theme}><App key={session.email} session={session} onLogout={logout} language={language} onLanguageChange={changeLanguage} theme={theme} onThemeChange={changeTheme}/></AppShellBoundary>;

  return (
    <AppShellBoundary language={language} theme={theme}>
    <main className="auth-page">
      <section className="auth-hero">
        <div className="auth-topline">
        <div className="brand auth-brand">
          <span className="brand-mark"><Smartphone size={22}/></span>
          <span>Mobile Advisor</span>
        </div>
        <AppPreferences language={language} onLanguageChange={changeLanguage} theme={theme} onThemeChange={changeTheme}/>
        </div>
        <div className="auth-pitch">
          <span className="eyebrow"><Zap size={16}/> قرارك يستاهل رأي خبير</span>
          <h1>اختار موبايلك الجاي <span>بثقة.</span></h1>
          <p>استشارة تساعدك تختار جهاز جديد أو تعرف السعر المناسب للموبايل المستعمل.</p>
          <div className="pitch-points">
            <span><Check size={17}/> خبراء وأسعار واضحة</span>
            <span><Check size={17}/> نصيحة تناسب احتياجك</span>
          </div>
        </div>
        <button className="admin-entry" onClick={enterAdmin}><ShieldCheck size={17}/> دخول المسؤول</button>
      </section>
      <section className="auth-side">
        <ValidatedForm className="auth-card" onSubmit={submit}>
          <span className="eyebrow">{recoveryStep ? 'استعادة الحساب' : adminLogin ? 'بوابة الإدارة' : mode === 'register' ? 'انضم لخبراء اختيار الهواتف' : 'أهلًا بعودتك'}</span>
          <h2>{recoveryStep === 'phone' ? 'نسيت كلمة المرور؟' : recoveryStep === 'code' ? 'تأكيد رمز التحقق' : adminLogin ? 'دخول المسؤول' : mode === 'register' ? 'أنشئ حسابك' : 'تسجيل الدخول'}</h2>
          {(recoveryStep || adminLogin || mode === 'register') && <p>{recoveryStep === 'phone' ? 'اكتب رقم الهاتف المرتبط بحسابك. استعادة كلمة المرور متوقفة حتى إعداد مزود SMS على الخادم.' : recoveryStep === 'code' ? 'أدخل الرمز الذي وصلك برسالة SMS ثم اختر كلمة مرور جديدة.' : adminLogin ? 'أدخل كلمة مرور المسؤول للمتابعة.' : 'بياناتك هتساعدنا نوصلك بالخدمة المناسبة.'}</p>}
          {!recoveryStep && mode === 'register' && <label>الاسم<input data-validation-key="الاسم" value={form.name} onChange={event => changeField('name', event.target.value)} placeholder="اسمك" autoComplete="name" minLength={3} maxLength={100} required/><FieldValidationMessage field="الاسم"/></label>}
          {!recoveryStep && <label>{adminLogin ? 'البريد الإلكتروني للمسؤول' : mode === 'register' ? 'البريد الإلكتروني' : 'البريد أو اسم المستخدم'}<input data-validation-key={adminLogin ? 'البريد الإلكتروني للمسؤول' : mode === 'register' ? 'البريد الإلكتروني' : 'البريد أو اسم المستخدم'} type={adminLogin || mode === 'register' ? 'email' : 'text'} value={form.email} onChange={event => changeField('email', event.target.value)} placeholder={adminLogin ? 'أدخل بريد المسؤول' : mode === 'register' ? 'اكتب بريدك الإلكتروني' : 'اكتب البريد أو اسم المستخدم'} autoComplete={mode === 'register' ? 'email' : 'username'} required/><FieldValidationMessage field={adminLogin ? 'البريد الإلكتروني للمسؤول' : mode === 'register' ? 'البريد الإلكتروني' : 'البريد أو اسم المستخدم'}/></label>}
          {!recoveryStep && mode === 'register' && <>
            <label>رقم الهاتف<input data-validation-key="رقم الهاتف" type="tel" inputMode="numeric" value={form.phone} onChange={event => changeField('phone', normalizePhone(event.target.value))} placeholder="رقم هاتفك" autoComplete="tel" minLength={11} maxLength={11} pattern="[0-9]{11}" required/><FieldValidationMessage field="رقم الهاتف"/></label>
            <label>نوع الحساب<select value={form.role} onChange={event => changeField('role', event.target.value)}><option value="client">عميل</option><option value="expert">خبير</option></select></label>
          </>}
          {recoveryStep === 'phone' && <label>رقم الهاتف<input data-validation-key="رقم الهاتف" type="tel" inputMode="numeric" value={recoveryPhone} onChange={event => { setRecoveryPhone(normalizePhone(event.target.value)); setError(''); setNotice(''); }} placeholder="رقم الهاتف المسجل" autoComplete="tel" minLength={11} maxLength={11} pattern="[0-9]{11}" required/><FieldValidationMessage field="رقم الهاتف"/></label>}
          {recoveryStep === 'code' && <>
            <label>رمز التحقق<input data-validation-key="رمز التحقق" value={recoveryCode} onChange={event => { setRecoveryCode(event.target.value); setError(''); }} placeholder="أدخل رمز SMS" autoComplete="one-time-code" inputMode="numeric" required/><FieldValidationMessage field="رمز التحقق"/></label>
            <label>كلمة المرور الجديدة<input data-validation-key="كلمة المرور الجديدة" type="password" name="newPassword" value={newPassword} onChange={event => { setNewPassword(event.target.value); setError(''); }} placeholder="ادخل كلمة مرور جديدة" autoComplete="new-password" minLength={8} required/><FieldValidationMessage field="كلمة المرور الجديدة"/></label>
            <label>تأكيد كلمة المرور<input data-validation-key="تأكيد كلمة المرور" type="password" name="confirmPassword" data-match-field="newPassword" value={confirmPassword} onChange={event => { setConfirmPassword(event.target.value); setError(''); }} placeholder="أعد كتابة كلمة المرور" autoComplete="new-password" required/><FieldValidationMessage field="تأكيد كلمة المرور"/></label>
          </>}
          {!recoveryStep && <label>{adminLogin ? 'كلمة مرور المسؤول' : 'كلمة المرور'}<input data-validation-key={adminLogin ? 'كلمة مرور المسؤول' : 'كلمة المرور'} type="password" value={form.password} onChange={event => changeField('password', event.target.value)} placeholder="ادخل كلمة مرور" autoComplete={mode === 'register' ? 'new-password' : 'current-password'} minLength={mode === 'register' && !adminLogin ? 8 : undefined} maxLength={128} required/><FieldValidationMessage field={adminLogin ? 'كلمة مرور المسؤول' : 'كلمة المرور'}/></label>}
          {error && <p className="form-error" role="alert">{error}</p>}
          {notice && <p className="form-success" role="status">{notice}</p>}
          {!recoveryStep && mode === 'login' && !adminLogin && <button className="forgot-password" type="button" onClick={startPasswordRecovery}>نسيت كلمة المرور؟</button>}
          <button className="button button-primary auth-submit" disabled={busy}>{busy ? 'لحظة واحدة...' : recoveryStep === 'phone' ? 'إرسال رمز التحقق' : recoveryStep === 'code' ? 'تأكيد الرمز وتغيير كلمة المرور' : adminLogin ? 'دخول المسؤول' : mode === 'register' ? 'إنشاء حساب' : 'دخول'}<ArrowLeft size={17}/></button>
          {!recoveryStep && !adminLogin && <>
            <div className="auth-divider"><span>{language === 'ar' ? 'أو' : 'OR'}</span></div>
            <GoogleSignInButton clientId={GOOGLE_CLIENT_ID} language={language} disabled={busy} onCredential={loginWithGoogle} onError={setError}/>
          </>}
          <div className="auth-switch">
            {recoveryStep
              ? <>{recoveryStep === 'code' && <button type="button" onClick={() => { setRecoveryStep('phone'); setRecoveryCode(''); setNotice(''); setError(''); }}>تغيير رقم الهاتف</button>}<button type="button" onClick={cancelPasswordRecovery}>العودة لتسجيل الدخول</button></>
              : adminLogin
              ? <button type="button" onClick={() => { setAdminLogin(false); setForm(current => ({ ...current, email: '', password: '' })); setError(''); }}>العودة لتسجيل الدخول</button>
              : <><span>{mode === 'register' ? '' : 'مستخدم جديد؟'}</span><button type="button" onClick={() => { setMode(mode === 'register' ? 'login' : 'register'); setError(''); }}>{mode === 'register' ? 'لديك حساب' : 'إنشاء حساب'}</button></>}
          </div>
        </ValidatedForm>
      </section>
    </main>
    </AppShellBoundary>
  );
}

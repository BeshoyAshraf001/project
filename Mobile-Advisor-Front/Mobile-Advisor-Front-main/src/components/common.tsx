import { Children, cloneElement, createContext, isValidElement, useContext, useId, useState } from 'react';
import type { FormEvent, FormEventHandler, FormHTMLAttributes, ReactElement, ReactNode } from 'react';
import type { AppSession, ExpertRecord } from '../types';
import type { LucideIcon } from 'lucide-react';
import { ArrowLeft, BadgeCheck, CircleHelp, FileText, Fingerprint, LogOut, Mail, Phone, Search, ShieldCheck, Smartphone, User, Wallet, X } from 'lucide-react';
import { API_BASE_URL } from '../config';
import { localizeText } from '../localization';
import type { Language } from '../localization';
import { initialOf } from '../utils/presentation';

export type NavigationItem = [page: string, label: string, icon: LucideIcon];

type ValidationErrors = Record<string, string>;
type FormControl = HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement;
const FormValidationContext = createContext<ValidationErrors>({});

function isFormControl(element: Element): element is FormControl {
  return element instanceof HTMLInputElement || element instanceof HTMLSelectElement || element instanceof HTMLTextAreaElement;
}

function getFieldLabel(control: FormControl): string {
  const formFieldLabel = control.closest('.form-field')?.querySelector(':scope > span');
  if (formFieldLabel) {
    const labelText = Array.from(formFieldLabel.childNodes)
      .filter(node => node.nodeType === Node.TEXT_NODE)
      .map(node => node.textContent || '')
      .join(' ')
      .trim();
    if (labelText) return labelText;
  }

  const wrappingLabel = control.closest('label');
  if (wrappingLabel) {
    const labelText = Array.from(wrappingLabel.childNodes)
      .filter(node => node.nodeType === Node.TEXT_NODE)
      .map(node => node.textContent || '')
      .join(' ')
      .replace(/\s+/g, ' ')
      .trim();
    if (labelText) return labelText;
  }

  return control.getAttribute('aria-label') || 'هذا الحقل';
}

function getFieldKey(control: FormControl): string {
  return control.dataset.validationKey || getFieldLabel(control);
}

function getControlError(control: FormControl, form: HTMLFormElement): string {
  const language: Language = document.documentElement.lang === 'en' ? 'en' : 'ar';
  const label = localizeText(getFieldLabel(control), language);
  const english = language === 'en';
  const input = control instanceof HTMLInputElement ? control : null;
  const isEmpty = input?.type === 'file'
    ? !input.files?.length
    : control.value.trim() === '';
  const validity = control.validity;

  if (validity.valueMissing || (control.required && isEmpty)) return english ? `${label} is required.` : `${label} مطلوب.`;
  if (validity.typeMismatch) return english ? `${label} is invalid.` : `${label} غير صحيح.`;
  if (validity.patternMismatch) return english ? `${label} must match the required format.` : `${label} بالصيغة المطلوبة.`;
  if (validity.tooShort) {
    const minLength = input?.minLength ?? (control instanceof HTMLTextAreaElement ? control.minLength : 0);
    return english ? `${label} must be at least ${minLength} characters.` : `${label} يجب ألا يقل عن ${minLength} أحرف.`;
  }
  if (validity.rangeUnderflow) return english
    ? `${label} must be at least ${input?.min || control.getAttribute('min')}.`
    : `${label} يجب ألا يقل عن ${input?.min || control.getAttribute('min')}.`;
  if (validity.rangeOverflow) return english
    ? `${label} must not exceed ${input?.max || control.getAttribute('max')}.`
    : `${label} يجب ألا يزيد عن ${input?.max || control.getAttribute('max')}.`;
  if (validity.stepMismatch) return english
    ? control.getAttribute('step') === '1' ? `${label} must be a whole number.` : `${label} must be a valid number.`
    : control.getAttribute('step') === '1' ? `${label} يجب أن يكون رقمًا صحيحًا.` : `${label} أدخل قيمة رقمية صالحة.`;
  if (validity.badInput) return english ? `${label} must be a valid value.` : `${label} أدخل قيمة صالحة.`;

  const matchField = control.dataset.matchField;
  if (matchField && !isEmpty) {
    const matchingControl = Array.from(form.elements)
      .find((element): element is FormControl => isFormControl(element)
        && (element.id === matchField || element.getAttribute('name') === matchField));
    if (matchingControl && control.value !== matchingControl.value) {
      return english ? 'Passwords do not match.' : 'كلمتا المرور غير متطابقتين.';
    }
  }

  return '';
}

function validateForm(form: HTMLFormElement, validate?: (form: HTMLFormElement) => ValidationErrors): ValidationErrors {
  const errors: ValidationErrors = {};
  Array.from(form.elements).forEach(element => {
    if (!isFormControl(element) || element.disabled || (element instanceof HTMLInputElement && element.type === 'hidden')) return;
    const label = getFieldKey(element);
    const error = getControlError(element, form);
    if (error) errors[label] = error;
  });
  return { ...errors, ...(validate?.(form) || {}) };
}

export function ValidatedForm({
  children,
  onSubmit,
  onChange,
  validate,
  ...formProps
}: Omit<FormHTMLAttributes<HTMLFormElement>, 'onSubmit' | 'onChange' | 'noValidate'> & {
  onSubmit?: FormEventHandler<HTMLFormElement>;
  onChange?: FormEventHandler<HTMLFormElement>;
  validate?: (form: HTMLFormElement) => ValidationErrors;
}) {
  const [errors, setErrors] = useState<ValidationErrors>({});

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const nextErrors = validateForm(form, validate);
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) {
      const firstInvalid = Array.from(form.elements).find((element): element is FormControl =>
        isFormControl(element) && Boolean(nextErrors[getFieldKey(element)])
      );
      firstInvalid?.focus();
      return;
    }
    onSubmit?.(event);
  }

  function handleChange(event: FormEvent<HTMLFormElement>) {
    if (Object.keys(errors).length) setErrors(validateForm(event.currentTarget, validate));
    onChange?.(event);
  }

  return <FormValidationContext.Provider value={errors}>
    <form {...formProps} noValidate onSubmit={handleSubmit} onChange={handleChange}>{children}</form>
  </FormValidationContext.Provider>;
}

export function FieldValidationMessage({ field }: { field: string }) {
  const errors = useContext(FormValidationContext);
  const error = errors[field];
  const errorId = useId();
  return error ? <small className="field-validation-error" id={errorId} role="alert">{error}</small> : null;
}

export function PaymentReadinessNotice() {
  return <div className="payment-readiness-note"><ShieldCheck size={18}/><span>{API_BASE_URL ? 'تحقق من حالة كل دفعة من الخادم؛ لا تعتبر الرجوع من صفحة Paymob دليلًا كافيًا على نجاح الدفع.' : 'الدفع الآمن عبر Paymob سيعمل بعد ربط الـBackend وإعداد مفاتيح البوابة على الخادم فقط. لا توجد عمليات تحصيل أو أرصدة تجريبية الآن.'}</span></div>;
}

export function AccountDetails({ session }: { session: AppSession }) {
  const roleLabel = { client: 'عميل', expert: 'خبير', admin: 'مسؤول النظام' }[session.role];
  const details = [
    { label: 'البريد الإلكتروني', value: session.email || 'غير مسجل', icon: Mail },
    { label: 'رقم الهاتف', value: session.phone || 'غير مسجل', icon: Phone },
    { label: 'نوع الحساب', value: roleLabel, icon: ShieldCheck },
    { label: 'معرّف الحساب', value: session.id || 'غير متاح', icon: Fingerprint }
  ];

  return <div className="page-content account-page">
    <PageHeading title="بيانات الحساب" description="تفاصيل الحساب الذي سجلت الدخول به حاليًا."/>
    <section className="panel account-details-panel">
      <div className="account-profile-banner">
        <span className="account-avatar-large">{initialOf(session.name)}</span>
        <div className="account-profile-copy">
          <span className="account-active-label"><span/> الحساب النشط</span>
          <h3>{session.name || 'غير مسجل'}</h3>
          <p>{roleLabel}</p>
        </div>
      </div>
      <div className="account-details-grid">
        {details.map(({ label, value, icon: Icon }) => <article className="account-detail" key={label}>
          <span className="account-detail-icon"><Icon size={19}/></span>
          <span className="account-detail-copy"><small>{label}</small><b dir="auto">{value}</b></span>
        </article>)}
      </div>
    </section>
  </div>;
}

export function Sidebar({ role, session, expert, navigation, page, go, open, onClose, onLogout }) {
  return (
    <>
      {open && <button className="nav-scrim" onClick={onClose} aria-label="إغلاق القائمة"/>}
      <aside className={`sidebar ${open ? 'open' : ''}`}>
        <div className="brand"><span className="brand-mark"><Smartphone size={20}/></span><span><b>Mobile Advisor</b><small>استشارات واختيار الهواتف الذكية</small></span><button className="icon-button close-sidebar" onClick={onClose} aria-label="إغلاق القائمة"><X/></button></div>
        <div className="workspace-card"><span className="workspace-icon">{role === 'expert' ? <BadgeCheck size={19}/> : <User size={19}/>}</span><span><small>مساحة العمل</small><b>{role === 'expert' ? 'حساب الخبير' : 'حساب العميل'}</b></span></div>
        <span className="nav-caption">القائمة الرئيسية</span>
        <nav className="main-nav">{navigation.map(([id, label, Icon]) => <button key={id} className={page === id ? 'active' : ''} onClick={() => go(id)}><Icon size={19}/><span>{label}</span></button>)}</nav>
        <div className="sidebar-bottom">
          {role === 'expert' && <div className="expert-fee"><Wallet size={16}/><span>سعر الاستشارة</span><b>{expert?.requiresPricing ? 'يحدده المسؤول' : `${Number(expert?.price) || 0} ج.م`}</b></div>}
          <button className="profile-row profile-account-link" onClick={() => go('account')} aria-label="بيانات الحساب">
            <span className="avatar">{initialOf(session.name)}</span>
            <span><b>{session.name}</b><small>{role === 'expert' ? 'خبير' : role === 'admin' ? 'مسؤول النظام' : 'عميل'}</small></span>
          </button>
          <button className="logout-button" onClick={onLogout}><LogOut size={17}/> تسجيل الخروج</button>
        </div>
      </aside>
    </>
  );
}

export function SearchToolbar({ query, setQuery, placeholder }) {
  return <label className="search-field"><Search size={17}/><input value={query} onChange={event => setQuery(event.target.value)} placeholder={placeholder}/></label>;
}

export function PageHeading({ title, description = '' }: { title: string; description?: string }) {
  return <div className="page-heading"><span className="eyebrow">MOBILE ADVISOR</span><h2>{title}</h2><p>{description}</p></div>;
}

export function PanelHeading({ title, action, onAction }: { title: string; action?: string; onAction?: () => void }) {
  return <div className="panel-heading"><h3>{title}</h3>{action && <button onClick={onAction}>{action}<ArrowLeft size={15}/></button>}</div>;
}

export function FormField({ label, hint, children }: { label: string; hint?: string; children: ReactNode }) {
  const errors = useContext(FormValidationContext);
  const error = errors[label];
  const errorId = useId();
  const validatedChildren = Children.map(children, child => {
    if (!isValidElement(child) || !['input', 'select', 'textarea'].includes(String(child.type))) return child;
    const element = child as ReactElement<Record<string, unknown>>;
    return cloneElement(element, {
      'data-validation-key': label,
      'aria-invalid': error ? true : undefined,
      'aria-describedby': error ? errorId : element.props['aria-describedby']
    });
  });
  return <label className="form-field"><span>{label}{hint && <small>{hint}</small>}</span>{validatedChildren}{error && <small className="field-validation-error" id={errorId} role="alert">{error}</small>}</label>;
}

export function StatCard({ label, value, icon }: { label: string; value: ReactNode; icon: ReactNode }) {
  return <div className="stat-card"><span>{icon}</span><div><small>{label}</small><b>{value}</b></div></div>;
}

export function EmptyState({ title, description = '', action, actionText }: { title: string; description?: string; action?: () => void; actionText?: string }) {
  return <div className="empty-state"><span><FileText size={22}/></span><b>{title}</b><p>{description}</p>{action && <button className="button button-quiet" onClick={action}>{actionText || 'متابعة'}</button>}</div>;
}

export function ErrorBanner({ message, onClose }) {
  return <div className="error-banner" role="alert"><CircleHelp size={17}/><span>{message}</span><button onClick={onClose} aria-label="إغلاق"><X size={17}/></button></div>;
}

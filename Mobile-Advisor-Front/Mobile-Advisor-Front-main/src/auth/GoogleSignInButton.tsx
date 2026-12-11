import { useEffect, useRef, useState } from 'react';
import type { Language } from '../localization';

declare global {
  interface Window {
    google?: {
      accounts: {
        id: {
          initialize: (options: {
            client_id: string;
            callback: (response: { credential?: string }) => void;
          }) => void;
          renderButton: (element: HTMLElement, options: {
            theme: 'outline';
            size: 'large';
            text: 'continue_with';
            shape: 'rectangular';
            width: string;
            locale: string;
          }) => void;
        };
      };
    };
  }
}

type Props = {
  clientId: string;
  language: Language;
  disabled: boolean;
  onCredential: (credential: string) => void;
  onError: (message: string) => void;
};

const SCRIPT_ID = 'google-identity-services';

export function GoogleSignInButton({ clientId, language, disabled, onCredential, onError }: Props) {
  const buttonRef = useRef<HTMLDivElement>(null);
  const credentialHandler = useRef(onCredential);
  const errorHandler = useRef(onError);
  const [scriptError, setScriptError] = useState(false);

  useEffect(() => { credentialHandler.current = onCredential; }, [onCredential]);
  useEffect(() => { errorHandler.current = onError; }, [onError]);

  useEffect(() => {
    if (!clientId) return undefined;
    let active = true;

    const renderButton = () => {
      if (!active || !buttonRef.current || !window.google) return;
      window.google.accounts.id.initialize({
        client_id: clientId,
        callback: response => {
          if (response.credential) credentialHandler.current(response.credential);
          else errorHandler.current('تعذر استلام بيانات الدخول من Google.');
        }
      });
      buttonRef.current.replaceChildren();
      window.google.accounts.id.renderButton(buttonRef.current, {
        theme: 'outline',
        size: 'large',
        text: 'continue_with',
        shape: 'rectangular',
        width: String(Math.min(340, buttonRef.current.clientWidth || 340)),
        locale: language
      });
    };

    let script = document.getElementById(SCRIPT_ID) as HTMLScriptElement | null;
    if (window.google) {
      renderButton();
    } else if (script) {
      script.addEventListener('load', renderButton);
      script.addEventListener('error', onScriptError);
    } else {
      script = document.createElement('script');
      script.id = SCRIPT_ID;
      script.src = 'https://accounts.google.com/gsi/client';
      script.async = true;
      script.defer = true;
      script.addEventListener('load', renderButton);
      script.addEventListener('error', onScriptError);
      document.head.appendChild(script);
    }

    function onScriptError() {
      if (!active) return;
      setScriptError(true);
      errorHandler.current('تعذر تحميل خدمة تسجيل الدخول من Google.');
    }

    return () => {
      active = false;
      script?.removeEventListener('load', renderButton);
      script?.removeEventListener('error', onScriptError);
    };
  }, [clientId, language]);

  if (!clientId) {
    return <div className="google-signin-setup" role="status">
      <span className="google-logo" aria-hidden="true">G</span>
      <span><b>{language === 'ar' ? 'تسجيل الدخول باستخدام Google' : 'Continue with Google'}</b>
        <small>{language === 'ar' ? 'يلزم إعداد OAuth Client ID لتفعيله' : 'Google OAuth Client ID is required'}</small></span>
    </div>;
  }

  return <div className={`google-signin ${disabled ? 'is-busy' : ''}`} aria-busy={disabled}>
    <div ref={buttonRef}/>
    {scriptError && <span className="google-signin-error">{language === 'ar' ? 'خدمة Google غير متاحة الآن.' : 'Google sign-in is unavailable.'}</span>}
  </div>;
}

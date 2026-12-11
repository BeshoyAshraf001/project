import { useEffect, useRef } from 'react';
import type { ReactNode } from 'react';
import { localizeText } from '../localization';
import type { Language } from '../localization';
export function AppPreferences({ language, onLanguageChange, theme, onThemeChange }: {
  language: Language;
  onLanguageChange: (language: Language) => void;
  theme: 'light' | 'dark';
  onThemeChange: (theme: 'light' | 'dark') => void;
}) {
  return <div className="app-preferences">
    <button type="button" className="preference-button" onClick={() => onThemeChange(theme === 'dark' ? 'light' : 'dark')} aria-label={theme === 'dark' ? 'الوضع الفاتح' : 'الوضع الداكن'}>
      <span aria-hidden="true">{theme === 'dark' ? '☀' : '◐'}</span>{theme === 'dark' ? 'الوضع الفاتح' : 'الوضع الداكن'}
    </button>
    <button type="button" className="preference-button language-button" onClick={() => onLanguageChange(language === 'ar' ? 'en' : 'ar')} aria-label={language === 'ar' ? 'Switch to English' : 'التبديل للعربية'}>
      {language === 'ar' ? 'English' : 'العربية'}
    </button>
  </div>;
}

export function AppShellBoundary({ children, language, theme }: {
  children: ReactNode;
  language: Language;
  theme: 'light' | 'dark';
}) {
  const rootRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const root = rootRef.current;
    if (!root) return undefined;

    document.documentElement.dataset.theme = theme;
    document.documentElement.lang = language;
    document.documentElement.dir = language === 'en' ? 'ltr' : 'rtl';

    const translateNode = (node: Node) => {
      if (node.nodeType === Node.TEXT_NODE && node.nodeValue) {
        const translated = localizeText(node.nodeValue, language);
        if (translated !== node.nodeValue) node.nodeValue = translated;
      } else if (node instanceof HTMLElement) {
        localizeElement(node);
        node.childNodes.forEach(translateNode);
      }
    };
    const localizeElement = (element: HTMLElement) => {
      for (const attribute of ['placeholder', 'title', 'aria-label', 'aria-description']) {
        const value = element.getAttribute(attribute);
        if (!value) continue;
        const translated = localizeText(value, language);
        if (translated !== value) element.setAttribute(attribute, translated);
      }
    };

    root.childNodes.forEach(translateNode);
    const observer = new MutationObserver(records => {
      records.forEach(record => {
        if (record.type === 'characterData') translateNode(record.target);
        if (record.type === 'childList') record.addedNodes.forEach(translateNode);
        if (record.type === 'attributes' && record.target instanceof HTMLElement) localizeElement(record.target);
      });
    });
    observer.observe(root, {
      subtree: true,
      childList: true,
      characterData: true,
      attributes: true,
      attributeFilter: ['placeholder', 'title', 'aria-label', 'aria-description']
    });
    return () => observer.disconnect();
  }, [language, theme]);

  return <div ref={rootRef} className="app-root" data-language={language}>{children}</div>;
}

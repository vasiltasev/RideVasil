import i18n from "i18next";
import { initReactI18next } from "react-i18next";
import en from "./en.json";
import mk from "./mk.json";

// The app's languages. Texts are in en.json and mk.json under the same keys (i18n.test.js checks that).
// In components:  const { t } = useTranslation();  t("home.searchRides")
// Elsewhere (event handlers, plain functions):  i18n.t("home.searchRides")
// The admin panel is English only.
const STORAGE_KEY = "language";

i18n.use(initReactI18next).init({
  resources: { en: { translation: en }, mk: { translation: mk } },
  lng: localStorage.getItem(STORAGE_KEY) === "mk" ? "mk" : "en",
  fallbackLng: "en",
  initAsync: false,                      // the texts are in the bundle, so there is nothing to wait for
  interpolation: { escapeValue: false }  // React already escapes
});

// <html lang>: tells screen readers the language and picks the Cyrillic font (index.css)
const setPageLanguage = (language) => { document.documentElement.lang = language; };
setPageLanguage(i18n.language);
i18n.on("languageChanged", setPageLanguage);

export const isMacedonian = () => i18n.language === "mk";

export function switchLanguage() {
  const next = isMacedonian() ? "en" : "mk";
  localStorage.setItem(STORAGE_KEY, next);
  return i18n.changeLanguage(next);
}

export default i18n;

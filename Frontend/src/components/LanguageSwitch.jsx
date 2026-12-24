import { useTranslation } from "react-i18next";
import { switchLanguage } from "../i18n";

// "EN | МК": one click switches the whole app to the other language.
// On phones only the language you would switch to is shown (see .rf-lang in index.css).
export default function LanguageSwitch() {
  const { i18n } = useTranslation();
  const macedonian = i18n.language === "mk";

  return (
    <button
      type="button"
      className="rf-lang"
      onClick={switchLanguage}
      lang={macedonian ? "en" : "mk"}
      aria-label={macedonian ? "Switch to English" : "Префрли на македонски"}
      title={macedonian ? "English" : "Македонски"}
    >
      <span data-active={!macedonian}>EN</span>
      <span data-active={macedonian}>МК</span>
    </button>
  );
}

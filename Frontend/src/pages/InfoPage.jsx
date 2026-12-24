import { useNavigate } from "react-router-dom";
import { ArrowLeft } from "lucide-react";
import BrandLogo from "../components/ui/BrandLogo";
import Card from "../components/ui/Card";
import LanguageSwitch from "../components/LanguageSwitch";
import { INFO_PAGES, INFO_PAGE_ORDER } from "../content/infoPages";
import { INFO_PAGES_MK } from "../content/infoPages.mk";
import { useTranslation } from "react-i18next";

// Public info page (Terms, Privacy, Help & safety, Community guidelines).
// Readable without logging in, so it has its own simple header instead of the Navbar.
export default function InfoPage({ pageKey }) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const pages = i18n.language === "mk" ? INFO_PAGES_MK : INFO_PAGES;
  const page = pages[pageKey];
  const loggedIn = Boolean(localStorage.getItem("token"));

  const goBack = () => {
    // opened directly (no history in this tab) -> go to the app's start page instead
    if (window.history.length > 1) navigate(-1);
    else navigate(loggedIn ? "/" : "/login");
  };

  return (
    <div style={background}>

      <header className="rf-nav-row" style={header}>
        <BrandLogo onClick={() => navigate(loggedIn ? "/" : "/login")} />
        <div style={headerActions}>
          <LanguageSwitch />
          <button type="button" className="rf-link" onClick={goBack} style={backButton}>
            <ArrowLeft size={16} strokeWidth={1.5} /> {t("infoPage.back")}
          </button>
        </div>
      </header>

      <main className="rf-page" style={pageStyle}>

        <div>
          <div style={eyebrow}>{page.eyebrow}</div>
          <h1 style={pageTitle}>{page.title}</h1>
          <p style={pageSubtitle}>{page.intro}</p>
          <p style={meta}>
            {t("infoPage.updated", { date: page.updated })}{page.note ? ` · ${page.note}` : ""}
          </p>
        </div>

        <Card style={contentCard}>
          {page.sections.map((section, i) => (
            <section key={section.heading} style={sectionStyle}>
              {i > 0 && <div style={divider} />}
              <h2 style={sectionTitle}>
                <span style={sectionNumber}>{String(i + 1).padStart(2, "0")}</span>
                {section.heading}
              </h2>
              {section.text?.map(text => <p key={text} style={paragraph}>{text}</p>)}
              {section.items && (
                <ul style={list}>
                  {section.items.map(item => <li key={item} style={listItem}>{item}</li>)}
                </ul>
              )}
            </section>
          ))}
        </Card>

        <nav style={moreLinks} aria-label={t("infoPage.moreInformation")}>
          <span style={moreLabel}>{t("infoPage.moreInformationColon")}</span>
          {INFO_PAGE_ORDER.filter(k => k !== pageKey).map(k => (
            <button
              key={k}
              type="button"
              className="rf-link"
              onClick={() => navigate(INFO_PAGES[k].path)}
              style={moreLink}
            >
              {pages[k].title}
            </button>
          ))}
        </nav>

      </main>

    </div>
  );
}


/* PAGE */

const background = {
  minHeight: "100vh",
  background: "var(--rf-page)",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const header = {
  boxSizing: "border-box",
  height: "96px",
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  gap: "16px",
  padding: "0 56px",
  borderBottom: "1px solid var(--rf-border)"
};

const headerActions = {
  display: "flex",
  alignItems: "center",
  gap: "18px"
};

const backButton = {
  display: "inline-flex",
  alignItems: "center",
  gap: "6px",
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "14px",
  fontWeight: 700,
  color: "var(--rf-text)",
  cursor: "pointer"
};

const pageStyle = {
  boxSizing: "border-box",
  maxWidth: "880px",
  margin: "0 auto",
  padding: "40px 56px 72px",
  display: "flex",
  flexDirection: "column",
  gap: "28px"
};

const eyebrow = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1.8px",
  color: "var(--rf-text-accent)"
};

const pageTitle = {
  margin: "10px 0 0",
  fontFamily: "'Inter', var(--rf-font)",
  fontSize: "40px",
  fontWeight: 600,
  lineHeight: 1.1
};

const pageSubtitle = {
  margin: "10px 0 0",
  fontSize: "16px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const meta = {
  margin: "12px 0 0",
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};


/* CONTENT */

const contentCard = {
  gap: "0"
};

const sectionStyle = {
  display: "flex",
  flexDirection: "column",
  gap: "10px"
};

const divider = {
  height: "1px",
  margin: "14px 0 10px",
  background: "var(--rf-border)"
};

const sectionTitle = {
  margin: 0,
  display: "flex",
  alignItems: "baseline",
  gap: "12px",
  fontSize: "18px",
  fontWeight: 700,
  lineHeight: 1.45
};

const sectionNumber = {
  fontSize: "12px",
  fontWeight: 700,
  letterSpacing: "1px",
  color: "var(--rf-coral)"
};

const paragraph = {
  margin: 0,
  fontSize: "15px",
  lineHeight: 1.6,
  color: "var(--rf-text)"
};

const list = {
  margin: 0,
  paddingLeft: "20px",
  display: "flex",
  flexDirection: "column",
  gap: "6px"
};

const listItem = {
  fontSize: "15px",
  lineHeight: 1.6
};


/* MORE LINKS */

const moreLinks = {
  display: "flex",
  flexWrap: "wrap",
  alignItems: "center",
  gap: "8px 20px",
  fontSize: "13px"
};

const moreLabel = {
  color: "var(--rf-text-secondary)"
};

const moreLink = {
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text-accent)",
  cursor: "pointer"
};

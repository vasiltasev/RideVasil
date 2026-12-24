import { useNavigate } from "react-router-dom";
import AuthWelcomePanel from "./AuthWelcomePanel";
import LanguageSwitch from "./LanguageSwitch";
import { useTranslation } from "react-i18next";

// The frame of the login / register style pages: road photo panel on the left (hidden on phones),
// the form column on the right with a "Back to log in" link on top and the footer below.
export default function AuthFormLayout({ children }) {
  const { t } = useTranslation();
  const navigate = useNavigate();

  return (
    <div className="rf-auth-page" style={pageContainer}>
      <AuthWelcomePanel />

      <div className="rf-auth-form-area" style={formArea}>
        <div style={topRow}>
          <LanguageSwitch />
          <button type="button" className="rf-link" onClick={() => navigate("/login")} style={topLink}>
            {t("auth.backToLogIn")}
          </button>
        </div>

        <div style={content}>{children}</div>

        <div style={footer}>© Ride Fixer</div>
      </div>
    </div>
  );
}

const pageContainer = {
  minHeight: "100vh",
  boxSizing: "border-box",
  display: "flex",
  padding: "24px",
  background: "var(--rf-page)",
  color: "var(--rf-text)",
  fontFamily: "var(--rf-font)"
};

const formArea = {
  flex: 1,
  minWidth: 0,
  boxSizing: "border-box",
  display: "flex",
  flexDirection: "column",
  alignItems: "center",
  padding: "8px 88px"
};

const topRow = {
  alignSelf: "stretch",
  maxWidth: "556px",
  width: "100%",
  margin: "0 auto",
  display: "flex",
  justifyContent: "flex-end",
  alignItems: "center",
  gap: "16px"
};

const topLink = {
  padding: 0,
  border: "none",
  background: "none",
  fontFamily: "inherit",
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text-accent)",
  cursor: "pointer"
};

const content = {
  flex: 1,
  width: "100%",
  maxWidth: "556px",
  display: "flex",
  flexDirection: "column",
  justifyContent: "center",
  padding: "48px 0"
};

const footer = {
  alignSelf: "stretch",
  maxWidth: "556px",
  width: "100%",
  margin: "0 auto",
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

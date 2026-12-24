import { useNavigate } from "react-router-dom";
import { logout } from "../api/auth";
import { useTranslation } from "react-i18next";

// Bottom bar shown on every signed-in page (rendered by ProtectedRoute)
export default function AppFooter() {
  const { t } = useTranslation();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate("/login");
  };

  return (
    <footer className="rf-footer" style={footer}>
      <span>{t("footer.rideFixerABetterWay")}</span>

      <div style={links}>
        <button type="button" className="rf-link" style={link} onClick={() => navigate("/help-safety")}>{t("footer.helpSafety")}</button>
        <button type="button" className="rf-link" style={link} onClick={() => navigate("/community-guidelines")}>{t("footer.communityGuidelines")}</button>
        <button type="button" className="rf-link" style={link} onClick={handleLogout}>{t("common.logOut")}</button>
      </div>
    </footer>
  );
}

const footer = {
  boxSizing: "border-box",
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px",
  padding: "24px 56px",
  borderTop: "1px solid var(--rf-border)",
  background: "var(--rf-page)",
  fontFamily: "var(--rf-font)",
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const links = {
  display: "flex",
  gap: "24px"
};

const link = {
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "12px",
  color: "var(--rf-text-secondary)",
  cursor: "pointer"
};

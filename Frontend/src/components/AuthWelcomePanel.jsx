import { Route } from "lucide-react";
import { useTranslation } from "react-i18next";

// Left-hand welcome panel shared by the Login and Register pages
export default function AuthWelcomePanel() {
  const { t } = useTranslation();
  return (
    <div className="rf-auth-welcome" style={welcomePanel}>

      <div style={brand}>
        <div style={brandMark}>
          <Route size={22} strokeWidth={1.75} color="#FFFFFF" />
        </div>
        <span style={brandName}>ride fixer</span>
      </div>

      <div style={welcomeMessage}>
        <div style={overline}>{t("welcome.lessSoloMoreTogetherLabel")}</div>
        <h2 style={heroTitle}>{t("welcome.goodCompany")}<br />{t("welcome.greatJourneys")}</h2>
        <p style={heroText}>
          {t("welcome.aSeatToShareA")}<br />
          {t("welcome.findYourPeopleAlongThe")}
        </p>
      </div>

      <div style={photo}>
        <div style={sticker}>
          <Route size={18} strokeWidth={1.75} color="#E35336" />
          <span>{t("welcome.theBestPartIsWhoLabel")}</span>
        </div>
      </div>

      <div style={signature}>
        <span>{t("welcome.yourNextChapterStartsHere")}</span>
        <span style={{ color: "#796A5D" }}>↗</span>
      </div>

    </div>
  );
}


/* PANEL */

const welcomePanel = {
  flex: "0 0 46%",
  maxWidth: "660px",
  boxSizing: "border-box",
  display: "flex",
  flexDirection: "column",
  gap: "38px",
  padding: "48px",
  background: "#FBE7D3",
  borderRadius: "24px"
};

const brand = {
  display: "flex",
  alignItems: "center",
  gap: "11px"
};

const brandMark = {
  width: "38px",
  height: "38px",
  borderRadius: "10px",
  background: "#E35336",
  display: "flex",
  alignItems: "center",
  justifyContent: "center"
};

const brandName = {
  fontFamily: "'Lato', system-ui, sans-serif",   // the logo looks the same in every language
  fontSize: "25px",
  fontWeight: 900,
  letterSpacing: "-0.7px",
  color: "#32251F"
};

const welcomeMessage = {
  display: "flex",
  flexDirection: "column"
};

const overline = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1.8px",
  color: "#A0522D"
};

const heroTitle = {
  margin: "18px 0 0",
  fontSize: "58px",
  fontWeight: 900,
  lineHeight: 1.06,
  letterSpacing: "-2px",
  color: "#32251F"
};

const heroText = {
  margin: "18px 0 0",
  fontSize: "18px",
  lineHeight: 1.45,
  color: "#A0522D"
};

// road photo from the Figma design (public/login-road.png); the gradient shows while it loads
const photo = {
  flex: 1,
  minHeight: "260px",
  position: "relative",
  borderRadius: "18px",
  background: "url('/login-road.png') center / cover no-repeat, linear-gradient(165deg, #F6E3C6 0%, #EFC79A 38%, #D9955F 72%, #B8734A 100%)",
  overflow: "hidden"
};

const sticker = {
  position: "absolute",
  left: "24px",
  bottom: "24px",
  display: "flex",
  alignItems: "center",
  gap: "10px",
  height: "38px",
  padding: "0 16px",
  borderRadius: "100px",
  background: "#FFFEF8",
  fontSize: "12px",
  fontWeight: 700,
  color: "#32251F"
};

const signature = {
  display: "flex",
  justifyContent: "space-between",
  fontSize: "13px",
  color: "#A0522D"
};

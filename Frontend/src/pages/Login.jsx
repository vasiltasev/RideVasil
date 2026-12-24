import { useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { ArrowRight, Eye, EyeOff, Mail } from "lucide-react";
import api from "../api/axios";
import AuthWelcomePanel from "../components/AuthWelcomePanel";
import LanguageSwitch from "../components/LanguageSwitch";
import MadeBy from "../components/MadeBy";
import DemoAccess from "../components/DemoAccess";
import Button from "../components/ui/Button";
import TextField from "../components/ui/TextField";
import { Trans, useTranslation } from "react-i18next";
import i18n from "../i18n";

function Login() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();
  const justRegistered = location.state?.registered === true;
  const accountDeleted = location.state?.accountDeleted === true;
  const registeredEmail = location.state?.email;
  const passwordReset = location.state?.passwordReset === true;

  const [form, setForm] = useState({
    email: "",
    password: ""
  });

  const [error, setError] = useState("");
  const [showPassword, setShowPassword] = useState(false);

  const handleChange = (e) => {
    setForm({
      ...form,
      [e.target.name]: e.target.value
    });
  };

  const openApp = (login) => {
    localStorage.setItem("token", login.token);
    // lets the app renew the login quietly when the token expires (see api/axios.js)
    localStorage.setItem("refreshToken", login.refreshToken);

    navigate(login.role === "Admin" ? "/admin" : "/");
  };

  const handleLogin = async (e) => {
    e.preventDefault();
    setError("");

    try {
      const response = await api.post("/users/login", form);
      openApp(response.data);
    } catch (err) {
      if (err.response?.status === 401) {
        setError(i18n.t("login.invalidEmailOrPassword"));
      } else if (err.response?.status === 403) {
        setError(err.response.data?.message || i18n.t("login.thisAccountHasBeenSuspended"));
      } else if (err.response?.status === 429) {
        setError(err.response.data?.message || i18n.t("login.tooManyLoginAttemptsPlease"));
      } else {
        setError(i18n.t("login.loginFailedPleaseTryAgain"));
      }
    }
  };

  return (
    <div className="rf-auth-page" style={pageContainer}>

      <MadeBy style={credit} />
      <AuthWelcomePanel />

      {/* SIGN IN AREA */}
      <div className="rf-auth-form-area" style={formArea}>

        <div style={registerPrompt}>
          <LanguageSwitch />
          <span className="rf-hide-small" style={{ marginLeft: "10px" }}>{t("login.newToRideFixer")}</span>
          <button
            type="button"
            className="rf-link"
            onClick={() => navigate("/register")}
            style={{ ...linkButton, color: "#A0522D" }}
          >
            {t("login.createAnAccount")}
          </button>
        </div>

        <form onSubmit={handleLogin} style={loginForm}>

          {accountDeleted && (
            <div role="status" style={successBox}>
              {t("login.yourAccountWasDeletedThanks")}
            </div>
          )}

          {justRegistered && (
            <div role="status" style={successBox}>
              {t("login.registered", { email: registeredEmail || t("login.yourEmail") })}
            </div>
          )}

          {passwordReset && (
            <div role="status" style={successBox}>
              {t("login.yourPasswordWasChangedLog")}
            </div>
          )}

          <DemoAccess onLogin={openApp} />

          <div>
            <div style={overline}>{t("login.welcomeBackLabel")}</div>
            <h1 style={formTitle}>{t("login.letsGetYouGoing")}</h1>
            <p style={formSubtitle}>{t("login.logInToFindA")}</p>
          </div>

          <div style={fields}>

            <TextField
              label={t("common.emailAddress")}
              icon={Mail}
              type="email"
              name="email"
              placeholder="you@example.com"
              value={form.email}
              onChange={handleChange}
              required
            />

            <TextField
              label={t("common.password")}
              type={showPassword ? "text" : "password"}
              name="password"
              placeholder={t("login.enterYourPassword")}
              value={form.password}
              onChange={handleChange}
              required
              endAdornment={
                <button
                  type="button"
                  className="rf-icon-button"
                  onClick={() => setShowPassword(s => !s)}
                  aria-label={showPassword ? t("common.hidePassword") : t("common.showPassword")}
                  style={iconButton}
                >
                  {showPassword
                    ? <EyeOff size={17} strokeWidth={1.5} />
                    : <Eye size={17} strokeWidth={1.5} />}
                </button>
              }
            />

          </div>

          <div style={forgotRow}>
            <button type="button" className="rf-link" onClick={() => navigate("/forgot-password")} style={{ ...linkButton, color: "#A0522D" }}>
              {t("login.forgotPassword")}
            </button>
          </div>

          <Button type="submit" icon={ArrowRight} fullWidth style={{ marginTop: "26px" }}>
            {t("common.logIn")}
          </Button>

          {error && <div role="alert" style={errorBox}>{error}</div>}

          <p style={terms}>
            <Trans
              i18nKey="login.terms"
              components={{
                terms: <button type="button" className="rf-link" style={termsLink} onClick={() => navigate("/terms")} />,
                privacy: <button type="button" className="rf-link" style={termsLink} onClick={() => navigate("/privacy")} />
              }}
            />
          </p>

        </form>

        <div style={formFooter}>© Ride Fixer</div>

      </div>
    </div>
  );
}

export default Login;


/* PAGE */

const pageContainer = {
  minHeight: "100vh",
  boxSizing: "border-box",
  display: "flex",
  padding: "24px",
  background: "#F5F5DC",
  color: "#32251F",
  fontFamily: "var(--rf-font)",
  position: "relative"
};


const credit = {
  position: "absolute",
  top: "5px",
  left: "28px",
  padding: 0
};


/* TEXT */

const overline = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1.8px",
  color: "#A0522D"
};

/* SIGN IN AREA */

const formArea = {
  flex: 1,
  minWidth: 0,
  boxSizing: "border-box",
  display: "flex",
  flexDirection: "column",
  alignItems: "center",
  padding: "8px 88px"
};

const registerPrompt = {
  alignSelf: "stretch",
  maxWidth: "556px",
  width: "100%",
  margin: "0 auto",
  display: "flex",
  justifyContent: "flex-end",
  alignItems: "center",
  gap: "8px",
  fontSize: "13px",
  color: "#796A5D"
};

const loginForm = {
  flex: 1,
  width: "100%",
  maxWidth: "556px",
  display: "flex",
  flexDirection: "column",
  justifyContent: "center",
  padding: "48px 0"
};

const formTitle = {
  margin: "12px 0 0",
  fontSize: "40px",
  fontWeight: 900,
  lineHeight: 1.2,
  letterSpacing: "-1px",
  color: "#32251F"
};

const formSubtitle = {
  margin: "12px 0 0",
  fontSize: "16px",
  lineHeight: 1.45,
  color: "#796A5D"
};

const fields = {
  marginTop: "26px",
  display: "flex",
  flexDirection: "column",
  gap: "20px"
};


const iconButton = {
  display: "flex",
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  color: "#796A5D",
  cursor: "pointer"
};


/* BUTTONS & LINKS */

const linkButton = {
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "13px",
  fontWeight: 700,
  cursor: "pointer"
};

const forgotRow = {
  marginTop: "16px",
  display: "flex",
  justifyContent: "flex-end"
};


/* MESSAGES */

const successBox = {
  marginBottom: "24px",
  padding: "12px 14px",
  borderRadius: "10px",
  background: "#E8EEDD",
  color: "#45694D",
  fontSize: "13px",
  fontWeight: 700
};

const errorBox = {
  marginTop: "16px",
  padding: "12px 14px",
  borderRadius: "10px",
  background: "#FBEAE2",
  color: "#A63326",
  fontSize: "13px",
  fontWeight: 700
};


/* TERMS & FOOTER */

const terms = {
  margin: "26px 0 0",
  fontSize: "12px",
  lineHeight: 1.45,
  color: "#796A5D"
};

const termsLink = {
  ...linkButton,
  fontSize: "12px",
  fontWeight: 400,
  color: "#32251F"
};

const formFooter = {
  alignSelf: "stretch",
  maxWidth: "556px",
  width: "100%",
  margin: "0 auto",
  fontSize: "12px",
  color: "#796A5D"
};

import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Eye, EyeOff, Mail, Phone, User, UserPlus } from "lucide-react";
import api from "../api/axios";
import AuthWelcomePanel from "../components/AuthWelcomePanel";
import LanguageSwitch from "../components/LanguageSwitch";
import Button from "../components/ui/Button";
import TextField from "../components/ui/TextField";
import { LIMITS, birthDateError, birthDateLimits, emailError, firstError, nameError, passwordError, phoneError } from "../utils/validation";
import { Trans, useTranslation } from "react-i18next";
import i18n from "../i18n";

const birthLimits = birthDateLimits();

function Register() {
  const { t } = useTranslation();
  const navigate = useNavigate();

  const [form, setForm] = useState({
    name: "",
    lastName: "",
    email: "",
    password: "",
    phone: "",
    gender: "",
    dateOfBirth: ""
  });

  const [error, setError] = useState("");
  const [fieldErrors, setFieldErrors] = useState({});
  const [showPassword, setShowPassword] = useState(false);

  const handleChange = (e) => {
    setForm({
      ...form,
      [e.target.name]: e.target.value
    });
    // the message under a field goes away once it is edited
    setFieldErrors(prev => ({ ...prev, [e.target.name]: "" }));
  };

  const handleRegister = async (e) => {
    e.preventDefault();
    setError("");

    const errors = {
      name: nameError(form.name, i18n.t("common.firstName")),
      lastName: nameError(form.lastName, i18n.t("common.lastName")),
      email: emailError(form.email),
      password: passwordError(form.password),
      phone: phoneError(form.phone),
      gender: form.gender === "" ? i18n.t("register.pleaseChooseAGender") : "",
      dateOfBirth: birthDateError(form.dateOfBirth)
    };
    setFieldErrors(errors);

    if (firstError(errors)) {
      setError(i18n.t("register.pleaseFixTheHighlightedFields"));
      return;
    }

    try {
      await api.post("/users/register", {
        ...form,
        gender: parseInt(form.gender)
      });

      navigate("/login", { state: { registered: true, email: form.email.trim() } });
    } catch (err) {
      if (err.response?.status === 400) {
        setError(err.response.data.message || i18n.t("register.invalidData"));
      } else {
        setError(i18n.t("register.registrationFailed"));
      }
    }
  };

  return (
    <div className="rf-auth-page" style={pageContainer}>

      <AuthWelcomePanel />

      {/* SIGN UP AREA */}
      <div className="rf-auth-form-area" style={formArea}>

        <div style={loginPrompt}>
          <LanguageSwitch />
          <span className="rf-hide-small" style={{ marginLeft: "10px" }}>{t("register.alreadyHaveAnAccount")}</span>
          <button
            type="button"
            className="rf-link"
            onClick={() => navigate("/login")}
            style={{ ...linkButton, color: "#A0522D" }}
          >
            {t("register.logIn")}
          </button>
        </div>

        <form onSubmit={handleRegister} style={registerForm} noValidate>

          <div>
            <div style={overline}>{t("register.joinRideFixerLabel")}</div>
            <h1 style={formTitle}>{t("register.createYourAccount")}</h1>
            <p style={formSubtitle}>{t("register.signUpToFindA")}</p>
          </div>

          <div style={fields}>

            <div className="rf-field-row" style={fieldRow}>
              <TextField
                label={t("common.firstName")}
                icon={User}
                type="text"
                name="name"
                maxLength={LIMITS.nameMax}
                error={fieldErrors.name}
                placeholder={t("register.yourFirstName")}
                value={form.name}
                onChange={handleChange}
                required
              />

              <TextField
                label={t("common.lastName")}
                icon={User}
                type="text"
                name="lastName"
                maxLength={LIMITS.nameMax}
                error={fieldErrors.lastName}
                placeholder={t("register.yourLastName")}
                value={form.lastName}
                onChange={handleChange}
                required
              />
            </div>

            <TextField
              label={t("common.emailAddress")}
              icon={Mail}
              type="email"
              name="email"
              maxLength={LIMITS.emailMax}
              error={fieldErrors.email}
              placeholder="you@example.com"
              value={form.email}
              onChange={handleChange}
              required
            />

            <TextField
              label={t("common.password")}
              type={showPassword ? "text" : "password"}
              name="password"
              maxLength={LIMITS.passwordMax}
              error={fieldErrors.password}
              placeholder={t("common.8PlusCharactersALetter")}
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

            <TextField
              label={t("register.phoneNumber")}
              icon={Phone}
              type="text"
              name="phone"
              maxLength={LIMITS.phoneMax}
              error={fieldErrors.phone}
              placeholder="+389 7X XXX XXX"
              value={form.phone}
              onChange={handleChange}
              required
            />

            <div className="rf-field-row" style={fieldRow}>
              <TextField
                as="select"
                label={t("register.gender")}
                name="gender"
                error={fieldErrors.gender}
                value={form.gender}
                onChange={handleChange}
                required
              >
                <option value="">{t("register.selectGender")}</option>
                <option value="0">{t("register.male")}</option>
                <option value="1">{t("register.female")}</option>
              </TextField>

              <TextField
                label={t("register.dateOfBirth")}
                type="date"
                name="dateOfBirth"
                min={birthLimits.min}
                max={birthLimits.max}
                error={fieldErrors.dateOfBirth}
                value={form.dateOfBirth}
                onChange={handleChange}
                required
              />
            </div>

          </div>

          <Button type="submit" icon={UserPlus} fullWidth style={{ marginTop: "26px" }}>
            {t("register.createAccount")}
          </Button>

          {error && <div role="alert" style={errorBox}>{error}</div>}

          <p style={terms}>
            <Trans
              i18nKey="register.terms"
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

export default Register;


/* PAGE */

const pageContainer = {
  minHeight: "100vh",
  boxSizing: "border-box",
  display: "flex",
  padding: "24px",
  background: "#F5F5DC",
  color: "#32251F",
  fontFamily: "var(--rf-font)"
};


/* TEXT */

const overline = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1.8px",
  color: "#A0522D"
};


/* SIGN UP AREA */

const formArea = {
  flex: 1,
  minWidth: 0,
  boxSizing: "border-box",
  display: "flex",
  flexDirection: "column",
  alignItems: "center",
  padding: "8px 88px"
};

const loginPrompt = {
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

const registerForm = {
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
  gap: "18px"
};

const fieldRow = {
  display: "flex",
  gap: "16px"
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


/* ERROR */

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

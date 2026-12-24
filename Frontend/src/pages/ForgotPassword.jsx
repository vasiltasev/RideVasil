import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Mail, Send } from "lucide-react";
import api from "../api/axios";
import AuthFormLayout from "../components/AuthFormLayout";
import { authStyles as s } from "../components/authStyles";
import Button from "../components/ui/Button";
import TextField from "../components/ui/TextField";
import { emailError } from "../utils/validation";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";

// "Forgot password?" -> we email a link to /reset-password.
// The answer is always the same, so this page never reveals whether an email is registered.
export default function ForgotPassword() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [fieldError, setFieldError] = useState("");
  const [error, setError] = useState("");
  const [sentMessage, setSentMessage] = useState("");
  const [busy, setBusy] = useState(false);

  const submit = async (e) => {
    e.preventDefault();
    setError("");

    const problem = emailError(email);
    setFieldError(problem);
    if (problem) return;

    setBusy(true);
    try {
      const res = await api.post("/users/forgot-password", { email });
      setSentMessage(res.data?.message || i18n.t("forgotPassword.ifAnAccountExistsFor"));
    } catch (err) {
      setError(err.response?.data?.message || i18n.t("common.somethingWentWrongPleaseTry"));
    } finally {
      setBusy(false);
    }
  };

  return (
    <AuthFormLayout>
      <div>
        <div style={s.overline}>{t("forgotPassword.forgotPasswordLabel")}</div>
        <h1 style={s.title}>{t("forgotPassword.letsGetYouBackIn")}</h1>
        <p style={s.subtitle}>{t("forgotPassword.enterTheEmailYouRegistered")}</p>
      </div>

      {sentMessage ? (
        <>
          <div role="status" style={s.successBox}>{sentMessage}</div>
          <p style={{ ...s.subtitle, fontSize: "14px" }}>{t("forgotPassword.theLinkWorksFor1")}</p>
          <div style={{ display: "flex", gap: "12px", flexWrap: "wrap", marginTop: "20px" }}>
            <Button onClick={() => navigate("/login")}>{t("forgotPassword.backToLogIn")}</Button>
            <Button variant="secondary" onClick={() => { setSentMessage(""); }}>{t("forgotPassword.tryAgain")}</Button>
          </div>
        </>
      ) : (
        <form onSubmit={submit} noValidate>
          <div style={s.fields}>
            <TextField
              label={t("common.emailAddress")}
              icon={Mail}
              type="email"
              placeholder="you@example.com"
              value={email}
              maxLength={100}
              onChange={(e) => { setEmail(e.target.value); setFieldError(""); }}
              error={fieldError}
            />
          </div>

          <Button type="submit" icon={Send} fullWidth disabled={busy} style={{ marginTop: "26px" }}>
            {busy ? t("common.sending") : t("forgotPassword.sendResetLink")}
          </Button>

          {error && <div role="alert" style={s.errorBox}>{error}</div>}
        </form>
      )}
    </AuthFormLayout>
  );
}

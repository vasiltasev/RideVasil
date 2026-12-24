import { useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { Check, Eye, EyeOff } from "lucide-react";
import api from "../api/axios";
import AuthFormLayout from "../components/AuthFormLayout";
import { authStyles as s } from "../components/authStyles";
import Button from "../components/ui/Button";
import TextField from "../components/ui/TextField";
import { passwordError } from "../utils/validation";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";

// Opened from the "Reset your password" email: /reset-password?token=...
export default function ResetPassword() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const token = params.get("token") || "";

  const [form, setForm] = useState({ password: "", repeat: "" });
  const [fieldErrors, setFieldErrors] = useState({});
  const [error, setError] = useState("");
  const [linkProblem, setLinkProblem] = useState(!token);
  const [busy, setBusy] = useState(false);
  const [show, setShow] = useState(false);

  const setField = (name, value) => {
    setForm(prev => ({ ...prev, [name]: value }));
    setFieldErrors(prev => ({ ...prev, [name]: "" }));
  };

  const submit = async (e) => {
    e.preventDefault();
    setError("");

    const errors = {
      password: passwordError(form.password, i18n.t("common.newPassword")),
      repeat: form.repeat !== form.password ? i18n.t("resetPassword.theTwoPasswordsDontMatch") : ""
    };
    setFieldErrors(errors);
    if (errors.password || errors.repeat) return;

    setBusy(true);
    try {
      await api.post("/users/reset-password", { token, newPassword: form.password });
      // the old login is gone everywhere, so start from the login page
      localStorage.removeItem("token");
      localStorage.removeItem("refreshToken");
      navigate("/login", { state: { passwordReset: true } });
    } catch (err) {
      const message = err.response?.data?.message || i18n.t("common.somethingWentWrongPleaseTry");
      if (/link is invalid or has expired|врската е неважечка/i.test(message)) setLinkProblem(true);
      else setError(message);
    } finally {
      setBusy(false);
    }
  };

  const eye = (
    <button type="button" className="rf-icon-button" onClick={() => setShow(v => !v)}
      aria-label={show ? t("resetPassword.hidePasswords") : t("resetPassword.showPasswords")} style={s.iconButton}>
      {show ? <EyeOff size={17} strokeWidth={1.5} /> : <Eye size={17} strokeWidth={1.5} />}
    </button>
  );

  return (
    <AuthFormLayout>
      <div>
        <div style={s.overline}>{t("resetPassword.resetPasswordLabel")}</div>
        <h1 style={s.title}>{t("resetPassword.chooseANewPassword")}</h1>
        <p style={s.subtitle}>{t("resetPassword.useAtLeast8Characters")}</p>
      </div>

      {linkProblem ? (
        <>
          <div role="alert" style={s.errorBox}>{t("resetPassword.thisLinkIsInvalidOr")}</div>
          <div style={{ marginTop: "20px" }}>
            <Button onClick={() => navigate("/forgot-password")}>{t("common.sendMeANewLink")}</Button>
          </div>
        </>
      ) : (
        <form onSubmit={submit} noValidate>
          <div style={s.fields}>
            <TextField
              label={t("common.newPassword")}
              type={show ? "text" : "password"}
              placeholder={t("resetPassword.atLeast8Characters")}
              maxLength={100}
              value={form.password}
              onChange={(e) => setField("password", e.target.value)}
              error={fieldErrors.password}
              endAdornment={eye}
            />
            <TextField
              label={t("resetPassword.repeatNewPassword")}
              type={show ? "text" : "password"}
              placeholder={t("resetPassword.typeItAgain")}
              maxLength={100}
              value={form.repeat}
              onChange={(e) => setField("repeat", e.target.value)}
              error={fieldErrors.repeat}
            />
          </div>

          <Button type="submit" icon={Check} fullWidth disabled={busy} style={{ marginTop: "26px" }}>
            {busy ? t("common.saving") : t("resetPassword.saveNewPassword")}
          </Button>

          {error && <div role="alert" style={s.errorBox}>{error}</div>}
        </form>
      )}
    </AuthFormLayout>
  );
}

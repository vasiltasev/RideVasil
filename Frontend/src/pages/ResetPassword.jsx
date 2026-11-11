import { useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { Check, Eye, EyeOff } from "lucide-react";
import api from "../api/axios";
import AuthFormLayout from "../components/AuthFormLayout";
import { authStyles as s } from "../components/authStyles";
import Button from "../components/ui/Button";
import TextField from "../components/ui/TextField";
import { passwordError } from "../utils/validation";

// Opened from the "Reset your password" email: /reset-password?token=...
export default function ResetPassword() {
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
      password: passwordError(form.password, "New password"),
      repeat: form.repeat !== form.password ? "The two passwords don't match" : ""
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
      const message = err.response?.data?.message || "Something went wrong. Please try again.";
      if (/link is invalid or has expired/i.test(message)) setLinkProblem(true);
      else setError(message);
    } finally {
      setBusy(false);
    }
  };

  const eye = (
    <button type="button" className="rf-icon-button" onClick={() => setShow(v => !v)}
      aria-label={show ? "Hide passwords" : "Show passwords"} style={s.iconButton}>
      {show ? <EyeOff size={17} strokeWidth={1.5} /> : <Eye size={17} strokeWidth={1.5} />}
    </button>
  );

  return (
    <AuthFormLayout>
      <div>
        <div style={s.overline}>RESET PASSWORD</div>
        <h1 style={s.title}>Choose a new password.</h1>
        <p style={s.subtitle}>Use at least 8 characters with a letter and a number. You’ll be logged out on your other devices.</p>
      </div>

      {linkProblem ? (
        <>
          <div role="alert" style={s.errorBox}>This link is invalid or has expired. Reset links work once and only for 1 hour.</div>
          <div style={{ marginTop: "20px" }}>
            <Button onClick={() => navigate("/forgot-password")}>Send me a new link</Button>
          </div>
        </>
      ) : (
        <form onSubmit={submit} noValidate>
          <div style={s.fields}>
            <TextField
              label="New password"
              type={show ? "text" : "password"}
              placeholder="At least 8 characters"
              maxLength={100}
              value={form.password}
              onChange={(e) => setField("password", e.target.value)}
              error={fieldErrors.password}
              endAdornment={eye}
            />
            <TextField
              label="Repeat new password"
              type={show ? "text" : "password"}
              placeholder="Type it again"
              maxLength={100}
              value={form.repeat}
              onChange={(e) => setField("repeat", e.target.value)}
              error={fieldErrors.repeat}
            />
          </div>

          <Button type="submit" icon={Check} fullWidth disabled={busy} style={{ marginTop: "26px" }}>
            {busy ? "Saving…" : "Save new password"}
          </Button>

          {error && <div role="alert" style={s.errorBox}>{error}</div>}
        </form>
      )}
    </AuthFormLayout>
  );
}

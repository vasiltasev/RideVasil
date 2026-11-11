import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Mail, Send } from "lucide-react";
import api from "../api/axios";
import AuthFormLayout from "../components/AuthFormLayout";
import { authStyles as s } from "../components/authStyles";
import Button from "../components/ui/Button";
import TextField from "../components/ui/TextField";
import { emailError } from "../utils/validation";

// "Forgot password?" -> we email a link to /reset-password.
// The answer is always the same, so this page never reveals whether an email is registered.
export default function ForgotPassword() {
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
      setSentMessage(res.data?.message || "If an account exists for that email, we sent a link to reset the password.");
    } catch (err) {
      setError(err.response?.data?.message || "Something went wrong. Please try again.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <AuthFormLayout>
      <div>
        <div style={s.overline}>FORGOT PASSWORD</div>
        <h1 style={s.title}>Let’s get you back in.</h1>
        <p style={s.subtitle}>Enter the email you registered with and we’ll send you a link to choose a new password.</p>
      </div>

      {sentMessage ? (
        <>
          <div role="status" style={s.successBox}>{sentMessage}</div>
          <p style={{ ...s.subtitle, fontSize: "14px" }}>The link works for 1 hour. Didn’t get it? Wait a minute, check your spam folder, then try again.</p>
          <div style={{ display: "flex", gap: "12px", flexWrap: "wrap", marginTop: "20px" }}>
            <Button onClick={() => navigate("/login")}>Back to log in</Button>
            <Button variant="secondary" onClick={() => { setSentMessage(""); }}>Try again</Button>
          </div>
        </>
      ) : (
        <form onSubmit={submit} noValidate>
          <div style={s.fields}>
            <TextField
              label="Email address"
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
            {busy ? "Sending…" : "Send reset link"}
          </Button>

          {error && <div role="alert" style={s.errorBox}>{error}</div>}
        </form>
      )}
    </AuthFormLayout>
  );
}

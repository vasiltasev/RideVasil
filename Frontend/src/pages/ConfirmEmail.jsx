import { useEffect, useRef, useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { MailCheck, Send } from "lucide-react";
import api from "../api/axios";
import AuthFormLayout from "../components/AuthFormLayout";
import { authStyles as s } from "../components/authStyles";
import Button from "../components/ui/Button";

// Opened from the "Confirm your email" message: /confirm-email?token=...
export default function ConfirmEmail() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const token = params.get("token") || "";
  const loggedIn = !!localStorage.getItem("token");

  const [state, setState] = useState(token ? "checking" : "invalid"); // checking | done | invalid
  const [resend, setResend] = useState({ busy: false, message: "", error: "" });

  // In development React (StrictMode) runs effects twice; the link works only once,
  // so this ref makes sure it is sent to the backend a single time.
  const sent = useRef(false);

  useEffect(() => {
    if (!token || sent.current) return;
    sent.current = true;

    api.post("/users/confirm-email", { token })
      .then(() => {
        setState("done");
        // lets the Navbar hide the "confirm your email" banner (if this tab is logged in)
        window.dispatchEvent(new Event("rf-profile-updated"));
      })
      .catch(() => setState("invalid"));
  }, [token]);

  const sendNewLink = async () => {
    setResend({ busy: true, message: "", error: "" });
    try {
      const res = await api.post("/users/send-confirmation");
      setResend({ busy: false, message: res.data?.message || "We sent you a new link.", error: "" });
    } catch (err) {
      setResend({ busy: false, message: "", error: err.response?.data?.message || "Could not send a new link." });
    }
  };

  return (
    <AuthFormLayout>
      <div>
        <div style={s.overline}>CONFIRM EMAIL</div>
        <h1 style={s.title}>
          {state === "checking" && "Checking your link…"}
          {state === "done" && "You’re all set."}
          {state === "invalid" && "This link didn’t work."}
        </h1>
      </div>

      {state === "done" && (
        <>
          <div role="status" style={{ ...s.successBox, display: "flex", gap: "10px", alignItems: "center" }}>
            <MailCheck size={18} strokeWidth={1.75} />
            Your email is confirmed. You can now create rides and request seats.
          </div>
          <div style={{ marginTop: "20px" }}>
            <Button onClick={() => navigate(loggedIn ? "/" : "/login")}>{loggedIn ? "Find a ride" : "Log in"}</Button>
          </div>
        </>
      )}

      {state === "invalid" && (
        <>
          <p style={s.subtitle}>
            Confirmation links work once and expire after 24 hours. If you already confirmed your email, you don’t need to do anything.
          </p>
          <div style={{ display: "flex", gap: "12px", flexWrap: "wrap", marginTop: "20px" }}>
            {loggedIn ? (
              <Button icon={Send} onClick={sendNewLink} disabled={resend.busy}>{resend.busy ? "Sending…" : "Send me a new link"}</Button>
            ) : (
              <Button onClick={() => navigate("/login")}>Log in to get a new link</Button>
            )}
          </div>
          {resend.message && <div role="status" style={s.successBox}>{resend.message}</div>}
          {resend.error && <div role="alert" style={s.errorBox}>{resend.error}</div>}
        </>
      )}
    </AuthFormLayout>
  );
}

import { useEffect, useRef, useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { MailCheck, Send } from "lucide-react";
import api from "../api/axios";
import AuthFormLayout from "../components/AuthFormLayout";
import { authStyles as s } from "../components/authStyles";
import Button from "../components/ui/Button";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";

// Opened from the "Confirm your email" message: /confirm-email?token=...
export default function ConfirmEmail() {
  const { t } = useTranslation();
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
      setResend({ busy: false, message: res.data?.message || i18n.t("common.weSentYouANew"), error: "" });
    } catch (err) {
      setResend({ busy: false, message: "", error: err.response?.data?.message || i18n.t("confirmEmail.couldNotSendANew") });
    }
  };

  return (
    <AuthFormLayout>
      <div>
        <div style={s.overline}>{t("confirmEmail.confirmEmailLabel")}</div>
        <h1 style={s.title}>
          {state === "checking" && t("confirmEmail.checkingYourLink")}
          {state === "done" && t("confirmEmail.youreAllSet")}
          {state === "invalid" && t("confirmEmail.thisLinkDidntWork")}
        </h1>
      </div>

      {state === "done" && (
        <>
          <div role="status" style={{ ...s.successBox, display: "flex", gap: "10px", alignItems: "center" }}>
            <MailCheck size={18} strokeWidth={1.75} />
            {t("confirmEmail.yourEmailIsConfirmedYou")}
          </div>
          <div style={{ marginTop: "20px" }}>
            <Button onClick={() => navigate(loggedIn ? "/" : "/login")}>{loggedIn ? t("common.findRide") : t("common.logIn")}</Button>
          </div>
        </>
      )}

      {state === "invalid" && (
        <>
          <p style={s.subtitle}>
            {t("confirmEmail.confirmationLinksWorkOnceAnd")}
          </p>
          <div style={{ display: "flex", gap: "12px", flexWrap: "wrap", marginTop: "20px" }}>
            {loggedIn ? (
              <Button icon={Send} onClick={sendNewLink} disabled={resend.busy}>{resend.busy ? t("common.sending") : t("common.sendMeANewLink")}</Button>
            ) : (
              <Button onClick={() => navigate("/login")}>{t("confirmEmail.logInToGetA")}</Button>
            )}
          </div>
          {resend.message && <div role="status" style={s.successBox}>{resend.message}</div>}
          {resend.error && <div role="alert" style={s.errorBox}>{resend.error}</div>}
        </>
      )}
    </AuthFormLayout>
  );
}

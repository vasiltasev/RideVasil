import { useState } from "react";
import { MailWarning } from "lucide-react";
import api from "../api/axios";
import Button from "./ui/Button";
import { Trans, useTranslation } from "react-i18next";
import i18n from "../i18n";

// Shown under the top bar until the user confirms their email (soft verification:
// they can browse, but creating rides and requesting seats need a confirmed email).
export default function VerifyEmailBanner({ email }) {
  const { t } = useTranslation();
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState(null); // { type: "success" | "error", text }

  const resend = async () => {
    setBusy(true);
    setMessage(null);
    try {
      const res = await api.post("/users/send-confirmation");
      setMessage({ type: "success", text: res.data?.message || i18n.t("common.weSentYouANew") });
    } catch (err) {
      setMessage({ type: "error", text: err.response?.data?.message || i18n.t("verifyEmail.couldNotSendTheEmail") });
    } finally {
      setBusy(false);
    }
  };

  return (
    <div role="status" style={banner}>
      <div style={iconBox}><MailWarning size={18} strokeWidth={1.75} color="var(--rf-coral)" /></div>
      <div style={{ flex: "1 1 260px", minWidth: 0 }}>
        <strong>{t("verifyEmail.pleaseConfirmYourEmail")}</strong>{" "}
        <Trans i18nKey="verifyEmail.text" values={{ email }} components={{ b: <strong /> }} />
        {message && (
          <div style={{ marginTop: "4px", color: message.type === "error" ? "var(--rf-text-danger)" : "var(--rf-text-success)" }}>
            {message.text}
          </div>
        )}
      </div>
      <Button variant="secondary" onClick={resend} disabled={busy} style={{ height: "36px", padding: "0 14px", fontSize: "13px" }}>
        {busy ? t("common.sending") : t("verifyEmail.resendEmail")}
      </Button>
    </div>
  );
}

const banner = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px",
  padding: "12px clamp(20px, 4vw, 56px)",
  background: "var(--rf-accent-soft)",
  borderBottom: "1px solid var(--rf-border)",
  fontFamily: "var(--rf-font)",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const iconBox = {
  width: "32px",
  height: "32px",
  flexShrink: 0,
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "10px",
  background: "var(--rf-surface)"
};

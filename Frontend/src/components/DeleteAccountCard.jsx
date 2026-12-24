import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Lock, Trash2 } from "lucide-react";
import api from "../api/axios";
import { logout } from "../api/auth";
import Button from "./ui/Button";
import TextField from "./ui/TextField";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";

// "Delete account" section at the bottom of Profile. Asks for the password, then closes the account
// (same as when the admin deletes it) and goes to the login page.
export default function DeleteAccountCard() {
  const { t } = useTranslation();
  const [open, setOpen] = useState(false);

  return (
    <div style={card}>
      <h2 style={title}>{t("deleteAccount.deleteAccount")}</h2>
      <p style={text}>
        {t("deleteAccount.yourUpcomingRidesAreCancelled")}
      </p>
      <Button variant="danger" icon={Trash2} onClick={() => setOpen(true)} style={{ alignSelf: "flex-start" }}>
        {t("deleteAccount.deleteMyAccount")}
      </Button>

      {open && <DeleteAccountDialog onClose={() => setOpen(false)} />}
    </div>
  );
}

function DeleteAccountDialog({ onClose }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    const handleKey = (e) => {
      if (e.key === "Escape" && !busy) onClose();
    };

    document.addEventListener("keydown", handleKey);
    return () => document.removeEventListener("keydown", handleKey);
  }, [busy, onClose]);

  const submit = async (e) => {
    e.preventDefault();
    if (!password) return;

    setBusy(true);
    setError("");
    try {
      await api.post("/users/delete-account", { password });
      logout();
      navigate("/login", { state: { accountDeleted: true } });
    } catch (err) {
      setError(err.response?.data?.message || i18n.t("deleteAccount.yourAccountCouldNotBe"));
      setBusy(false);
    }
  };

  return (
    <div style={overlay} onMouseDown={() => !busy && onClose()}>
      <form
        role="dialog"
        aria-modal="true"
        aria-labelledby="rf-delete-account-title"
        style={dialog}
        onMouseDown={(e) => e.stopPropagation()}
        onSubmit={submit}
      >
        <h2 id="rf-delete-account-title" style={title}>{t("deleteAccount.deleteYourAccount")}</h2>
        <p style={text}>
          {t("deleteAccount.thisCantBeUndoneEnter")}
        </p>

        <TextField
          label={t("common.password")}
          icon={Lock}
          type="password"
          autoComplete="current-password"
          placeholder={t("deleteAccount.yourCurrentPassword")}
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          autoFocus
        />

        {error && <div role="alert" style={errorBox}>{error}</div>}

        <div style={actions}>
          <Button variant="secondary" onClick={onClose} disabled={busy}>{t("common.cancel")}</Button>
          <Button type="submit" variant="danger" icon={Trash2} disabled={!password || busy}>
            {busy ? t("common.deleting") : t("deleteAccount.deleteAccount")}
          </Button>
        </div>
      </form>
    </div>
  );
}

const card = {
  display: "flex",
  flexDirection: "column",
  gap: "12px",
  padding: "28px",
  borderRadius: "18px",
  border: "1px solid var(--rf-danger-soft)",
  background: "var(--rf-surface)"
};

const title = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const text = {
  margin: 0,
  fontSize: "14px",
  lineHeight: 1.5,
  color: "var(--rf-text-secondary)"
};

const overlay = {
  position: "fixed",
  inset: 0,
  zIndex: 100,
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  padding: "20px",
  background: "rgba(50, 37, 31, 0.35)"
};

const dialog = {
  boxSizing: "border-box",
  width: "100%",
  maxWidth: "440px",
  display: "flex",
  flexDirection: "column",
  gap: "14px",
  padding: "28px",
  borderRadius: "18px",
  background: "var(--rf-surface)",
  boxShadow: "0 12px 32px rgba(50, 37, 31, 0.18)",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const errorBox = {
  padding: "10px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "14px"
};

const actions = {
  display: "flex",
  justifyContent: "flex-end",
  flexWrap: "wrap",
  gap: "12px",
  paddingTop: "4px"
};

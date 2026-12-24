import { useEffect, useState } from "react";
import { Flag, ShieldCheck } from "lucide-react";
import api from "../api/axios";
import Button from "./ui/Button";
import { OTHER_REASON, REPORT_REASONS } from "../content/reportReasons";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";

const MAX_COMMENT = 500;

// "Report <name>" form shown on a user's profile. Render it only while open (the parent mounts it),
// so the form starts empty every time. The reported user is never told who reported them.
export default function ReportUserDialog({ userId, userName, onClose }) {
  const { t } = useTranslation();
  const [reason, setReason] = useState(null);
  const [comment, setComment] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [sent, setSent] = useState(false);

  useEffect(() => {
    const handleKey = (e) => {
      if (e.key === "Escape" && !busy) onClose();
    };

    document.addEventListener("keydown", handleKey);
    return () => document.removeEventListener("keydown", handleKey);
  }, [busy, onClose]);

  const needsComment = reason === OTHER_REASON;
  const canSend = reason !== null && (!needsComment || comment.trim().length > 0) && !busy;

  const submit = async (e) => {
    e.preventDefault();
    if (!canSend) return;

    setBusy(true);
    setError("");
    try {
      await api.post("/reports", { reportedUserId: userId, reason, comment: comment.trim() || null });
      setSent(true);
    } catch (err) {
      setError(err.response?.data?.message || i18n.t("reportUser.theReportCouldNotBe"));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div style={overlay} onMouseDown={() => !busy && onClose()}>
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="rf-report-title"
        style={dialog}
        onMouseDown={(e) => e.stopPropagation()}
      >
        {sent ? (
          <>
            <div style={doneIcon}><ShieldCheck size={26} strokeWidth={1.75} color="var(--rf-text-success)" /></div>
            <h2 id="rf-report-title" style={title}>{t("reportUser.thanksWeGotYourReport")}</h2>
            <p style={text}>
              {t("reportUser.sentText", { name: userName })}
            </p>
            <div style={actions}>
              <Button onClick={onClose} autoFocus>{t("reportUser.close")}</Button>
            </div>
          </>
        ) : (
          <form onSubmit={submit} style={{ display: "contents" }}>
            <h2 id="rf-report-title" style={title}>{t("common.reportUser", { name: userName })}</h2>
            <p style={text}>{t("reportUser.intro", { name: userName })}</p>

            <fieldset style={fieldset}>
              <legend style={legend}>{t("reportUser.whatHappened")}</legend>
              {REPORT_REASONS.map(r => {
                const checked = reason === r.value;
                return (
                  <label key={r.value} style={{ ...option, ...(checked ? optionChecked : null) }}>
                    <input
                      type="radio"
                      name="report-reason"
                      value={r.value}
                      checked={checked}
                      onChange={() => setReason(r.value)}
                      style={radio}
                    />
                    <span>
                      <span style={optionLabel}>{t(`reportReasons.${r.key}.label`)}</span>
                      <span style={optionHint}>{t(`reportReasons.${r.key}.hint`)}</span>
                    </span>
                  </label>
                );
              })}
            </fieldset>

            <label style={commentLabel}>
              <span>{needsComment ? t("reportUser.detailsRequired") : t("reportUser.detailsOptional")}</span>
              <textarea
                style={textarea}
                maxLength={MAX_COMMENT}
                value={comment}
                placeholder={t("reportUser.whenAndOnWhichRide")}
                onChange={(e) => setComment(e.target.value)}
              />
              <span style={counter}>{comment.length}/{MAX_COMMENT}</span>
            </label>

            {error && <div role="alert" style={errorBox}>{error}</div>}

            <div style={actions}>
              <Button variant="secondary" onClick={onClose} disabled={busy}>{t("common.cancel")}</Button>
              <Button type="submit" variant="danger" icon={Flag} disabled={!canSend}>
                {busy ? t("common.sending") : t("reportUser.sendReport")}
              </Button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}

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
  maxWidth: "520px",
  maxHeight: "calc(100vh - 40px)",
  overflowY: "auto",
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

const title = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45
};

const text = {
  margin: 0,
  fontSize: "14px",
  lineHeight: 1.5,
  color: "var(--rf-text-secondary)"
};

const fieldset = {
  margin: 0,
  padding: 0,
  border: "none",
  display: "flex",
  flexDirection: "column",
  gap: "8px"
};

const legend = {
  marginBottom: "8px",
  padding: 0,
  fontSize: "13px",
  fontWeight: 700
};

const option = {
  display: "flex",
  alignItems: "flex-start",
  gap: "12px",
  padding: "10px 14px",
  border: "1px solid var(--rf-border)",
  borderRadius: "10px",
  background: "var(--rf-field)",
  cursor: "pointer"
};

const optionChecked = {
  borderColor: "var(--rf-coral)",
  background: "var(--rf-accent-soft)"
};

const radio = {
  marginTop: "3px",
  accentColor: "var(--rf-coral)"
};

const optionLabel = {
  display: "block",
  fontSize: "14px",
  fontWeight: 700
};

const optionHint = {
  display: "block",
  marginTop: "2px",
  fontSize: "12px",
  lineHeight: 1.4,
  color: "var(--rf-text-secondary)"
};

const commentLabel = {
  display: "flex",
  flexDirection: "column",
  gap: "6px",
  fontSize: "13px",
  fontWeight: 700
};

const textarea = {
  boxSizing: "border-box",
  width: "100%",
  minHeight: "88px",
  padding: "12px 14px",
  border: "1px solid var(--rf-border)",
  borderRadius: "10px",
  background: "var(--rf-field)",
  color: "var(--rf-text)",
  fontFamily: "var(--rf-font)",
  fontSize: "14px",
  fontWeight: 400,
  lineHeight: 1.45,
  resize: "vertical"
};

const counter = {
  alignSelf: "flex-end",
  fontSize: "12px",
  fontWeight: 400,
  color: "var(--rf-text-secondary)"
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

const doneIcon = {
  width: "52px",
  height: "52px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "50%",
  background: "var(--rf-success-soft)"
};

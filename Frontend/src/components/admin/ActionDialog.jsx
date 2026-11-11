import { useEffect, useState } from "react";
import Button from "../ui/Button";
import { textarea } from "./adminStyles";

// Confirmation for admin actions, optionally with a reason (shown to the user and kept in the audit log).
// Render it only while open (the parent mounts it), so the reason starts empty every time.
export default function ActionDialog({
  title,
  description,
  confirmLabel = "Confirm",
  confirmVariant = "danger",
  withReason = false,
  reasonLabel = "Reason",
  reasonPlaceholder = "Optional – the user will see this",
  busy = false,
  error = "",
  children,
  onConfirm,
  onCancel
}) {
  const [reason, setReason] = useState("");

  useEffect(() => {
    const handleKey = (e) => {
      if (e.key === "Escape" && !busy) onCancel();
    };

    document.addEventListener("keydown", handleKey);
    return () => document.removeEventListener("keydown", handleKey);
  }, [busy, onCancel]);

  return (
    <div style={overlay} onMouseDown={() => !busy && onCancel()}>
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="rf-admin-dialog-title"
        style={dialog}
        onMouseDown={(e) => e.stopPropagation()}
      >
        <h2 id="rf-admin-dialog-title" style={titleStyle}>{title}</h2>
        {description && <div style={descriptionStyle}>{description}</div>}

        {/* extra fields (e.g. suspension length, message text, edit form) */}
        {children}

        {withReason && (
          <label style={reasonField}>
            <span>{reasonLabel}</span>
            <textarea
              style={textarea}
              maxLength={200}
              placeholder={reasonPlaceholder}
              value={reason}
              onChange={(e) => setReason(e.target.value)}
            />
          </label>
        )}

        {error && <div role="alert" style={errorText}>{error}</div>}

        <div style={actions}>
          <Button variant="secondary" onClick={onCancel} disabled={busy}>Cancel</Button>
          <Button variant={confirmVariant} onClick={() => onConfirm(reason.trim())} disabled={busy} autoFocus={!withReason && !children}>
            {busy ? "Working…" : confirmLabel}
          </Button>
        </div>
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
  maxWidth: "480px",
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

const titleStyle = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45
};

const descriptionStyle = {
  fontSize: "14px",
  lineHeight: 1.5,
  color: "var(--rf-text-secondary)"
};

const reasonField = {
  display: "flex",
  flexDirection: "column",
  gap: "6px",
  fontSize: "13px",
  fontWeight: 700
};

const errorText = {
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
  paddingTop: "6px"
};

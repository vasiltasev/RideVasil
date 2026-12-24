import { useEffect } from "react";
import Button from "./Button";
import { useTranslation } from "react-i18next";

// Ride Fixer confirmation dialog (Figma "Dialog"); replaces window.confirm()
export default function ConfirmDialog({
  open,
  title,
  description,
  confirmLabel,
  cancelLabel,
  confirmVariant = "primary",
  busy = false,
  onConfirm,
  onCancel
}) {
  const { t } = useTranslation();

  // Escape closes the dialog
  useEffect(() => {
    if (!open) return;

    const handleKey = (e) => {
      if (e.key === "Escape" && !busy) onCancel();
    };

    document.addEventListener("keydown", handleKey);
    return () => document.removeEventListener("keydown", handleKey);
  }, [open, busy, onCancel]);

  if (!open) return null;

  return (
    <div style={overlay} onMouseDown={() => !busy && onCancel()}>
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="rf-dialog-title"
        style={dialog}
        onMouseDown={(e) => e.stopPropagation()}
      >
        <h2 id="rf-dialog-title" style={titleStyle}>{title}</h2>
        {description && <p style={descriptionStyle}>{description}</p>}

        <div style={actions}>
          <Button variant="secondary" onClick={onCancel} disabled={busy}>
            {cancelLabel ?? t("common.cancel")}
          </Button>
          <Button variant={confirmVariant} onClick={onConfirm} disabled={busy} autoFocus>
            {confirmLabel ?? t("confirmDialog.confirm")}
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
  maxWidth: "440px",
  display: "flex",
  flexDirection: "column",
  gap: "12px",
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
  margin: 0,
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const actions = {
  display: "flex",
  justifyContent: "flex-end",
  flexWrap: "wrap",
  gap: "12px",
  paddingTop: "12px"
};

// shared text and message styles for the pages that use this layout
export const authStyles = {
  overline: {
    fontSize: "11px",
    fontWeight: 700,
    letterSpacing: "1.8px",
    color: "var(--rf-text-accent)"
  },
  title: {
    margin: "12px 0 0",
    fontSize: "40px",
    fontWeight: 900,
    lineHeight: 1.2,
    letterSpacing: "-1px",
    color: "var(--rf-text)"
  },
  subtitle: {
    margin: "12px 0 0",
    fontSize: "16px",
    lineHeight: 1.45,
    color: "var(--rf-text-secondary)"
  },
  fields: {
    marginTop: "26px",
    display: "flex",
    flexDirection: "column",
    gap: "20px"
  },
  successBox: {
    marginTop: "20px",
    padding: "12px 14px",
    borderRadius: "10px",
    background: "var(--rf-success-soft)",
    color: "var(--rf-text-success)",
    fontSize: "14px",
    fontWeight: 700,
    lineHeight: 1.45
  },
  errorBox: {
    marginTop: "16px",
    padding: "12px 14px",
    borderRadius: "10px",
    background: "var(--rf-danger-soft)",
    color: "var(--rf-text-danger)",
    fontSize: "13px",
    fontWeight: 700,
    lineHeight: 1.45
  },
  iconButton: {
    display: "flex",
    padding: 0,
    border: "none",
    borderRadius: 0,
    background: "none",
    color: "var(--rf-text-secondary)",
    cursor: "pointer"
  }
};

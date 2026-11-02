// Shared inline styles for the admin pages (same tokens as the rest of the app)

export const page = {
  boxSizing: "border-box",
  width: "100%",
  maxWidth: "1240px",
  margin: "0 auto",
  padding: "36px 56px 64px",
  display: "flex",
  flexDirection: "column",
  gap: "24px",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

export const eyebrow = {
  fontSize: "12px",
  fontWeight: 700,
  letterSpacing: "1.2px",
  textTransform: "uppercase",
  color: "var(--rf-text-accent)"
};

export const pageTitle = {
  margin: "4px 0 0",
  fontSize: "32px",
  fontWeight: 700,
  lineHeight: 1.2
};

export const subtitle = {
  margin: "6px 0 0",
  fontSize: "15px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

export const toolbar = {
  display: "flex",
  alignItems: "flex-end",
  flexWrap: "wrap",
  gap: "12px"
};

export const tableWrap = {
  overflowX: "auto",
  border: "1px solid var(--rf-border)",
  borderRadius: "14px",
  background: "var(--rf-surface)"
};

export const table = {
  width: "100%",
  borderCollapse: "collapse",
  fontSize: "14px"
};

export const th = {
  textAlign: "left",
  padding: "12px 16px",
  fontSize: "12px",
  fontWeight: 700,
  letterSpacing: "0.4px",
  whiteSpace: "nowrap",
  color: "var(--rf-text-secondary)",
  background: "var(--rf-muted)",
  borderBottom: "1px solid var(--rf-border)"
};

export const td = {
  padding: "12px 16px",
  borderBottom: "1px solid var(--rf-border)",
  verticalAlign: "middle"
};

export const sectionTitle = {
  margin: 0,
  fontSize: "18px",
  fontWeight: 700
};

export const muted = {
  fontSize: "13px",
  color: "var(--rf-text-secondary)"
};

export const strong = {
  fontWeight: 700
};

export const emptyText = {
  margin: 0,
  padding: "20px",
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

export const linkButton = {
  padding: 0,
  border: "none",
  background: "none",
  color: "var(--rf-text-accent)",
  fontFamily: "inherit",
  fontSize: "inherit",
  fontWeight: 700,
  textAlign: "left",
  cursor: "pointer"
};

export const errorBox = {
  padding: "12px 16px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "14px"
};

export const successBox = {
  padding: "12px 16px",
  borderRadius: "10px",
  background: "var(--rf-success-soft)",
  color: "var(--rf-text-success)",
  fontSize: "14px"
};

export const cardGrid = {
  display: "grid",
  gridTemplateColumns: "repeat(auto-fit, minmax(320px, 1fr))",
  gap: "24px",
  alignItems: "start"
};

export const infoGrid = {
  display: "grid",
  gridTemplateColumns: "repeat(auto-fit, minmax(180px, 1fr))",
  gap: "16px 24px"
};

export const infoLabel = {
  fontSize: "12px",
  fontWeight: 700,
  letterSpacing: "0.4px",
  color: "var(--rf-text-secondary)"
};

export const infoValue = {
  marginTop: "4px",
  fontSize: "15px",
  overflowWrap: "anywhere"
};

export const actionsRow = {
  display: "flex",
  flexWrap: "wrap",
  gap: "12px"
};

export const smallButton = {
  height: "36px",
  padding: "0 12px",
  fontSize: "13px"
};

export const textarea = {
  boxSizing: "border-box",
  width: "100%",
  minHeight: "96px",
  padding: "12px 14px",
  border: "1px solid var(--rf-border)",
  borderRadius: "10px",
  background: "var(--rf-field)",
  color: "var(--rf-text)",
  fontFamily: "var(--rf-font)",
  fontSize: "14px",
  lineHeight: 1.45,
  resize: "vertical"
};

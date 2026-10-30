// Ride Fixer status pill (Figma "Status badge"): success | neutral | accent | danger
export default function StatusBadge({ tone = "neutral", dot = true, children, style }) {
  const t = tones[tone] || tones.neutral;

  return (
    <span style={{ ...badge, background: t.background, color: t.color, ...style }}>
      {dot && <span style={{ ...dotStyle, background: t.color }} />}
      {children}
    </span>
  );
}

const badge = {
  display: "inline-flex",
  alignItems: "center",
  gap: "6px",
  padding: "5px 11px",
  borderRadius: "100px",
  fontFamily: "var(--rf-font)",
  fontSize: "12px",
  fontWeight: 700,
  lineHeight: 1.45,
  whiteSpace: "nowrap"
};

const dotStyle = {
  width: "6px",
  height: "6px",
  borderRadius: "50%"
};

const tones = {
  success: { background: "var(--rf-success-soft)", color: "var(--rf-text-success)" },
  neutral: { background: "var(--rf-muted)", color: "var(--rf-text-secondary)" },
  accent: { background: "var(--rf-accent-soft)", color: "var(--rf-text-accent)" },
  danger: { background: "var(--rf-danger-soft)", color: "var(--rf-text-danger)" }
};

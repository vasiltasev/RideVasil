// Ride Fixer button (Figma "Button" component): 46px tall, optional Lucide icon
export default function Button({
  variant = "primary",
  icon: Icon,
  fullWidth = false,
  type = "button",
  style,
  children,
  ...rest
}) {
  const v = variants[variant] || variants.primary;

  return (
    <button
      type={type}
      className={`rf-btn rf-btn-${variant}`}
      style={{ ...base, ...v, width: fullWidth ? "100%" : undefined, ...style }}
      {...rest}
    >
      {Icon && <Icon size={18} strokeWidth={1.75} color={v.iconColor || v.color} />}
      {children}
    </button>
  );
}

const base = {
  height: "46px",
  boxSizing: "border-box",
  display: "inline-flex",
  alignItems: "center",
  justifyContent: "center",
  gap: "9px",
  padding: "0 18px",
  border: "1px solid transparent",
  borderRadius: "10px",
  fontFamily: "var(--rf-font)",
  fontSize: "14px",
  fontWeight: 700,
  whiteSpace: "nowrap",
  cursor: "pointer",
  transition: "background 0.15s ease, border-color 0.15s ease"
};

const variants = {
  primary: { background: "var(--rf-coral)", color: "#FFFFFF" },
  secondary: { background: "var(--rf-field)", color: "var(--rf-text)", borderColor: "var(--rf-border)", iconColor: "var(--rf-coral)" },
  dark: { background: "var(--rf-brown)", color: "var(--rf-on-inverse)" },
  danger: { background: "var(--rf-danger-soft)", color: "var(--rf-text-danger)" }
};

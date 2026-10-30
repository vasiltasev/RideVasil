import { ChevronDown } from "lucide-react";

// Ride Fixer form field (Figma "Form field" component): label + 48px input box.
// as="select" renders a dropdown (pass <option>s as children).
// endAdornment replaces the icon, e.g. a show/hide password button.
export default function TextField({
  label,
  icon: Icon,
  endAdornment,
  error,
  as = "input",
  children,
  style,
  ...inputProps
}) {
  const isSelect = as === "select";

  return (
    <label style={{ ...field, ...style }}>
      {label && <span style={fieldLabel}>{label}</span>}

      <div
        className={`rf-input-box${error ? " rf-input-box--error" : ""}`}
        style={{ ...inputBox, position: isSelect ? "relative" : undefined }}
      >
        {isSelect ? (
          <select style={select} {...inputProps}>{children}</select>
        ) : (
          <input style={input} {...inputProps} />
        )}

        {isSelect && <ChevronDown size={17} strokeWidth={1.5} color="var(--rf-text-secondary)" style={selectChevron} />}
        {!isSelect && endAdornment}
        {!isSelect && !endAdornment && Icon && <Icon size={17} strokeWidth={1.5} color="var(--rf-text-secondary)" />}
      </div>

      {error && <span style={errorText}>{error}</span>}
    </label>
  );
}

const field = {
  flex: 1,
  minWidth: 0,
  display: "flex",
  flexDirection: "column",
  gap: "8px",
  fontFamily: "var(--rf-font)"
};

const fieldLabel = {
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text)"
};

const inputBox = {
  height: "48px",
  boxSizing: "border-box",
  display: "flex",
  alignItems: "center",
  gap: "10px",
  padding: "0 14px",
  background: "var(--rf-field)",
  border: "1px solid var(--rf-border)",
  borderRadius: "10px",
  transition: "border-color 0.15s ease, box-shadow 0.15s ease"
};

const input = {
  flex: 1,
  minWidth: 0,
  border: "none",
  outline: "none",
  background: "transparent",
  fontFamily: "inherit",
  fontSize: "14px",
  color: "var(--rf-text)"
};

const select = {
  ...input,
  height: "100%",
  paddingRight: "24px",
  appearance: "none",
  cursor: "pointer"
};

const selectChevron = {
  position: "absolute",
  right: "14px",
  pointerEvents: "none"
};

const errorText = {
  fontSize: "12px",
  color: "var(--rf-text-danger)"
};

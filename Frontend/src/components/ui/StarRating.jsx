import { useState } from "react";
import { Star } from "lucide-react";
import { useTranslation } from "react-i18next";

// Ride Fixer star rating. With onChange it is a clickable 1–5 picker (Figma rating buttons);
// without onChange it just shows the value as small stars.
export default function StarRating({ value = 0, onChange, size, label }) {
  const { t } = useTranslation();
  const [hover, setHover] = useState(0);
  const interactive = typeof onChange === "function";
  const shown = interactive && hover ? hover : value;

  if (!interactive) {
    const s = size ?? 16;
    return (
      <span style={readOnlyRow} aria-label={t("starRating.outOf5", { value })}>
        {[1, 2, 3, 4, 5].map(i => (
          <Star
            key={i}
            size={s}
            strokeWidth={1.5}
            color={i <= Math.round(value) ? "var(--rf-coral)" : "var(--rf-border)"}
            fill={i <= Math.round(value) ? "var(--rf-coral)" : "none"}
          />
        ))}
      </span>
    );
  }

  return (
    <div role="radiogroup" aria-label={label ?? t("starRating.label")} style={pickerRow} onMouseLeave={() => setHover(0)}>
      {[1, 2, 3, 4, 5].map(i => {
        const on = i <= shown;
        return (
          <button
            key={i}
            type="button"
            role="radio"
            aria-checked={value === i}
            aria-label={t("starRating.stars", { count: i })}
            onClick={() => onChange(i)}
            onMouseEnter={() => setHover(i)}
            style={{
              ...starButton,
              background: on ? "var(--rf-accent-soft)" : "var(--rf-field)",
              borderColor: i === value ? "var(--rf-coral)" : on ? "transparent" : "var(--rf-border)"
            }}
          >
            <Star size={size ?? 18} strokeWidth={1.5} color="var(--rf-coral)" fill={on ? "var(--rf-coral)" : "none"} />
          </button>
        );
      })}
    </div>
  );
}

const readOnlyRow = {
  display: "inline-flex",
  gap: "2px"
};

const pickerRow = {
  display: "flex",
  gap: "8px"
};

const starButton = {
  width: "38px",
  height: "38px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  padding: 0,
  border: "1px solid var(--rf-border)",
  borderRadius: "10px",
  cursor: "pointer",
  transition: "background 0.1s ease, border-color 0.1s ease"
};

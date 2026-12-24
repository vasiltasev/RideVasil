import { useTranslation } from "react-i18next";

// Ride Fixer avatar (Figma "Avatar"): photo if src is given, otherwise initials
export default function Avatar({ src, name = "", initials, size = 40, style }) {
  const { t } = useTranslation();
  const letters = (initials ?? getInitials(name)) || "?";
  const fontSize = size >= 100 ? "30px" : size >= 40 ? "13px" : "12px";

  return (
    <span
      style={{ ...avatar, width: size, height: size, fontSize, ...style }}
      title={name || undefined}
    >
      {src
        ? <img src={src} alt={name || t("avatar.profilePicture")} style={image} />
        : letters}
    </span>
  );
}

function getInitials(name) {
  return name
    .split(" ")
    .filter(Boolean)
    .slice(0, 2)
    .map(part => part[0].toUpperCase())
    .join("");
}

const avatar = {
  flexShrink: 0,
  boxSizing: "border-box",
  display: "inline-flex",
  alignItems: "center",
  justifyContent: "center",
  overflow: "hidden",
  borderRadius: "50%",
  border: "2px solid var(--rf-surface)",
  background: "var(--rf-accent-soft)",
  color: "var(--rf-text-accent)",
  fontFamily: "var(--rf-font)",
  fontWeight: 700
};

const image = {
  width: "100%",
  height: "100%",
  objectFit: "cover"
};

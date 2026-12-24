import { Route } from "lucide-react";

// Ride Fixer journey mark + wordmark (Figma "Brand logo")
export default function BrandLogo({ onClick }) {
  return (
    <div
      style={{ ...brand, cursor: onClick ? "pointer" : undefined }}
      onClick={onClick}
    >
      <div style={brandMark}>
        <Route size={22} strokeWidth={1.75} color="#FFFFFF" />
      </div>
      <span style={brandName}>ride fixer</span>
    </div>
  );
}

const brand = {
  display: "flex",
  alignItems: "center",
  gap: "11px",
  fontFamily: "'Lato', system-ui, sans-serif"   // the logo looks the same in every language
};

const brandMark = {
  width: "38px",
  height: "38px",
  borderRadius: "10px",
  background: "var(--rf-coral)",
  display: "flex",
  alignItems: "center",
  justifyContent: "center"
};

const brandName = {
  fontSize: "25px",
  fontWeight: 900,
  letterSpacing: "-0.7px",
  color: "var(--rf-text)"
};

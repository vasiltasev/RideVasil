import { useTranslation } from "react-i18next";

// Decorative route card (Figma "Route map"); labels live inside the SVG so they scale with it
export default function RouteMap({ from, to, style }) {
  const { t } = useTranslation();
  return (
    <div style={{ ...mapCard, ...style }}>
      <svg viewBox="0 0 480 230" width="100%" height="100%" preserveAspectRatio="xMidYMid slice" aria-hidden="true" style={{ display: "block" }}>
        <ellipse cx="365" cy="15" rx="165" ry="165" fill="none" stroke="#F2B27C" strokeWidth="1" />
        <ellipse cx="105" cy="210" rx="170" ry="130" fill="none" stroke="#F2B27C" strokeWidth="1" />
        <ellipse cx="105" cy="210" rx="205" ry="160" fill="none" stroke="#F2B27C" strokeWidth="1" />
        <path d="M66 153 C 120 150, 110 70, 170 70 S 230 175, 280 165 S 300 80, 326 58" fill="none" stroke="#E35336" strokeWidth="3" strokeLinecap="round" />
        <circle cx="66" cy="153" r="6" fill="#FBE7D3" stroke="#E35336" strokeWidth="3" />
        <circle cx="326" cy="58" r="7" fill="#E35336" />
        <text x="30" y="190" style={label}>{from}</text>
        <text x="300" y="38" style={label}>{to}</text>
        <text x="452" y="210" textAnchor="end" style={note}>{t("routeMap.theRoadSharedLabel")}</text>
      </svg>
    </div>
  );
}

const mapCard = {
  position: "relative",
  aspectRatio: "480 / 230",
  overflow: "hidden",
  borderRadius: "18px",
  background: "var(--rf-accent-soft)"
};

const label = {
  fontFamily: "var(--rf-font)",
  fontSize: "14px",
  fontWeight: 700,
  fill: "#A0522D"
};

const note = {
  fontFamily: "var(--rf-font)",
  fontSize: "10px",
  fill: "#A0522D"
};

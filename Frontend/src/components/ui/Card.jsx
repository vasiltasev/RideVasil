// Ride Fixer content card: white surface, soft border, rounded corners
export default function Card({ children, style, ...rest }) {
  return (
    <div style={{ ...card, ...style }} {...rest}>
      {children}
    </div>
  );
}

const card = {
  boxSizing: "border-box",
  display: "flex",
  flexDirection: "column",
  gap: "24px",
  padding: "28px",
  background: "var(--rf-surface)",
  border: "1px solid var(--rf-border)",
  borderRadius: "18px",
  boxShadow: "0 1px 2px rgba(0, 0, 0, 0.05)",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

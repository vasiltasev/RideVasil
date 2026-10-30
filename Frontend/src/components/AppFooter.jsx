import { useNavigate } from "react-router-dom";

// Bottom bar shown on every signed-in page (rendered by ProtectedRoute)
export default function AppFooter() {
  const navigate = useNavigate();

  const handleLogout = () => {
    localStorage.removeItem("token");
    navigate("/login");
  };

  return (
    <footer className="rf-footer" style={footer}>
      <span>Ride Fixer · A better way to go together.</span>

      <div style={links}>
        {/* not implemented yet */}
        <button type="button" className="rf-link" style={link}>Help &amp; safety</button>
        <button type="button" className="rf-link" style={link}>Community guidelines</button>
        <button type="button" className="rf-link" style={link} onClick={handleLogout}>Log out</button>
      </div>
    </footer>
  );
}

const footer = {
  boxSizing: "border-box",
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px",
  padding: "24px 56px",
  borderTop: "1px solid var(--rf-border)",
  background: "var(--rf-page)",
  fontFamily: "var(--rf-font)",
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const links = {
  display: "flex",
  gap: "24px"
};

const link = {
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "12px",
  color: "var(--rf-text-secondary)",
  cursor: "pointer"
};

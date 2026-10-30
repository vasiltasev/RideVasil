import { Navigate } from "react-router-dom";
import AppFooter from "./AppFooter";

export default function ProtectedRoute({ children }) {
  const token = localStorage.getItem("token");

  if (!token) {
    return <Navigate to="/login" replace />;
  }

  // the page grows to fill the screen so the footer stays at the bottom
  return (
    <div style={layout}>
      <div style={{ flex: 1 }}>{children}</div>
      <AppFooter />
    </div>
  );
}

const layout = {
  minHeight: "100vh",
  display: "flex",
  flexDirection: "column",
  background: "var(--rf-page)"
};

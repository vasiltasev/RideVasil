import { Navigate } from "react-router-dom";
import AppFooter from "./AppFooter";
import { isAdmin } from "../api/auth";

export default function ProtectedRoute({ children }) {
  const token = localStorage.getItem("token");

  if (!token) {
    return <Navigate to="/login" replace />;
  }

  // the admin account only manages the app; it has its own area
  if (isAdmin()) {
    return <Navigate to="/admin" replace />;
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

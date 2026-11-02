import { Navigate } from "react-router-dom";
import { isAdmin } from "../../api/auth";
import AdminLayout from "./AdminLayout";

// Admin pages: only for the admin account (regular users are sent to the normal app)
export default function AdminRoute({ children }) {
  if (!localStorage.getItem("token")) return <Navigate to="/login" replace />;
  if (!isAdmin()) return <Navigate to="/" replace />;

  return <AdminLayout>{children}</AdminLayout>;
}

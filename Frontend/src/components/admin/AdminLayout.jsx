import { useEffect, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { Car, Flag, LayoutDashboard, LogOut, ScrollText, ShieldCheck, ShieldUser, Star, Users } from "lucide-react";
import api from "../../api/axios";
import { logout } from "../../api/auth";
import BrandLogo from "../ui/BrandLogo";
import Button from "../ui/Button";

const NAV = [
  { label: "Dashboard", to: "/admin", icon: LayoutDashboard, exact: true },
  { label: "Users", to: "/admin/users", icon: Users },
  { label: "Rides & chats", to: "/admin/rides", icon: Car },
  { label: "Reviews", to: "/admin/reviews", icon: Star },
  { label: "Reports", to: "/admin/reports", icon: Flag, countKey: "openReports" },
  { label: "Audit log", to: "/admin/audit-log", icon: ScrollText },
  { label: "Admins", to: "/admin/admins", icon: ShieldUser }
];

// Frame of the admin area: top bar with the admin sections and log out
export default function AdminLayout({ children }) {
  const navigate = useNavigate();
  const { pathname } = useLocation();
  const [me, setMe] = useState(null);
  const [openReports, setOpenReports] = useState(0);

  useEffect(() => {
    api.get("/users/me").then(res => setMe(res.data)).catch(() => {});
  }, []);

  // open reports badge: reloaded on every page change and when a report is closed
  useEffect(() => {
    const load = () => api.get("/admin/reports/open-count").then(res => setOpenReports(res.data.count)).catch(() => {});
    load();
    window.addEventListener("rf-reports-changed", load);
    return () => window.removeEventListener("rf-reports-changed", load);
  }, [pathname]);

  const counts = { openReports };

  const handleLogout = () => {
    logout();
    navigate("/login");
  };

  return (
    <div style={shell}>
      <header style={header}>
        <div className="rf-nav-row" style={topRow}>
          <div style={brandRow}>
            <BrandLogo onClick={() => navigate("/admin")} />
            <span style={adminBadge}>
              <ShieldCheck size={14} strokeWidth={2} /> Admin
            </span>
          </div>

          <div style={account}>
            {me && <span style={accountName}>{me.email}</span>}
            <Button variant="secondary" icon={LogOut} onClick={handleLogout}>Log out</Button>
          </div>
        </div>

        <nav className="rf-tabs rf-admin-nav" style={nav} aria-label="Admin sections">
          {NAV.map(item => {
            const Icon = item.icon;
            const active = item.exact ? pathname === item.to : pathname.startsWith(item.to);
            const count = item.countKey ? counts[item.countKey] : 0;
            return (
              <button
                key={item.to}
                type="button"
                className={`rf-nav-pill${active ? " rf-active" : ""}`}
                style={active ? { ...navItem, ...navItemActive } : navItem}
                onClick={() => navigate(item.to)}
                aria-current={active ? "page" : undefined}
                aria-label={count ? `${item.label}, ${count} open` : undefined}
              >
                <Icon size={16} strokeWidth={1.75} />
                {item.label}
                {count > 0 && <span style={countBadge}>{count > 99 ? "99+" : count}</span>}
              </button>
            );
          })}
        </nav>
      </header>

      <main style={{ flex: 1 }}>{children}</main>
    </div>
  );
}

const shell = {
  minHeight: "100vh",
  display: "flex",
  flexDirection: "column",
  background: "var(--rf-page)",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const header = {
  background: "var(--rf-page)",
  borderBottom: "1px solid var(--rf-border)"
};

const topRow = {
  boxSizing: "border-box",
  minHeight: "84px",
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  flexWrap: "wrap",
  gap: "16px",
  padding: "0 56px"
};

const brandRow = {
  display: "flex",
  alignItems: "center",
  gap: "14px"
};

const adminBadge = {
  display: "inline-flex",
  alignItems: "center",
  gap: "6px",
  padding: "5px 12px",
  borderRadius: "100px",
  background: "var(--rf-brown)",
  color: "var(--rf-on-inverse)",
  fontSize: "12px",
  fontWeight: 700,
  letterSpacing: "0.5px"
};

const account = {
  display: "flex",
  alignItems: "center",
  gap: "16px"
};

const accountName = {
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const nav = {
  display: "flex",
  flexWrap: "wrap",
  gap: "8px",
  padding: "0 56px 16px"
};

const navItem = {
  height: "40px",
  display: "inline-flex",
  alignItems: "center",
  gap: "8px",
  padding: "0 16px",
  border: "none",
  borderRadius: "100px",
  background: "transparent",
  color: "var(--rf-text)",
  fontFamily: "inherit",
  fontSize: "14px",
  fontWeight: 700,
  whiteSpace: "nowrap",
  cursor: "pointer"
};

const countBadge = {
  minWidth: "18px",
  height: "18px",
  boxSizing: "border-box",
  display: "inline-flex",
  alignItems: "center",
  justifyContent: "center",
  padding: "0 5px",
  borderRadius: "100px",
  background: "var(--rf-coral)",
  color: "#FFFFFF",
  fontSize: "11px",
  fontWeight: 700,
  lineHeight: 1
};

const navItemActive = {
  background: "var(--rf-brown)",
  color: "var(--rf-on-inverse)"
};

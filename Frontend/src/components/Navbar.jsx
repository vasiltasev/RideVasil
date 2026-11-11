import { useLocation, useNavigate } from "react-router-dom";
import { useEffect, useRef, useState } from "react";
import { ChevronDown, LogOut, Plus, User } from "lucide-react";
import api from "../api/axios";
import Avatar from "./ui/Avatar";
import BrandLogo from "./ui/BrandLogo";
import Button from "./ui/Button";
import NotificationBell from "./NotificationBell";
import { logout } from "../api/auth";
import { useUnreadChats } from "../realtime/unreadChats";
import { API_HOST } from "../config";
import VerifyEmailBanner from "./VerifyEmailBanner";

const SECTIONS = [
  { key: "find", label: "Find a ride", to: "/" },
  { key: "journeys", label: "My journeys", to: "/upcoming-rides" },
  { key: "driver", label: "Driver hub", to: "/my-rides" }
];

const JOURNEY_TABS = [
  { label: "Upcoming rides", to: "/upcoming-rides" },
  { label: "Past rides", to: "/past-rides" },
  { label: "Rate rides", to: "/rate-rides" },
  { label: "Sent requests", to: "/my-requests" },
  { label: "Waiting lists", to: "/waiting-lists" },
  { label: "Ride alerts", to: "/ride-alerts" }
];

// which top-level section the current URL belongs to (null = none, e.g. profile)
function getSection(path) {
  if (path === "/") return "find";
  if (JOURNEY_TABS.some(t => path.startsWith(t.to))) return "journeys";
  if (path.startsWith("/my-rides") || path.startsWith("/create-ride")) return "driver";
  return null;
}

function Navbar() {
  const navigate = useNavigate();
  const { pathname } = useLocation();
  const path = pathname.toLowerCase();

  const [user, setUser] = useState(null);
  const [menuOpen, setMenuOpen] = useState(false);
  const menuRef = useRef(null);
  const tabsRef = useRef(null);

  useEffect(() => {
    const fetchUser = async () => {
      try {
        const res = await api.get("/users/me");
        setUser(res.data);
      } catch (err) {
        console.error(err);
      }
    };

    fetchUser();

    // the profile page fires this after a new profile picture is uploaded
    window.addEventListener("rf-profile-updated", fetchUser);
    return () => window.removeEventListener("rf-profile-updated", fetchUser);
  }, []);

  // close the account menu when clicking outside it
  useEffect(() => {
    if (!menuOpen) return;

    const handleClick = (e) => {
      if (menuRef.current && !menuRef.current.contains(e.target)) setMenuOpen(false);
    };

    document.addEventListener("mousedown", handleClick);
    return () => document.removeEventListener("mousedown", handleClick);
  }, [menuOpen]);

  const handleLogout = () => {
    logout();
    navigate("/login");
  };

  const unreadChats = useUnreadChats();
  // unread chat messages shown on each nav item
  const unreadFor = { journeys: unreadChats.passenger, driver: unreadChats.driver, "/upcoming-rides": unreadChats.passenger };

  const section = getSection(path);
  const activeTab = JOURNEY_TABS.find(t => path.startsWith(t.to));

  // on a phone the tab row scrolls sideways: bring the current tab into view
  useEffect(() => {
    const row = tabsRef.current;
    const current = row?.querySelector("[data-active]");
    if (row && current && row.scrollWidth > row.clientWidth) {
      const offset = current.getBoundingClientRect().left - row.getBoundingClientRect().left + row.scrollLeft;
      row.scrollLeft = offset - (row.clientWidth - current.offsetWidth) / 2;
    }
  }, [path]);
  const fullName = user ? `${user.name ?? ""} ${user.lastName ?? ""}`.trim() : "";

  return (
    <header style={header}>

      {/* MAIN NAVIGATION */}
      <div className="rf-nav-row" style={navRow}>
        <BrandLogo onClick={() => navigate("/")} />

        <nav className="rf-nav-links" style={navLinks}>
          {SECTIONS.map(s => {
            const active = s.key === section;
            const unread = unreadFor[s.key] || 0;
            return (
              <button
                key={s.key}
                type="button"
                className={`rf-nav-pill${active ? " rf-active" : ""}`}
                onClick={() => navigate(s.to)}
                style={active ? { ...navPill, ...navPillActive } : navPill}
                aria-label={unread ? `${s.label}, ${unread} unread messages` : undefined}
              >
                {s.label}
                {unread > 0 && <span style={countBadge}>{unread > 9 ? "9+" : unread}</span>}
              </button>
            );
          })}
        </nav>

        <div className="rf-nav-actions" style={actions}>
          {/* on phones only the + icon shows (see .rf-nav-create in index.css) */}
          <div className="rf-nav-create">
            <Button icon={Plus} onClick={() => navigate("/create-ride")} aria-label="Create ride">
              <span className="rf-hide-phone">Create ride</span>
            </Button>
          </div>

          <NotificationBell />

          <div ref={menuRef} style={{ position: "relative" }}>
            <button
              type="button"
              onClick={() => setMenuOpen(o => !o)}
              style={accountButton}
              aria-haspopup="menu"
              aria-expanded={menuOpen}
            >
              <Avatar
                size={40}
                name={fullName}
                src={user?.profilePictureUrl ? `${API_HOST}${user.profilePictureUrl}` : null}
              />
              <ChevronDown className="rf-hide-small" size={16} strokeWidth={1.5} color="var(--rf-text-secondary)" />
            </button>

            {menuOpen && (
              <div role="menu" style={menu}>
                {fullName && <div style={menuName}>{fullName}</div>}
                <button
                  type="button"
                  role="menuitem"
                  className="rf-menu-item"
                  style={menuItem}
                  onClick={() => { setMenuOpen(false); navigate("/profile"); }}
                >
                  <User size={16} strokeWidth={1.5} /> Profile
                </button>
                <button
                  type="button"
                  role="menuitem"
                  className="rf-menu-item"
                  style={{ ...menuItem, color: "var(--rf-text-danger)" }}
                  onClick={handleLogout}
                >
                  <LogOut size={16} strokeWidth={1.5} /> Log out
                </button>
              </div>
            )}
          </div>
        </div>
      </div>

      {/* MY JOURNEYS TABS */}
      {activeTab && (
        <div className="rf-tabs" style={tabs} ref={tabsRef}>
          {JOURNEY_TABS.map(t => {
            const active = t === activeTab;
            const unread = unreadFor[t.to] || 0;
            return (
              <button
                key={t.to}
                data-active={active || undefined}
                type="button"
                className="rf-tab"
                onClick={() => navigate(t.to)}
                style={active ? { ...tab, ...tabActive } : tab}
                aria-label={unread ? `${t.label}, ${unread} unread messages` : undefined}
              >
                {t.label}
                {unread > 0 && <span style={countBadge}>{unread > 9 ? "9+" : unread}</span>}
              </button>
            );
          })}
        </div>
      )}

      {/* soft email verification: shown until the user clicks the link in the email */}
      {user && user.emailConfirmed === false && <VerifyEmailBanner email={user.email} />}

    </header>
  );
}

export default Navbar;


/* HEADER */

const header = {
  background: "var(--rf-page)",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const navRow = {
  boxSizing: "border-box",
  height: "96px",
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  flexWrap: "wrap",
  gap: "16px",
  padding: "0 56px",
  borderBottom: "1px solid var(--rf-border)"
};


/* NAV LINKS */

const navLinks = {
  display: "flex",
  gap: "4px"
};

const navPill = {
  height: "44px",
  padding: "0 20px",
  border: "none",
  borderRadius: "100px",
  background: "transparent",
  color: "var(--rf-text)",
  fontFamily: "inherit",
  fontSize: "15px",
  fontWeight: 700,
  whiteSpace: "nowrap",
  cursor: "pointer",
  transition: "background 0.15s ease"
};

// small count of unread chat messages next to a nav item
const countBadge = {
  display: "inline-flex",
  alignItems: "center",
  justifyContent: "center",
  minWidth: "18px",
  height: "18px",
  boxSizing: "border-box",
  marginLeft: "8px",
  padding: "0 5px",
  borderRadius: "100px",
  background: "var(--rf-coral)",
  color: "#FFFFFF",
  fontSize: "11px",
  fontWeight: 700,
  lineHeight: 1,
  verticalAlign: "middle"
};

const navPillActive = {
  background: "var(--rf-brown)",
  color: "var(--rf-on-inverse)"
};


/* ACTIONS */

const actions = {
  display: "flex",
  alignItems: "center",
  gap: "18px"
};

const accountButton = {
  display: "flex",
  alignItems: "center",
  gap: "8px",
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  cursor: "pointer"
};


/* ACCOUNT MENU */

const menu = {
  position: "absolute",
  right: 0,
  top: "calc(100% + 10px)",
  zIndex: 20,
  minWidth: "200px",
  boxSizing: "border-box",
  display: "flex",
  flexDirection: "column",
  padding: "8px",
  background: "var(--rf-surface)",
  border: "1px solid var(--rf-border)",
  borderRadius: "12px",
  boxShadow: "0 12px 32px rgba(50, 37, 31, 0.14)"
};

const menuName = {
  padding: "8px 12px 10px",
  borderBottom: "1px solid var(--rf-border)",
  marginBottom: "6px",
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text)"
};

const menuItem = {
  display: "flex",
  alignItems: "center",
  gap: "10px",
  width: "100%",
  padding: "10px 12px",
  border: "none",
  borderRadius: "8px",
  background: "none",
  color: "var(--rf-text)",
  fontFamily: "inherit",
  fontSize: "14px",
  textAlign: "left",
  cursor: "pointer"
};


/* JOURNEY TABS */

const tabs = {
  boxSizing: "border-box",
  height: "66px",
  display: "flex",
  alignItems: "stretch",
  gap: "32px",
  padding: "0 56px",
  background: "var(--rf-surface)",
  borderBottom: "1px solid var(--rf-border)"
};

const tab = {
  padding: "0",
  border: "none",
  borderBottom: "3px solid transparent",
  borderRadius: 0,
  background: "none",
  color: "var(--rf-text-secondary)",
  fontFamily: "inherit",
  fontSize: "14px",
  fontWeight: 700,
  whiteSpace: "nowrap",
  cursor: "pointer"
};

const tabActive = {
  color: "var(--rf-coral)",
  borderBottomColor: "var(--rf-coral)"
};

import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Bell } from "lucide-react";
import api from "../api/axios";
import { onRideHub, useRideHubConnected } from "../realtime/rideHub";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";
import { formatDate } from "../utils/dates";

const REFRESH_MS = 15000;
const LIVE_REFRESH_MS = 60000;

async function fetchUnreadCount(setUnread) {
  try {
    const res = await api.get("/notifications/unread-count");
    setUnread(res.data?.count ?? 0);
  } catch (err) {
    console.error("NOTIFICATION COUNT ERROR", err);
  }
}

// "just now", "5 min ago", "3 h ago", "2 d ago", then the date
function timeAgo(dateString) {
  // the backend sends UTC times without a "Z"
  const date = new Date(dateString.endsWith("Z") ? dateString : `${dateString}Z`);
  const minutes = Math.floor((Date.now() - date.getTime()) / 60000);

  if (minutes < 1) return i18n.t("notificationBell.justNow");
  if (minutes < 60) return i18n.t("notificationBell.minutesAgo", { count: minutes });
  if (minutes < 60 * 24) return i18n.t("notificationBell.hoursAgo", { count: Math.floor(minutes / 60) });
  if (minutes < 60 * 24 * 7) return i18n.t("notificationBell.daysAgo", { count: Math.floor(minutes / (60 * 24)) });
  return formatDate(date);
}

// Bell in the top bar: unread badge (updated live, with polling as a fallback) and a dropdown with the latest notifications
export default function NotificationBell() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const wrapperRef = useRef(null);

  const [open, setOpen] = useState(false);
  const [unread, setUnread] = useState(0);
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(false);

  const hubConnected = useRideHubConnected();
  const openRef = useRef(open);

  useEffect(() => {
    openRef.current = open;
  }, [open]);

  // unread count, now and then every 15 s; while the live connection is up the server
  // pings us on every change, so a slow 60 s check is only a safety net
  useEffect(() => {
    fetchUnreadCount(setUnread);
    const interval = setInterval(() => fetchUnreadCount(setUnread), hubConnected ? LIVE_REFRESH_MS : REFRESH_MS);
    return () => clearInterval(interval);
  }, [hubConnected]);

  // the server says our notifications changed: update the badge (and the list if it's open)
  useEffect(() => onRideHub("NotificationsChanged", () => {
    fetchUnreadCount(setUnread);
    if (openRef.current) loadListRef.current();
  }), []);

  // close the dropdown when clicking outside it
  useEffect(() => {
    if (!open) return;

    const handleClick = (e) => {
      if (wrapperRef.current && !wrapperRef.current.contains(e.target)) setOpen(false);
    };

    document.addEventListener("mousedown", handleClick);
    return () => document.removeEventListener("mousedown", handleClick);
  }, [open]);

  const loadList = async () => {
    setLoading(true);
    try {
      const res = await api.get("/notifications");
      const list = res.data || [];
      setItems(list);
      setUnread(list.filter(n => !n.isRead).length);
    } catch (err) {
      console.error("NOTIFICATIONS ERROR", err);
    } finally {
      setLoading(false);
    }
  };

  const loadListRef = useRef(loadList);

  useEffect(() => {
    loadListRef.current = loadList;
  });

  const toggle = () => {
    const next = !open;
    setOpen(next);
    if (next) loadList();
  };

  const openNotification = async (n) => {
    setOpen(false);

    if (!n.isRead) {
      setItems(prev => prev.map(x => (x.id === n.id ? { ...x, isRead: true } : x)));
      setUnread(c => Math.max(0, c - 1));
      try {
        await api.post(`/notifications/${n.id}/read`);
      } catch (err) {
        console.error("MARK READ ERROR", err);
      }
    }

    if (n.link) navigate(n.link);
  };

  const markAllRead = async () => {
    setItems(prev => prev.map(x => ({ ...x, isRead: true })));
    setUnread(0);
    try {
      await api.post("/notifications/read-all");
    } catch (err) {
      console.error("MARK ALL READ ERROR", err);
    }
  };

  return (
    <div ref={wrapperRef} style={{ position: "relative" }}>
      <button
        type="button"
        className="rf-icon-button"
        onClick={toggle}
        style={bellButton}
        aria-haspopup="menu"
        aria-expanded={open}
        aria-label={unread ? t("notificationBell.unread", { count: unread }) : t("notificationBell.notifications")}
      >
        <Bell size={20} strokeWidth={1.5} />
        {unread > 0 && <span style={badge}>{unread > 9 ? "9+" : unread}</span>}
      </button>

      {open && (
        <div role="menu" className="rf-bell-panel" style={panel}>
          <div style={panelHeader}>
            <span style={panelTitle}>{t("notificationBell.notifications")}</span>
            {items.some(n => !n.isRead) && (
              <button type="button" className="rf-link" onClick={markAllRead} style={markAllButton}>
                {t("notificationBell.markAllAsRead")}
              </button>
            )}
          </div>

          <div style={list}>
            {loading && items.length === 0 && <p style={emptyText}>{t("common.loading")}</p>}

            {!loading && items.length === 0 && (
              <div style={emptyState}>
                <Bell size={22} strokeWidth={1.5} color="var(--rf-coral)" />
                <p style={emptyText}>{t("notificationBell.youreAllCaughtUp")}</p>
              </div>
            )}

            {items.map(n => (
              <button
                key={n.id}
                type="button"
                role="menuitem"
                className="rf-menu-item"
                onClick={() => openNotification(n)}
                style={{ ...item, background: n.isRead ? "transparent" : "var(--rf-accent-soft)" }}
              >
                {!n.isRead && <span style={unreadDot} aria-hidden="true" />}
                <span style={itemText}>
                  <span style={{ ...message, fontWeight: n.isRead ? 400 : 700 }}>{n.message}</span>
                  <span style={time}>{timeAgo(n.createdAt)}</span>
                </span>
              </button>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}


const bellButton = {
  position: "relative",
  display: "flex",
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  color: "var(--rf-text)",
  cursor: "pointer"
};

const badge = {
  position: "absolute",
  top: "-7px",
  right: "-9px",
  minWidth: "18px",
  height: "18px",
  boxSizing: "border-box",
  padding: "0 5px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "100px",
  border: "2px solid var(--rf-page)",
  background: "var(--rf-coral)",
  color: "#FFFFFF",
  fontFamily: "var(--rf-font)",
  fontSize: "10px",
  fontWeight: 700,
  lineHeight: 1
};

const panel = {
  position: "absolute",
  right: "-12px",
  top: "calc(100% + 14px)",
  zIndex: 20,
  width: "360px",
  maxWidth: "calc(100vw - 24px)",
  boxSizing: "border-box",
  display: "flex",
  flexDirection: "column",
  background: "var(--rf-surface)",
  border: "1px solid var(--rf-border)",
  borderRadius: "12px",
  boxShadow: "0 12px 32px rgba(50, 37, 31, 0.14)",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const panelHeader = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  gap: "12px",
  padding: "14px 16px",
  borderBottom: "1px solid var(--rf-border)"
};

const panelTitle = {
  fontSize: "15px",
  fontWeight: 700
};

const markAllButton = {
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "12px",
  fontWeight: 700,
  color: "var(--rf-text-accent)",
  cursor: "pointer"
};

const list = {
  maxHeight: "400px",
  overflowY: "auto",
  padding: "6px",
  display: "flex",
  flexDirection: "column",
  gap: "4px"
};

const item = {
  width: "100%",
  display: "flex",
  alignItems: "flex-start",
  gap: "10px",
  padding: "10px 12px",
  border: "none",
  borderRadius: "8px",
  fontFamily: "inherit",
  textAlign: "left",
  cursor: "pointer"
};

const unreadDot = {
  flexShrink: 0,
  width: "8px",
  height: "8px",
  marginTop: "6px",
  borderRadius: "50%",
  background: "var(--rf-coral)"
};

const itemText = {
  display: "flex",
  flexDirection: "column",
  gap: "3px",
  minWidth: 0
};

const message = {
  fontSize: "13px",
  lineHeight: 1.45,
  color: "var(--rf-text)",
  overflowWrap: "anywhere"
};

const time = {
  fontSize: "11px",
  color: "var(--rf-text-secondary)"
};

const emptyState = {
  display: "flex",
  flexDirection: "column",
  alignItems: "center",
  gap: "8px",
  padding: "24px 12px"
};

const emptyText = {
  margin: 0,
  padding: "8px 12px",
  fontSize: "13px",
  color: "var(--rf-text-secondary)",
  textAlign: "center"
};

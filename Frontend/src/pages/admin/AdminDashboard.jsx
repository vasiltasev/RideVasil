import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Car, Flag, Megaphone, MessageSquare, Users } from "lucide-react";
import api from "../../api/axios";
import Button from "../../components/ui/Button";
import Card from "../../components/ui/Card";
import TextField from "../../components/ui/TextField";
import ActionDialog from "../../components/admin/ActionDialog";
import { errorMessage } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";

const MAX_ANNOUNCEMENT = 250;

export default function AdminDashboard() {
  const navigate = useNavigate();
  const { data: stats, error } = useAdminFetch("/admin/stats");

  const [text, setText] = useState("");
  const [link, setLink] = useState("");
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);
  const [dialogError, setDialogError] = useState("");
  const [notice, setNotice] = useState("");

  const sendAnnouncement = async () => {
    setBusy(true);
    setDialogError("");
    try {
      const res = await api.post("/admin/announcements", { message: text.trim(), link: link.trim() || null });
      setNotice(`Announcement sent to ${res.data.recipients} users.`);
      setText("");
      setLink("");
      setConfirming(false);
    } catch (err) {
      setDialogError(errorMessage(err, "Could not send the announcement."));
    } finally {
      setBusy(false);
    }
  };

  const groups = stats && [
    {
      title: "Reports", icon: Flag, to: "/admin/reports",
      tiles: [{ label: stats.openReports === 1 ? "Open report waiting" : "Open reports waiting", value: stats.openReports, alert: stats.openReports > 0 }]
    },
    {
      title: "Users", icon: Users, to: "/admin/users",
      tiles: [
        { label: "Users", value: stats.users },
        { label: "New in the last 7 days", value: stats.newUsersLast7Days },
        { label: "Suspended", value: stats.suspendedUsers },
        { label: "Deleted accounts", value: stats.deletedUsers }
      ]
    },
    {
      title: "Rides", icon: Car, to: "/admin/rides",
      tiles: [
        { label: "Upcoming (published)", value: stats.upcomingRides },
        { label: "Active", value: stats.activeRides },
        { label: "Completed", value: stats.completedRides },
        { label: "Cancelled", value: stats.cancelledRides },
        { label: "Not published", value: stats.createdRides },
        { label: "Pending requests", value: stats.pendingRequests },
        { label: "Accepted passengers", value: stats.acceptedRequests }
      ]
    },
    {
      title: "Chats & reviews", icon: MessageSquare, to: "/admin/reviews",
      tiles: [
        { label: "Chat messages", value: stats.messages },
        { label: "Messages in the last 7 days", value: stats.messagesLast7Days },
        { label: "Reviews", value: stats.ratings },
        { label: "Average rating", value: stats.averageRating != null ? `${stats.averageRating} ★` : "—" }
      ]
    }
  ];

  return (
    <div className="rf-page" style={s.page}>
      <div>
        <div style={s.eyebrow}>Admin</div>
        <h1 style={s.pageTitle}>Dashboard</h1>
        <p style={s.subtitle}>An overview of Ride Fixer and tools for managing it.</p>
      </div>

      {error && <div role="alert" style={s.errorBox}>{error}</div>}
      {!stats && !error && <p style={s.muted}>Loading…</p>}

      {groups && groups.map(group => {
        const Icon = group.icon;
        return (
          <Card key={group.title} style={{ gap: "18px" }}>
            <div style={groupTop}>
              <h2 style={s.sectionTitle}>
                <Icon size={18} strokeWidth={1.75} color="var(--rf-coral)" style={{ verticalAlign: "-3px", marginRight: "8px" }} />
                {group.title}
              </h2>
              <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(group.to)}>Open →</button>
            </div>
            <div className="rf-tiles" style={tiles}>
              {group.tiles.map(t => (
                <div key={t.label} style={t.alert ? { ...tile, ...alertTile } : tile}>
                  <div style={tileValue}>{t.value}</div>
                  <div style={s.muted}>{t.label}</div>
                </div>
              ))}
            </div>
          </Card>
        );
      })}

      <Card style={{ gap: "16px" }}>
        <h2 style={s.sectionTitle}>
          <Megaphone size={18} strokeWidth={1.75} color="var(--rf-coral)" style={{ verticalAlign: "-3px", marginRight: "8px" }} />
          Announcement to all users
        </h2>
        <p style={{ ...s.muted, margin: 0 }}>
          Appears under every active user's notification bell, e.g. planned maintenance or a safety tip.
        </p>

        {notice && <div role="status" style={s.successBox}>{notice}</div>}

        <label style={field}>
          <span style={s.infoLabel}>Message</span>
          <textarea
            style={s.textarea}
            maxLength={MAX_ANNOUNCEMENT}
            value={text}
            placeholder="e.g. Ride Fixer will be offline on Sunday from 02:00 to 03:00."
            onChange={(e) => { setText(e.target.value); setNotice(""); }}
          />
          <span style={{ ...s.muted, alignSelf: "flex-end" }}>{text.length}/{MAX_ANNOUNCEMENT}</span>
        </label>

        <TextField
          label="Link (optional)"
          placeholder="/help-safety"
          value={link}
          onChange={(e) => setLink(e.target.value)}
        />

        <div>
          <Button icon={Megaphone} disabled={!text.trim()} onClick={() => { setDialogError(""); setConfirming(true); }}>
            Send announcement
          </Button>
        </div>
      </Card>

      {confirming && (
        <ActionDialog
          title="Send to all users?"
          description={<>Every active user gets this notification:<br /><strong>“{text.trim()}”</strong></>}
          confirmLabel="Send"
          confirmVariant="primary"
          busy={busy}
          error={dialogError}
          onConfirm={sendAnnouncement}
          onCancel={() => setConfirming(false)}
        />
      )}
    </div>
  );
}

const groupTop = {
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  gap: "12px"
};

const tiles = {
  display: "grid",
  gridTemplateColumns: "repeat(auto-fill, minmax(170px, 1fr))",
  gap: "12px"
};

const tile = {
  padding: "16px",
  borderRadius: "12px",
  background: "var(--rf-muted)"
};

const alertTile = {
  background: "var(--rf-accent-soft)",
  color: "var(--rf-text-accent)"
};

const tileValue = {
  fontSize: "26px",
  fontWeight: 700,
  lineHeight: 1.2
};

const field = {
  display: "flex",
  flexDirection: "column",
  gap: "6px"
};

import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowRight, Bell, Search, Trash2 } from "lucide-react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";

// the backend's limit (RideAlertService.MaxAlertsPerUser)
const MAX_ALERTS = 10;

const dateLabel = (date) =>
  date
    ? new Date(`${date}T12:00:00`).toLocaleDateString([], { weekday: "long", day: "numeric", month: "long", year: "numeric" })
    : "Any date";

// the search page with this alert's route (and day) filled in
const searchLink = (a) => {
  const params = new URLSearchParams({ from: a.fromCityId, fromName: a.fromCityName, to: a.toCityId, toName: a.toCityName });
  if (a.date) params.set("date", a.date);
  return `/?${params}`;
};

// My journeys → Ride alerts: saved searches that send a notification when a matching ride is published
export default function RideAlerts() {
  const navigate = useNavigate();
  const [alerts, setAlerts] = useState(null);
  const [error, setError] = useState("");
  const [deletingId, setDeletingId] = useState(null);

  useEffect(() => {
    api.get("/ride-alerts")
      .then(res => setAlerts(res.data || []))
      .catch(() => {
        setAlerts([]);
        setError("Your ride alerts could not be loaded.");
      });
  }, []);

  const remove = async (id) => {
    setDeletingId(id);
    setError("");
    try {
      await api.delete(`/ride-alerts/${id}`);
      setAlerts(prev => prev.filter(a => a.id !== id));
    } catch {
      setError("The alert could not be deleted. Please try again.");
    } finally {
      setDeletingId(null);
    }
  };

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>
        <div>
          <div style={eyebrow}>MY JOURNEYS</div>
          <h1 style={pageTitle}>Ride alerts</h1>
          <p style={pageSubtitle}>
            We notify you as soon as someone publishes a ride that matches one of these. To add one, search for a route and
            choose “Notify me about new rides”.
          </p>
        </div>

        {error && <div role="alert" style={errorBox}>{error}</div>}
        {alerts === null && <p style={mutedText}>Loading…</p>}

        {alerts?.length === 0 && (
          <Card style={emptyState}>
            <div style={emptyIcon}><Bell size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
            <h2 style={cardTitle}>No ride alerts yet</h2>
            <p style={emptyText}>Search for a route, then choose “Notify me about new rides” to hear about new rides first.</p>
            <Button icon={Search} onClick={() => navigate("/")}>Find a ride</Button>
          </Card>
        )}

        {alerts?.length > 0 && (
          <div style={list}>
            {alerts.map(a => (
              <Card key={a.id} style={alertCard}>
                <div style={iconBox}><Bell size={20} strokeWidth={1.75} color="var(--rf-coral)" /></div>

                <div style={{ flex: "1 1 220px", minWidth: 0 }}>
                  <div style={route}>
                    {a.fromCityName} <ArrowRight size={16} strokeWidth={1.75} style={{ verticalAlign: "-2px" }} /> {a.toCityName}
                  </div>
                  <div style={mutedText}>{dateLabel(a.date)}</div>
                </div>

                <div style={actions}>
                  <Button variant="secondary" icon={Search} onClick={() => navigate(searchLink(a))} style={small}>
                    Search now
                  </Button>
                  <Button variant="danger" icon={Trash2} disabled={deletingId === a.id} onClick={() => remove(a.id)} style={small}>
                    {deletingId === a.id ? "Deleting…" : "Delete"}
                  </Button>
                </div>
              </Card>
            ))}

            <p style={mutedText}>{alerts.length} of {MAX_ALERTS} alerts used. Alerts for a date stop after that day.</p>
          </div>
        )}
      </div>
    </div>
  );
}

const background = {
  minHeight: "100%",
  background: "var(--rf-page)"
};

const page = {
  boxSizing: "border-box",
  maxWidth: "1440px",
  margin: "0 auto",
  padding: "40px 56px 72px",
  display: "flex",
  flexDirection: "column",
  gap: "32px",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const eyebrow = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1.8px",
  color: "var(--rf-text-accent)"
};

const pageTitle = {
  margin: "10px 0 0",
  fontFamily: "'Inter', var(--rf-font)",
  fontSize: "40px",
  fontWeight: 600,
  lineHeight: 1.1,
  color: "var(--rf-text)"
};

const pageSubtitle = {
  margin: "10px 0 0",
  maxWidth: "720px",
  fontSize: "16px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const list = {
  display: "flex",
  flexDirection: "column",
  gap: "14px",
  maxWidth: "880px"
};

const alertCard = {
  flexDirection: "row",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "16px",
  padding: "20px 24px"
};

const iconBox = {
  width: "44px",
  height: "44px",
  flexShrink: 0,
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "12px",
  background: "var(--rf-accent-soft)"
};

const route = {
  fontSize: "18px",
  fontWeight: 700,
  lineHeight: 1.4
};

const actions = {
  display: "flex",
  flexWrap: "wrap",
  gap: "10px"
};

const small = {
  height: "40px",
  fontSize: "13px"
};

const mutedText = {
  margin: 0,
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const errorBox = {
  padding: "12px 16px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "14px"
};

const emptyState = {
  alignItems: "center",
  textAlign: "center",
  gap: "12px",
  padding: "40px 32px",
  maxWidth: "880px"
};

const emptyIcon = {
  width: "56px",
  height: "56px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "12px",
  background: "var(--rf-accent-soft)"
};

const emptyText = {
  margin: 0,
  maxWidth: "380px",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const cardTitle = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowRight, ArrowUpRight, Hourglass, LogOut, Search } from "lucide-react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import StatusBadge from "../components/ui/StatusBadge";
import { API_HOST } from "../config";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";
import { cityLabel } from "../utils/cities";
import { formatDayShort, formatTime } from "../utils/dates";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

const formatDeparture = (value) => {
  const d = new Date(value);
  return `${formatDayShort(d)} · ${formatTime(d)}`;
};

// My journeys → Waiting lists: full rides I'm waiting for. When a seat opens, everyone waiting
// is notified and the first to request it gets it.
export default function WaitingLists() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [items, setItems] = useState(null);
  const [busyId, setBusyId] = useState(null);
  const [messages, setMessages] = useState({}); // rideId -> { type, text }

  const load = () =>
    api.get("/waitlists")
      .then(res => setItems(res.data || []))
      .catch(() => setItems([]));

  useEffect(() => {
    load();
  }, []);

  const setMessage = (rideId, type, text) => setMessages(prev => ({ ...prev, [rideId]: { type, text } }));

  const requestSeat = async (rideId) => {
    setBusyId(rideId);
    try {
      await api.post("/RideRequests/request", { rideId });
      // they leave the waiting list once their request is in
      setItems(prev => prev.filter(i => i.rideId !== rideId));
      setMessage("_page", "success", i18n.t("waitingLists.seatRequestedTheDriverWill"));
    } catch (err) {
      setMessage(rideId, "error", err.response?.data?.message || i18n.t("waitingLists.theSeatCouldNotBe"));
      load();
    } finally {
      setBusyId(null);
    }
  };

  const leave = async (rideId) => {
    setBusyId(rideId);
    try {
      await api.delete(`/rides/${rideId}/waitlist`);
      setItems(prev => prev.filter(i => i.rideId !== rideId));
    } catch {
      setMessage(rideId, "error", i18n.t("waitingLists.couldNotLeaveTheWaiting"));
    } finally {
      setBusyId(null);
    }
  };

  const pageMessage = messages._page;

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>
        <div>
          <div style={eyebrow}>{t("common.myJourneysLabel")}</div>
          <h1 style={pageTitle}>{t("navbar.waitingLists")}</h1>
          <p style={pageSubtitle}>
            {t("waitingLists.fullRidesYoureWaitingFor")}
          </p>
        </div>

        {pageMessage && (
          <div role="status" style={pageMessage.type === "error" ? errorBox : successBox}>
            {pageMessage.text}{" "}
            {pageMessage.type === "success" && (
              <button type="button" className="rf-link" style={link} onClick={() => navigate("/my-requests")}>{t("waitingLists.openSentRequests")}</button>
            )}
          </div>
        )}

        {items === null && <p style={mutedText}>{t("common.loading")}</p>}

        {items?.length === 0 && (
          <Card style={emptyState}>
            <div style={emptyIcon}><Hourglass size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
            <h2 style={cardTitle}>{t("waitingLists.youreNotWaitingForAny")}</h2>
            <p style={emptyText}>{t("waitingLists.whenARideYouWant")}</p>
            <Button icon={Search} onClick={() => navigate("/")}>{t("common.findRide")}</Button>
          </Card>
        )}

        {items?.length > 0 && (
          <div style={list}>
            {items.map(item => {
              const seatFree = item.availableSeats > 0;
              const driverName = `${item.driverName} ${item.driverLastName}`.trim();
              const message = messages[item.rideId];

              return (
                <Card key={item.rideId} style={{ gap: "16px" }}>
                  <div style={topRow}>
                    <div style={route}>
                      {cityLabel(item.fromCityName)} <ArrowRight size={18} strokeWidth={1.75} style={{ verticalAlign: "-3px" }} /> {cityLabel(item.toCityName)}
                    </div>
                    {seatFree
                      ? <StatusBadge tone="success">{t("waitingLists.aSeatIsFreeNow")}</StatusBadge>
                      : <StatusBadge tone="accent">{t("waitingLists.position", { position: item.position, total: item.waitingCount })}</StatusBadge>}
                  </div>

                  <div style={facts}>
                    <span>{formatDeparture(item.departureTime)}</span>
                    <span style={dot}>·</span>
                    <span>{t("waitingLists.price", { price: item.pricePerSeat })}</span>
                    <span style={dot}>·</span>
                    <button type="button" className="rf-link" style={driverLink} onClick={() => navigate(`/users/${item.driverId}/reviews`)}>
                      <Avatar size={24} name={driverName} src={photo(item.driverProfilePictureUrl)} />
                      {driverName}
                    </button>
                  </div>

                  <div style={bottomRow}>
                    <span style={mutedText}>
                      {seatFree
                        ? t("waitingLists.requestItNowTheFirst")
                        : t("waitingLists.theRideIsFullWell")}
                    </span>
                    <div style={actions}>
                      {seatFree && (
                        <Button icon={ArrowUpRight} disabled={busyId === item.rideId} onClick={() => requestSeat(item.rideId)}>
                          {t("common.requestSeat")}
                        </Button>
                      )}
                      <Button variant="secondary" icon={LogOut} disabled={busyId === item.rideId} onClick={() => leave(item.rideId)}>
                        {t("common.leaveWaitingList")}
                      </Button>
                    </div>
                  </div>

                  {message && <div role="alert" style={message.type === "error" ? errorBox : successBox}>{message.text}</div>}
                </Card>
              );
            })}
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
  gap: "16px",
  maxWidth: "880px"
};

const topRow = {
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  flexWrap: "wrap",
  gap: "12px"
};

const route = {
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.4
};

const facts = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "8px",
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const dot = {
  color: "var(--rf-border)"
};

const driverLink = {
  display: "inline-flex",
  alignItems: "center",
  gap: "8px",
  padding: 0,
  border: "none",
  background: "none",
  color: "var(--rf-text)",
  fontFamily: "inherit",
  fontSize: "14px",
  fontWeight: 700,
  cursor: "pointer"
};

const bottomRow = {
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  flexWrap: "wrap",
  gap: "12px"
};

const actions = {
  display: "flex",
  flexWrap: "wrap",
  gap: "10px"
};

const link = {
  padding: 0,
  border: "none",
  background: "none",
  color: "inherit",
  fontFamily: "inherit",
  fontSize: "inherit",
  fontWeight: 700,
  textDecoration: "underline",
  cursor: "pointer"
};

const mutedText = {
  margin: 0,
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const successBox = {
  padding: "12px 16px",
  borderRadius: "10px",
  background: "var(--rf-success-soft)",
  color: "var(--rf-text-success)",
  fontSize: "14px",
  maxWidth: "880px",
  boxSizing: "border-box"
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

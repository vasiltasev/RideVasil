import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowRight, MapPin, Search, Star } from "lucide-react";
import api from "../api/axios";
import GroupChat from "../components/GroupChat";
import Navbar from "../components/Navbar";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import ConfirmDialog from "../components/ui/ConfirmDialog";
import RouteMap from "../components/ui/RouteMap";
import StatusBadge from "../components/ui/StatusBadge";
import { onRideHub, useRideHubConnected } from "../realtime/rideHub";
import { markChatRead, useUnreadChats } from "../realtime/unreadChats";
import { API_HOST } from "../config";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";
import { cityLabel } from "../utils/cities";
import { formatDate, formatTime } from "../utils/dates";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

function UpcomingRides() {
  const { t } = useTranslation();
  const [rides, setRides] = useState([]);
  const [messages, setMessages] = useState({});
  const [texts, setTexts] = useState({});
  const [loading, setLoading] = useState(true);

  const [me, setMe] = useState(null);
  const [leaveTarget, setLeaveTarget] = useState(null);
  const [leaving, setLeaving] = useState(false);
  const [leaveErrors, setLeaveErrors] = useState({});

  const navigate = useNavigate();
  const hubConnected = useRideHubConnected();
  const unreadChats = useUnreadChats();

  // load the rides once; re-running this on every rides change caused an endless request loop
  useEffect(() => {
    fetchUpcomingRides();
    fetchMe();
    // eslint-disable-next-line react-hooks/exhaustive-deps -- load once when the page opens
  }, []);

  // new chat messages arrive live over SignalR
  useEffect(() => onRideHub("MessageCreated", addMessage), []);

  // a message deleted by the admin disappears right away
  useEffect(() => onRideHub("MessageDeleted", ({ rideId, messageId }) => {
    setMessages(prev => (prev[rideId]
      ? { ...prev, [rideId]: prev[rideId].filter(m => m.id !== messageId) }
      : prev));
  }), []);

  // while the live connection is down, refresh each ride's chat every 4 seconds instead;
  // when it (re)connects, reload once to catch anything sent while it was down
  useEffect(() => {
    if (hubConnected) {
      rides.forEach(r => fetchMessages(r.id));
      return;
    }

    const interval = setInterval(() => {
      rides.forEach(r => fetchMessages(r.id));
    }, 4000);

    return () => clearInterval(interval);
  }, [rides, hubConnected]);

  const fetchUpcomingRides = async () => {
    try {
      const res = await api.get("/rides/upcoming");
      const ridesData = res.data || [];

      setRides(ridesData);
      ridesData.forEach(r => fetchMessages(r.id));
    } catch (err) {
      console.error("UPCOMING RIDES ERROR:", err);
    } finally {
      setLoading(false);
    }
  };

  // used only to show your own chat messages on the right
  const fetchMe = async () => {
    try {
      const res = await api.get("/users/me");
      setMe(res.data);
    } catch (err) {
      console.error(err);
    }
  };

  const fetchMessages = async (rideId) => {
    try {
      const res = await api.get(`/rides/${rideId}/messages`);
      setMessages(prev => ({
        ...prev,
        [rideId]: res.data || []
      }));
    } catch (err) {
      console.error("CHAT LOAD ERROR", err);
    }
  };

  // add one message to its ride's chat (only for rides shown here, and only once)
  function addMessage(message) {
    setMessages(prev => {
      const list = prev[message.rideId];
      if (!list || list.some(m => m.id === message.id)) return prev;

      return { ...prev, [message.rideId]: [...list, message] };
    });
  }

  const sendMessage = async (rideId) => {
    const text = texts[rideId];
    if (!text || !text.trim()) return;

    try {
      const res = await api.post(`/rides/${rideId}/messages`, { text });

      setTexts(prev => ({
        ...prev,
        [rideId]: ""
      }));

      // the backend returns the saved message; older backends return nothing, so reload then
      if (res.data?.id) addMessage(res.data);
      else fetchMessages(rideId);
    } catch (err) {
      console.error("SEND MESSAGE ERROR", err);
    }
  };

  const handleLeaveRide = async (rideId) => {
    setLeaving(true);

    try {
      await api.post(`/RideRequests/${rideId}/leave`);
      setRides(prev => prev.filter(r => r.id !== rideId));
      setLeaveTarget(null);
    } catch (err) {
      setLeaveErrors(prev => ({ ...prev, [rideId]: err.response?.data?.message || i18n.t("common.failedToLeaveRide") }));
      setLeaveTarget(null);
    } finally {
      setLeaving(false);
    }
  };

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>

        {/* PAGE INTRODUCTION */}

        <div style={intro}>
          <div>
            <div style={eyebrow}>{t("upcomingRides.yourNextChapterLabel")}</div>
            <h1 style={pageTitle}>{t("navbar.upcomingRides")}</h1>
            <p style={pageSubtitle}>{t("upcomingRides.yourTripDetailsYourFellow")}</p>
          </div>
          {!loading && rides.length > 0 && (
            <StatusBadge tone="accent">
              {t("upcomingRides.count", { count: rides.length })}
            </StatusBadge>
          )}
        </div>

        {loading && <p style={mutedText}>{t("common.loadingRides")}</p>}

        {!loading && rides.length === 0 && (
          <Card style={emptyState}>
            <div style={emptyIcon}><Search size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
            <h2 style={cardTitle}>{t("upcomingRides.noUpcomingRidesYet")}</h2>
            <p style={emptyText}>{t("upcomingRides.ridesWhereYourSeatIs")}</p>
            <Button variant="secondary" icon={Search} onClick={() => navigate("/")}>
              {t("common.findRide")}
            </Button>
          </Card>
        )}

        {rides.map((ride) => {

          const departure = new Date(ride.departureTime);
          const members = [
            { id: ride.driverId, name: `${ride.driverName} ${ride.driverLastName}`, url: ride.driverProfilePictureUrl },
            ...(ride.passengers || []).map(p => ({ id: p.id, name: `${p.name} ${p.lastName}`, url: p.profilePictureUrl }))
          ];

          return (
            <div key={ride.id} className="rf-search-layout" style={layout}>

              {/* LEFT — RIDE INFO */}

              <div style={mainColumn}>

                <Card>
                  <div style={cardTop}>
                    <span style={eyebrow}>{t("upcomingRides.yourSharedJourneyLabel")}</span>
                    <StatusBadge tone="success">{t("upcomingRides.upcoming")}</StatusBadge>
                  </div>

                  <div className="rf-route-row" style={routeRow}>
                    <div style={routeEnd}>
                      <div style={routeLabel}>{t("common.fromLabel")}</div>
                      <div className="rf-city" style={cityName}>{cityLabel(ride.fromCityName)}</div>
                    </div>
                    <div className="rf-route-line" style={routeLine}>
                      <span style={routeDot} />
                      <span style={routeConnector} />
                      <ArrowRight size={18} strokeWidth={1.5} color="var(--rf-coral)" />
                    </div>
                    <div style={routeEnd}>
                      <div style={routeLabel}>{t("common.toLabel")}</div>
                      <div className="rf-city" style={cityName}>{cityLabel(ride.toCityName)}</div>
                    </div>
                  </div>

                  <div className="rf-ride-facts" style={facts}>
                    <div style={fact}>
                      <div style={factLabel}>{t("common.departure")}</div>
                      <div style={factValue}>
                        {formatDate(departure)} · {formatTime(departure)}
                      </div>
                    </div>
                    <div style={fact}>
                      <div style={factLabel}>{t("common.pricePerSeat")}</div>
                      <div style={factValue}>{ride.pricePerSeat}</div>
                    </div>
                    <div style={fact}>
                      <div style={factLabel}>{t("upcomingRides.seatsAvailable")}</div>
                      <div style={factValue}>{ride.availableSeats}</div>
                    </div>
                  </div>

                  <div style={divider} />

                  <div className="rf-ride-facts" style={{ ...facts, alignItems: "center" }}>
                    <div style={{ ...person, flex: 1 }} onClick={() => navigate(`/users/${ride.driverId}/reviews`)}>
                      <Avatar size={40} name={`${ride.driverName} ${ride.driverLastName}`} src={photo(ride.driverProfilePictureUrl)} />
                      <div>
                        <div style={strong}>{ride.driverName} {ride.driverLastName}</div>
                        <div style={subLine}>
                          {t("upcomingRides.yourDriver")} ·{" "}
                          {ride.driverRating > 0
                            ? <><Star size={11} strokeWidth={1.5} fill="currentColor" /> {ride.driverRating.toFixed(1)}</>
                            : t("common.noRatingsYet")}
                        </div>
                      </div>
                    </div>
                    <div style={carInfo}>
                      <div style={strong}>
                        {[`${ride.carMake ?? ""} ${ride.carModel ?? ""}`.trim(), ride.carYear].filter(Boolean).join(" · ")}
                      </div>
                      <div style={subLine}>
                        {[ride.carColor && t("upcomingRides.color", { color: ride.carColor }), ride.licensePlate && t("upcomingRides.plate", { plate: ride.licensePlate })].filter(Boolean).join(" · ")}
                      </div>
                    </div>
                  </div>
                </Card>

                <Card>
                  <h2 style={cardTitle}>{t("upcomingRides.whosComingAlong")}</h2>

                  {(ride.passengers?.length > 0 || ride.externalPassengers?.length > 0) ? (
                    <div className="rf-ride-facts" style={{ ...facts, alignItems: "flex-start" }}>
                      {ride.passengers?.length > 0 && (
                        <div style={{ ...fact, gap: "12px" }}>
                          {ride.passengers.map(p => (
                            <div key={p.id} style={person} onClick={() => navigate(`/users/${p.id}/reviews`)}>
                              <Avatar size={40} name={`${p.name} ${p.lastName}`} src={photo(p.profilePictureUrl)} />
                              <div>
                                <div style={strong}>{p.name} {p.lastName}</div>
                                <div style={subLine}>{me && p.id === me.id ? t("common.you") : t("upcomingRides.passenger")}</div>
                              </div>
                            </div>
                          ))}
                        </div>
                      )}

                      {ride.externalPassengers?.length > 0 && (
                        <div style={fact}>
                          <div style={factLabel}>{t("common.passengersWithoutAccounts")}</div>
                          <div style={factValue}>
                            {ride.externalPassengers.map(p => `${p.name} ${p.lastName}`).join(" · ")}
                          </div>
                        </div>
                      )}
                    </div>
                  ) : (
                    <p style={mutedText}>{t("upcomingRides.noOtherPassengersYet")}</p>
                  )}

                  <div style={divider} />

                  <div style={leaveRow}>
                    <span style={mutedSmall}>{t("upcomingRides.plansChangedLetYourDriver")}</span>
                    <Button variant="danger" onClick={() => setLeaveTarget(ride)}>
                      {t("common.leaveRide")}
                    </Button>
                  </div>

                  {leaveErrors[ride.id] && <div role="alert" style={errorBox}>{leaveErrors[ride.id]}</div>}
                </Card>

                <div style={note}>
                  <MapPin size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
                  <span>{t("upcomingRides.beforeYouLeaveConfirmThe")}</span>
                </div>

              </div>

              {/* RIGHT — MAP & CHAT */}

              <div style={sideColumn}>

                <RouteMap from={cityLabel(ride.fromCityName)} to={cityLabel(ride.toCityName)} />

                <GroupChat
                  members={members}
                  messages={messages[ride.id] || []}
                  myId={me?.id}
                  text={texts[ride.id]}
                  onTextChange={(value) => setTexts(prev => ({ ...prev, [ride.id]: value }))}
                  onSend={() => sendMessage(ride.id)}
                  unreadCount={unreadChats.byRide[ride.id] || 0}
                  onRead={() => markChatRead(ride.id)}
                />

              </div>

            </div>
          );
        })}

      </div>

      <ConfirmDialog
        open={leaveTarget != null}
        title={t("upcomingRides.leaveThisRide")}
        description={t("upcomingRides.yourSeatWillBeGiven")}
        cancelLabel={t("upcomingRides.stay")}
        confirmLabel={leaving ? t("upcomingRides.leaving") : t("common.leaveRide")}
        confirmVariant="dark"
        busy={leaving}
        onCancel={() => setLeaveTarget(null)}
        onConfirm={() => handleLeaveRide(leaveTarget.id)}
      />
    </div>
  );
}

export default UpcomingRides;


/* PAGE */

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

const intro = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "flex-end",
  flexWrap: "wrap",
  gap: "16px"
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
  fontSize: "16px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const layout = {
  display: "flex",
  alignItems: "flex-start",
  gap: "28px"
};

const mainColumn = {
  flex: 1,
  minWidth: 0,
  display: "flex",
  flexDirection: "column",
  gap: "24px"
};

const sideColumn = {
  width: "480px",
  flexShrink: 0,
  display: "flex",
  flexDirection: "column",
  gap: "24px"
};


/* CARDS */

const cardTop = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  gap: "12px"
};

const cardTitle = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const divider = {
  height: "1px",
  background: "var(--rf-border)"
};

const routeRow = {
  display: "flex",
  alignItems: "center",
  gap: "20px"
};

const routeEnd = {
  flex: 1,
  minWidth: 0
};

const routeLabel = {
  fontSize: "11px",
  color: "var(--rf-text-secondary)"
};

const cityName = {
  fontSize: "27px",
  fontWeight: 700,
  lineHeight: 1.45
};

const routeLine = {
  display: "flex",
  alignItems: "center",
  gap: "6px",
  width: "112px",
  flexShrink: 0
};

const routeDot = {
  width: "7px",
  height: "7px",
  flexShrink: 0,
  borderRadius: "50%",
  border: "1.5px solid var(--rf-coral)"
};

const routeConnector = {
  flex: 1,
  height: "2px",
  background: "var(--rf-coral)"
};

const facts = {
  display: "flex",
  alignItems: "flex-end",
  gap: "24px"
};

const fact = {
  flex: 1,
  minWidth: 0,
  display: "flex",
  flexDirection: "column",
  gap: "4px"
};

const factLabel = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const factValue = {
  fontSize: "15px",
  fontWeight: 700
};

const person = {
  display: "flex",
  alignItems: "center",
  gap: "12px",
  cursor: "pointer"
};

const strong = {
  fontSize: "14px",
  fontWeight: 700
};

const subLine = {
  display: "flex",
  alignItems: "center",
  gap: "3px",
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const carInfo = {
  display: "flex",
  flexDirection: "column",
  alignItems: "flex-end",
  gap: "2px",
  textAlign: "right"
};

const leaveRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px"
};

const note = {
  display: "flex",
  gap: "12px",
  padding: "16px",
  borderRadius: "10px",
  background: "var(--rf-muted)",
  fontSize: "12px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const errorBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "13px",
  fontWeight: 700
};

const mutedText = {
  margin: 0,
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const mutedSmall = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};


/* EMPTY STATE */

const emptyState = {
  alignItems: "center",
  textAlign: "center",
  gap: "12px",
  padding: "40px 32px"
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
  maxWidth: "360px",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

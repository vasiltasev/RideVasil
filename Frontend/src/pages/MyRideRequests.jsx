import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowRight, CheckCircle2, Clock3, Search } from "lucide-react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import ConfirmDialog from "../components/ui/ConfirmDialog";
import RouteMap from "../components/ui/RouteMap";
import StatusBadge from "../components/ui/StatusBadge";
import { API_HOST } from "../config";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";
import { cityLabel } from "../utils/cities";
import { formatDate, formatTime } from "../utils/dates";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

function MyRideRequests() {
  const { t } = useTranslation();
  const [requests, setRequests] = useState([]);
  const [declined, setDeclined] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const [cancelTarget, setCancelTarget] = useState(null);
  const [cancelling, setCancelling] = useState(false);
  const [cancelErrors, setCancelErrors] = useState({});

  const navigate = useNavigate();

  useEffect(() => {
    fetchRequests();
  }, []);

  const fetchRequests = async () => {
    try {
      setLoading(true);

      const res = await api.get("/RideRequests/my");

      const allRequests = res.data || [];

      const pending = allRequests.filter(r => r.status === 0);

      // declined requests, only while the ride itself is still open (Created / Active)
      const declinedOpen = allRequests.filter(r => r.status === 2 && (r.rideStatus === 0 || r.rideStatus === 1));

      setRequests(pending);
      setDeclined(declinedOpen);

    } catch (err) {

      console.error("FETCH ERROR:", err);

      if (err.response?.status === 401)
        setError(i18n.t("myRequests.sessionExpiredPleaseLoginAgain"));
      else
        setError(i18n.t("myRequests.failedToLoadRideRequests"));

    } finally {
      setLoading(false);
    }
  };

  const handleCancel = async (requestId) => {
    setCancelling(true);

    try {

      await api.post(`/RideRequests/${requestId}/cancel`);

      setRequests(prev =>
        prev.filter(r => r.id !== requestId)
      );

    } catch (err) {

      console.error("CANCEL ERROR:", err);

      let message = i18n.t("myRequests.failedToCancelRequest");
      if (err.response?.status === 400) message = err.response.data.message;
      else if (err.response?.status === 401) message = i18n.t("myRequests.sessionExpiredLoginAgain");

      setCancelErrors(prev => ({ ...prev, [requestId]: message }));

    } finally {
      setCancelling(false);
      setCancelTarget(null);
    }
  };

  const first = requests[0] || declined[0];

  const renderRoute = (req) => (
    <div className="rf-route-row" style={routeRow}>
      <div style={routeEnd}>
        <div style={routeLabel}>{t("common.fromLabel")}</div>
        <div className="rf-city" style={cityName}>{cityLabel(req.fromCityName)}</div>
      </div>
      <div className="rf-route-line" style={routeLine}>
        <span style={routeDot} />
        <span style={routeConnector} />
        <ArrowRight size={18} strokeWidth={1.5} color="var(--rf-coral)" />
      </div>
      <div style={routeEnd}>
        <div style={routeLabel}>{t("common.toLabel")}</div>
        <div className="rf-city" style={cityName}>{cityLabel(req.toCityName)}</div>
      </div>
    </div>
  );

  const renderDeparture = (req) => {
    const d = new Date(req.departureTime);
    return (
      <div style={fact}>
        <div style={factLabel}>{t("common.departure")}</div>
        <div style={factValue}>
          {formatDate(d)} · {formatTime(d)}
        </div>
      </div>
    );
  };

  const renderPeople = (req) => (
    <div className="rf-ride-facts" style={{ ...facts, alignItems: "flex-start" }}>
      <div style={person} onClick={() => navigate(`/users/${req.driverId}/reviews`)}>
        <Avatar size={40} name={`${req.driverName} ${req.driverLastName}`} src={photo(req.driverProfilePictureUrl)} />
        <div>
          <div style={strong}>{req.driverName} {req.driverLastName}</div>
          <div style={subLine}>{t("common.driver")}</div>
        </div>
      </div>

      {req.passengers?.length > 0 && (
        <div style={fact}>
          <div style={factLabel}>{t("common.passengers")}</div>
          <div style={passengerList}>
            {req.passengers.map(p => (
              <span key={p.id} style={passenger} onClick={() => navigate(`/users/${p.id}/reviews`)}>
                <Avatar size={28} name={`${p.name} ${p.lastName}`} src={photo(p.profilePictureUrl)} />
                {p.name} {p.lastName}
              </span>
            ))}
          </div>
        </div>
      )}

      {req.externalPassengers?.length > 0 && (
        <div style={fact}>
          <div style={factLabel}>{t("common.additionalPassengers")}</div>
          <div style={factValue}>
            {req.externalPassengers.map(p => `${p.name} ${p.lastName}`).join(" · ")}
          </div>
        </div>
      )}
    </div>
  );

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>

        {/* PAGE INTRODUCTION */}

        <div style={intro}>
          <div>
            <div style={eyebrow}>{t("myRequests.oneStepCloserToGoingLabel")}</div>
            <h1 style={pageTitle}>{t("myRequests.mySentRequests")}</h1>
            <p style={pageSubtitle}>{t("myRequests.keepTrackOfTheSeats")}</p>
          </div>
          {!loading && requests.length > 0 && (
            <StatusBadge tone="accent">{t("myRequests.pendingCount", { count: requests.length })}</StatusBadge>
          )}
        </div>

        {error && <div role="alert" style={errorBox}>{error}</div>}

        <div className="rf-search-layout" style={layout}>

          {/* REQUESTS */}

          <div style={mainColumn}>

            {loading && <p style={mutedText}>{t("myRequests.loadingRequests")}</p>}

            {!loading && !error && requests.length === 0 && (
              <Card style={emptyState}>
                <div style={emptyIcon}><Search size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
                <h2 style={cardTitle}>{t("myRequests.noPendingRequests")}</h2>
                <p style={emptyText}>{t("myRequests.seatRequestsYouSendStay")}</p>
                <Button variant="secondary" icon={Search} onClick={() => navigate("/")}>
                  {t("common.findRide")}
                </Button>
              </Card>
            )}

            {!loading && requests.map(req => (
              <div key={req.id} style={requestBlock}>
                <Card>
                  <div style={cardTop}>
                    <span style={eyebrow}>{t("myRequests.seatRequestLabel")}</span>
                    <StatusBadge tone="accent">{t("myRequests.pending")}</StatusBadge>
                  </div>

                  {renderRoute(req)}
                  {renderDeparture(req)}

                  <div style={divider} />

                  {renderPeople(req)}

                  <div style={waitingBox}>
                    <Clock3 size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
                    <span>{t("myRequests.waitingFor", { name: req.driverName })}</span>
                  </div>

                  <div style={actionRow}>
                    <span style={mutedSmall}>{t("myRequests.notGoingAnymoreYouCan")}</span>
                    <Button variant="danger" onClick={() => setCancelTarget(req)}>
                      {t("myRequests.cancelRequest")}
                    </Button>
                  </div>

                  {cancelErrors[req.id] && <div role="alert" style={errorBox}>{cancelErrors[req.id]}</div>}
                </Card>

                {/* PROGRESS */}
                <div className="rf-steps" style={steps}>
                  <div style={step}>
                    <CheckCircle2 size={18} strokeWidth={1.5} color="var(--rf-text-success)" />
                    <span style={stepDone}>{t("myRequests.requestSent")}</span>
                  </div>
                  <span className="rf-step-line" style={stepLine} />
                  <div style={step}>
                    <Clock3 size={18} strokeWidth={1.5} color="var(--rf-coral)" />
                    <span style={stepCurrent}>{t("myRequests.driversResponse")}</span>
                  </div>
                  <span className="rf-step-line" style={stepLine} />
                  <div style={step}>
                    <span style={stepTodo}>{t("myRequests.readyToRide")}</span>
                  </div>
                </div>
              </div>
            ))}

            {/* DECLINED */}

            {!loading && declined.length > 0 && (
              <>
                <h2 style={{ ...cardTitle, marginTop: "8px" }}>{t("myRequests.declined")}</h2>

                {declined.map(req => (
                  <Card key={req.id}>
                    <div style={cardTop}>
                      <span style={eyebrow}>{t("myRequests.seatRequestLabel")}</span>
                      <StatusBadge tone="danger">{t("myRequests.declined")}</StatusBadge>
                    </div>

                    {renderRoute(req)}
                    {renderDeparture(req)}

                    <div style={divider} />

                    {renderPeople(req)}

                    <div style={actionRow}>
                      <span style={mutedSmall}>{t("myRequests.theDriverCantTakeYou")}</span>
                      <Button variant="secondary" icon={Search} onClick={() => navigate("/")}>
                        {t("myRequests.findAnotherRide")}
                      </Button>
                    </div>
                  </Card>
                ))}
              </>
            )}

          </div>

          {/* SIDE COLUMN */}

          <div style={sideColumn}>

            {first && <RouteMap from={cityLabel(first.fromCityName)} to={cityLabel(first.toCityName)} />}

            <div style={nextCard}>
              <h2 style={cardTitle}>{t("myRequests.whatHappensNext")}</h2>
              <p style={nextText}>
                {t("myRequests.onceTheDriverAcceptsThe")}
              </p>
              <Button variant="secondary" icon={Search} onClick={() => navigate("/")} style={{ alignSelf: "flex-start" }}>
                {t("myRequests.findAnotherRide")}
              </Button>
            </div>

          </div>

        </div>

      </div>

      <ConfirmDialog
        open={cancelTarget != null}
        title={t("myRequests.cancelThisRequest")}
        description={t("myRequests.yourSeatRequestWillBe")}
        cancelLabel={t("myRequests.keepRequest")}
        confirmLabel={cancelling ? t("myRequests.cancelling") : t("myRequests.cancelRequest")}
        confirmVariant="dark"
        busy={cancelling}
        onCancel={() => setCancelTarget(null)}
        onConfirm={() => handleCancel(cancelTarget.id)}
      />
    </div>
  );
}

export default MyRideRequests;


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
  gap: "20px"
};

const sideColumn = {
  width: "400px",
  flexShrink: 0,
  display: "flex",
  flexDirection: "column",
  gap: "20px"
};

const requestBlock = {
  display: "flex",
  flexDirection: "column",
  gap: "16px"
};


/* CARD */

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

const divider = {
  height: "1px",
  background: "var(--rf-border)"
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
  gap: "6px"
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
  cursor: "pointer",
  minWidth: "180px"
};

const strong = {
  fontSize: "14px",
  fontWeight: 700
};

const subLine = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const passengerList = {
  display: "flex",
  flexWrap: "wrap",
  gap: "10px"
};

const passenger = {
  display: "inline-flex",
  alignItems: "center",
  gap: "6px",
  fontSize: "14px",
  fontWeight: 700,
  cursor: "pointer"
};

const waitingBox = {
  display: "flex",
  alignItems: "center",
  gap: "12px",
  padding: "14px 16px",
  borderRadius: "10px",
  background: "var(--rf-muted)",
  fontSize: "13px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const actionRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px"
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


/* PROGRESS */

const steps = {
  display: "flex",
  alignItems: "center",
  gap: "14px",
  padding: "0 16px"
};

const step = {
  display: "flex",
  alignItems: "center",
  gap: "8px",
  flexShrink: 0
};

const stepLine = {
  flex: 1,
  height: "1px",
  background: "var(--rf-border)"
};

const stepDone = {
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text)"
};

const stepCurrent = {
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text-accent)"
};

const stepTodo = {
  fontSize: "13px",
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


/* SIDE COLUMN */

const nextCard = {
  display: "flex",
  flexDirection: "column",
  gap: "16px",
  padding: "28px",
  borderRadius: "18px",
  background: "var(--rf-accent-soft)"
};

const nextText = {
  margin: 0,
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

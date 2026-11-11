import { useEffect, useState } from "react";
import api from "../api/axios";
import { useNavigate } from "react-router-dom";
import { ArrowRight, Bookmark, Search, Star } from "lucide-react";
import Navbar from "../components/Navbar";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import RouteMap from "../components/ui/RouteMap";
import StatusBadge from "../components/ui/StatusBadge";
import { API_HOST } from "../config";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

function PastRides() {
  const [rides, setRides] = useState([]);
  const [loading, setLoading] = useState(true);
  const [me, setMe] = useState(null);
  const navigate = useNavigate();

  useEffect(() => {
    const fetchPastRides = async () => {
      try {
        const res = await api.get("/rides/completed-user-rides");
        setRides(res.data);
      } catch (err) {
        console.error("Failed to load past rides", err);
      } finally {
        setLoading(false);
      }
    };

    // used only to mark the rides you drove
    const fetchMe = async () => {
      try {
        const res = await api.get("/users/me");
        setMe(res.data);
      } catch (err) {
        console.error(err);
      }
    };

    fetchPastRides();
    fetchMe();
  }, []);

  const latest = rides[0];

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>

        {/* PAGE INTRODUCTION */}

        <div style={intro}>
          <div>
            <div style={eyebrow}>YOUR TRAVEL JOURNAL</div>
            <h1 style={pageTitle}>Past rides</h1>
            <p style={pageSubtitle}>The places you’ve been, and the people who got you there.</p>
          </div>
          <Button variant="secondary" icon={Star} onClick={() => navigate("/rate-rides")}>
            Rate a ride
          </Button>
        </div>

        <div className="rf-search-layout" style={layout}>

          {/* RIDE LIST */}

          <div style={mainColumn}>

            {loading && <p style={mutedText}>Loading past rides…</p>}

            {!loading && rides.length === 0 && (
              <Card style={emptyState}>
                <div style={emptyIcon}><Bookmark size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
                <h2 style={cardTitle}>No past rides yet</h2>
                <p style={emptyText}>Rides you complete will show up here.</p>
                <Button variant="secondary" icon={Search} onClick={() => navigate("/")}>
                  Find a ride
                </Button>
              </Card>
            )}

            {!loading && rides.length > 0 && (
              <div style={listHeader}>
                <span style={listCount}>{rides.length} past {rides.length === 1 ? "ride" : "rides"}</span>
                <StatusBadge tone="accent">All past journeys</StatusBadge>
              </div>
            )}

            {rides.map((ride) => {

              const departure = new Date(ride.departureTime);
              const youDrove = me && ride.driverId === me.id;

              return (
                <Card key={ride.id} style={rideCard}>

                  <div style={cardTop}>
                    <span style={mutedSmall}>
                      Departure · {departure.toLocaleDateString()}, {departure.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}
                    </span>
                    {youDrove
                      ? <StatusBadge tone="accent">You drove</StatusBadge>
                      : <StatusBadge tone="neutral">Past ride</StatusBadge>}
                  </div>

                  <div className="rf-route-row" style={routeRow}>
                    <div style={routeEnd}>
                      <div style={routeLabel}>FROM</div>
                      <div className="rf-city" style={cityName}>{ride.fromCityName}</div>
                    </div>
                    <div className="rf-route-line" style={routeLine}>
                      <span style={routeDot} />
                      <span style={routeConnector} />
                      <ArrowRight size={18} strokeWidth={1.5} color="var(--rf-coral)" />
                    </div>
                    <div style={routeEnd}>
                      <div style={routeLabel}>TO</div>
                      <div className="rf-city" style={cityName}>{ride.toCityName}</div>
                    </div>
                  </div>

                  <div style={driverRow}>
                    <div style={person} onClick={() => navigate(`/users/${ride.driverId}/reviews`)}>
                      <Avatar size={40} name={`${ride.driverName} ${ride.driverLastName}`} src={photo(ride.driverProfilePictureUrl)} />
                      <div>
                        <div style={strong}>{youDrove ? "You" : `${ride.driverName} ${ride.driverLastName}`}</div>
                        <div style={subLine}>Driver</div>
                      </div>
                    </div>
                    <div style={priceBlock}>
                      <div style={price}>{ride.pricePerSeat}</div>
                      <div style={mutedSmall}>price per seat</div>
                    </div>
                  </div>

                  <div style={divider} />

                  <div className="rf-ride-facts" style={facts}>
                    <div style={fact}>
                      <div style={factLabel}>Car</div>
                      <div style={factValue}>
                        {[`${ride.carMake ?? ""} ${ride.carModel ?? ""}`.trim(), ride.carYear, ride.carColor].filter(Boolean).join(" · ")}
                      </div>
                    </div>
                    <div style={fact}>
                      <div style={factLabel}>License plate</div>
                      <div style={factValue}>{ride.licensePlate || "—"}</div>
                    </div>
                  </div>

                  {ride.notes?.trim() && (
                    <div style={notesBox}>
                      <div style={factLabel}>Notes from the driver</div>
                      <div style={notesText}>{ride.notes}</div>
                    </div>
                  )}

                  <div className="rf-ride-facts" style={{ ...facts, alignItems: "flex-start" }}>
                    <div style={fact}>
                      <div style={factLabel}>Passengers</div>
                      {ride.passengers?.length > 0 ? (
                        <div style={passengerList}>
                          {ride.passengers.map((p) => (
                            <span key={p.id} style={passenger} onClick={() => navigate(`/users/${p.id}/reviews`)}>
                              <Avatar size={28} name={`${p.name} ${p.lastName}`} src={photo(p.profilePictureUrl)} />
                              {me && p.id === me.id ? "You" : `${p.name} ${p.lastName}`}
                            </span>
                          ))}
                        </div>
                      ) : (
                        <div style={mutedText}>No passengers with an account</div>
                      )}
                    </div>

                    {ride.externalPassengers?.length > 0 && (
                      <div style={fact}>
                        <div style={factLabel}>Passengers without accounts</div>
                        <div style={factValue}>
                          {ride.externalPassengers.map(p => `${p.name} ${p.lastName}`).join(" · ")}
                        </div>
                      </div>
                    )}
                  </div>

                  <div style={rateRow}>
                    <span style={mutedSmall}>
                      {youDrove ? "How were your passengers? Leave them a rating." : "How was the ride? Leave your driver a rating."}
                    </span>
                    <Button variant="secondary" icon={Star} onClick={() => navigate("/rate-rides")}>
                      Rate
                    </Button>
                  </div>

                </Card>
              );
            })}

          </div>

          {/* SIDE COLUMN */}

          <div style={sideColumn}>

            {latest && <RouteMap from={latest.fromCityName} to={latest.toCityName} />}

            <div style={thanksCard}>
              <h2 style={cardTitle}>Good company deserves a thank-you.</h2>
              <p style={thanksText}>Share a few words about your ride. Your feedback helps the next traveler choose with confidence.</p>
              <Button icon={Star} onClick={() => navigate("/rate-rides")} style={{ alignSelf: "flex-start" }}>
                Rate past rides
              </Button>
            </div>

            <div style={note}>
              <Bookmark size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
              <span>Trip details are saved here, so you can look back whenever you need them.</span>
            </div>

          </div>

        </div>

      </div>
    </div>
  );
}

export default PastRides;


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

const listHeader = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  gap: "12px"
};

const listCount = {
  fontSize: "20px",
  fontWeight: 700
};


/* RIDE CARD */

const rideCard = {
  gap: "22px"
};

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

const driverRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  gap: "12px"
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
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const priceBlock = {
  textAlign: "right"
};

const price = {
  fontSize: "30px",
  fontWeight: 700,
  lineHeight: 1.2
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

const notesBox = {
  display: "flex",
  flexDirection: "column",
  gap: "4px",
  padding: "14px 16px",
  borderRadius: "10px",
  background: "var(--rf-muted)"
};

const notesText = {
  fontSize: "14px",
  lineHeight: 1.45,
  whiteSpace: "pre-line",
  overflowWrap: "anywhere"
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

const rateRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px",
  paddingTop: "4px"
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


/* SIDE COLUMN */

const thanksCard = {
  display: "flex",
  flexDirection: "column",
  gap: "16px",
  padding: "28px",
  borderRadius: "18px",
  background: "var(--rf-accent-soft)"
};

const thanksText = {
  margin: 0,
  fontSize: "15px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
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

import { useEffect, useState } from "react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import { useNavigate } from "react-router-dom";
import { ArrowRight, Bookmark, HeartHandshake, Star } from "lucide-react";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import StarRating from "../components/ui/StarRating";
import StatusBadge from "../components/ui/StatusBadge";
import { LIMITS } from "../utils/validation";
import { API_HOST } from "../config";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

const SCORE_LABELS = { 1: "Poor", 2: "Fair", 3: "Good", 4: "Great ride", 5: "Excellent" };

// ratings and comments are stored per ride AND person, so the same person on two rides gets separate forms
const keyFor = (rideId, userId) => `${rideId}:${userId}`;

function RatePastRides() {
  const [rides, setRides] = useState([]);
  const [participants, setParticipants] = useState({});
  const [ratings, setRatings] = useState({});
  const [comments, setComments] = useState({});
  const [loading, setLoading] = useState(true);

  const [submitting, setSubmitting] = useState({});
  const [errors, setErrors] = useState({});
  const [success, setSuccess] = useState("");

  const navigate = useNavigate();

  useEffect(() => {
    fetchRides();
    // eslint-disable-next-line react-hooks/exhaustive-deps -- load once when the page opens
  }, []);

  const fetchRides = async () => {
    try {
      const res = await api.get("/rides/past");
      const ridesData = res.data || [];

      setRides(ridesData);

      ridesData.forEach(r => fetchParticipants(r.rideId));

    } catch (err) {
      console.error("PAST RIDES ERROR:", err);
    } finally {
      setLoading(false);
    }
  };

  const fetchParticipants = async (rideId) => {
    try {

      const res = await api.get(`/rides/${rideId}/participants-to-rate`);

      setParticipants(prev => ({
        ...prev,
        [rideId]: res.data
      }));

    } catch (err) {
      console.error("PARTICIPANTS ERROR:", err);
    }
  };

  const submitRating = async (rideId, person) => {

    const key = keyFor(rideId, person.id);

    setSuccess("");
    setErrors(prev => ({ ...prev, [key]: "" }));
    setSubmitting(prev => ({ ...prev, [key]: true }));

    try {

      await api.post("/ratings", {
        rideId: rideId,
        toUserId: person.id,
        score: ratings[key],
        comment: comments[key] || ""
      });

      setSuccess(`Thanks! Your rating for ${person.name} was saved.`);

      setParticipants(prev => {

        const ride = prev[rideId];
        if (!ride) return prev;

        if (ride.isDriver) {

          return {
            ...prev,
            [rideId]: {
              ...ride,
              passengers: ride.passengers.filter(p => p.id !== person.id)
            }
          };

        } else {

          return {
            ...prev,
            [rideId]: {
              ...ride,
              driver: null
            }
          };

        }

      });

    } catch (err) {

      console.error("RATING ERROR:", err);
      setErrors(prev => ({ ...prev, [key]: err.response?.data?.message || "Failed to rate user" }));

    } finally {

      setSubmitting(prev => ({ ...prev, [key]: false }));

    }
  };

  // people you still have to rate on a ride
  const peopleToRate = (ride) => {
    const rp = participants[ride.rideId];
    if (!rp) return [];
    return rp.isDriver ? (rp.passengers || []) : (rp.driver ? [rp.driver] : []);
  };

  const ridesToRate = rides.filter(ride => peopleToRate(ride).length > 0);
  const toReview = ridesToRate.reduce((sum, ride) => sum + peopleToRate(ride).length, 0);

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>

        {/* PAGE INTRODUCTION */}

        <div style={intro}>
          <div>
            <div style={eyebrow}>A LITTLE FEEDBACK GOES A LONG WAY</div>
            <h1 style={pageTitle}>How was the journey?</h1>
            <p style={pageSubtitle}>Rate your past rides and help good travelers stand out.</p>
          </div>
          {!loading && toReview > 0 && (
            <StatusBadge tone="accent">{toReview} to review</StatusBadge>
          )}
        </div>

        {success && <div role="status" style={successBox}>{success}</div>}

        <div className="rf-search-layout" style={layout}>

          {/* RIDES TO RATE */}

          <div style={mainColumn}>

            {loading && <p style={mutedText}>Loading rides…</p>}

            {!loading && ridesToRate.length === 0 && (
              <Card style={emptyState}>
                <div style={emptyIcon}><HeartHandshake size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
                <h2 style={cardTitle}>You’re all caught up</h2>
                <p style={emptyText}>There’s no one left to rate.</p>
                <Button variant="secondary" icon={Bookmark} onClick={() => navigate("/past-rides")}>
                  View past rides
                </Button>
              </Card>
            )}

            {!loading && ridesToRate.map((ride) => {

              const isDriver = participants[ride.rideId].isDriver;
              const departure = new Date(ride.departureTime);

              return (
                <Card key={ride.rideId} style={rideCard}>

                  <div style={cardTop}>
                    <span style={mutedSmall}>
                      {departure.toLocaleDateString()} · {departure.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}
                    </span>
                    <StatusBadge tone="neutral">{isDriver ? "You were the driver" : "You were a passenger"}</StatusBadge>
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

                  {peopleToRate(ride).map(person => {

                    const key = keyFor(ride.rideId, person.id);
                    const score = ratings[key] || 0;

                    return (
                      <div key={person.id} style={personBlock}>

                        <div style={divider} />

                        <div style={personRow}>
                          <div style={personInfo} onClick={() => navigate(`/users/${person.id}/reviews`)}>
                            <Avatar size={40} name={`${person.name} ${person.lastName}`} src={photo(person.profilePictureUrl)} />
                            <div>
                              <div style={strong}>{person.name} {person.lastName}</div>
                              <div style={subLine}>{isDriver ? "Rate your passenger" : "Rate your driver"}</div>
                            </div>
                          </div>

                          <div style={starsBlock}>
                            <StarRating
                              value={score}
                              label={`Rating for ${person.name}`}
                              onChange={(v) => setRatings(prev => ({ ...prev, [key]: v }))}
                            />
                            <span style={mutedSmall}>
                              {score ? `${score} of 5 · ${SCORE_LABELS[score]}` : "Choose a rating · 1 to 5 stars"}
                            </span>
                          </div>
                        </div>

                        <label style={reviewField}>
                          <span style={fieldLabel}>Your review · optional</span>
                          <textarea
                            className="rf-textarea"
                            placeholder="What made the journey memorable?"
                            value={comments[key] || ""}
                            onChange={(e) => setComments(prev => ({ ...prev, [key]: e.target.value }))}
                            rows={3}
                            maxLength={LIMITS.ratingCommentMax}
                            style={textarea}
                          />
                          <span style={{ alignSelf: "flex-end", fontSize: "12px", color: "var(--rf-text-secondary)" }}>
                            {(comments[key] || "").length}/{LIMITS.ratingCommentMax}
                          </span>
                        </label>

                        {errors[key] && <div role="alert" style={errorBox}>{errors[key]}</div>}

                        <div style={submitRow}>
                          <span style={mutedSmall}>Honest feedback helps the whole community.</span>
                          <Button
                            icon={ArrowRight}
                            disabled={!score || submitting[key]}
                            onClick={() => submitRating(ride.rideId, person)}
                          >
                            {submitting[key] ? "Saving…" : "Submit rating"}
                          </Button>
                        </div>

                      </div>
                    );
                  })}

                </Card>
              );
            })}

          </div>

          {/* SIDE COLUMN */}

          <div style={sideColumn}>

            <div style={tipsCard}>
              <h2 style={cardTitle}>For better rides ahead</h2>
              <div style={tipIcon}><Star size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
              <p style={tipsText}>Your experience matters. A thoughtful review makes the next shared journey a little easier.</p>
              <div style={divider} />
              <div style={question}>Was the driver on time?</div>
              <div style={question}>Did you feel comfortable?</div>
              <div style={question}>Was the car as described?</div>
            </div>

            <div style={note}>
              <HeartHandshake size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
              <span>Keep it kind, honest, and about the ride. Please don’t share anyone’s private information.</span>
            </div>

          </div>

        </div>

      </div>
    </div>
  );
}

export default RatePastRides;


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

const successBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-success-soft)",
  color: "var(--rf-text-success)",
  fontSize: "13px",
  fontWeight: 700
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

const divider = {
  height: "1px",
  background: "var(--rf-border)"
};


/* PERSON TO RATE */

const personBlock = {
  display: "flex",
  flexDirection: "column",
  gap: "18px"
};

const personRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "16px"
};

const personInfo = {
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

const starsBlock = {
  display: "flex",
  flexDirection: "column",
  alignItems: "flex-end",
  gap: "6px"
};

const reviewField = {
  display: "flex",
  flexDirection: "column",
  gap: "8px"
};

const fieldLabel = {
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text)"
};

const textarea = {
  boxSizing: "border-box",
  width: "100%",
  minHeight: "84px",
  padding: "12px 14px",
  resize: "vertical",
  background: "var(--rf-field)",
  border: "1px solid var(--rf-border)",
  borderRadius: "10px",
  outline: "none",
  fontFamily: "inherit",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const errorBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "13px",
  fontWeight: 700
};

const submitRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px"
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

const tipsCard = {
  display: "flex",
  flexDirection: "column",
  gap: "18px",
  padding: "28px",
  borderRadius: "18px",
  background: "var(--rf-accent-soft)"
};

const tipIcon = {
  width: "56px",
  height: "56px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "12px",
  background: "var(--rf-field)"
};

const tipsText = {
  margin: 0,
  fontSize: "15px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const question = {
  fontSize: "14px",
  color: "var(--rf-text)"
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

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
import { useTranslation } from "react-i18next";
import i18n from "../i18n";
import { cityLabel } from "../utils/cities";
import { formatDate, formatTime } from "../utils/dates";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

// ratings and comments are stored per ride AND person, so the same person on two rides gets separate forms
const keyFor = (rideId, userId) => `${rideId}:${userId}`;

function RatePastRides() {
  const { t } = useTranslation();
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

      setSuccess(i18n.t("ratePastRides.saved", { name: person.name }));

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
      setErrors(prev => ({ ...prev, [key]: err.response?.data?.message || i18n.t("ratePastRides.failedToRateUser") }));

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
            <div style={eyebrow}>{t("ratePastRides.aLittleFeedbackGoesALabel")}</div>
            <h1 style={pageTitle}>{t("ratePastRides.howWasTheJourney")}</h1>
            <p style={pageSubtitle}>{t("ratePastRides.rateYourPastRidesAnd")}</p>
          </div>
          {!loading && toReview > 0 && (
            <StatusBadge tone="accent">{t("ratePastRides.toReview", { count: toReview })}</StatusBadge>
          )}
        </div>

        {success && <div role="status" style={successBox}>{success}</div>}

        <div className="rf-search-layout" style={layout}>

          {/* RIDES TO RATE */}

          <div style={mainColumn}>

            {loading && <p style={mutedText}>{t("common.loadingRides")}</p>}

            {!loading && ridesToRate.length === 0 && (
              <Card style={emptyState}>
                <div style={emptyIcon}><HeartHandshake size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
                <h2 style={cardTitle}>{t("ratePastRides.youreAllCaughtUp")}</h2>
                <p style={emptyText}>{t("ratePastRides.theresNoOneLeftTo")}</p>
                <Button variant="secondary" icon={Bookmark} onClick={() => navigate("/past-rides")}>
                  {t("ratePastRides.viewPastRides")}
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
                      {formatDate(departure)} · {formatTime(departure)}
                    </span>
                    <StatusBadge tone="neutral">{isDriver ? t("ratePastRides.youWereTheDriver") : t("ratePastRides.youWereAPassenger")}</StatusBadge>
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
                              <div style={subLine}>{isDriver ? t("ratePastRides.rateYourPassenger") : t("ratePastRides.rateYourDriver")}</div>
                            </div>
                          </div>

                          <div style={starsBlock}>
                            <StarRating
                              value={score}
                              label={t("ratePastRides.ratingFor", { name: person.name })}
                              onChange={(v) => setRatings(prev => ({ ...prev, [key]: v }))}
                            />
                            <span style={mutedSmall}>
                              {score ? t("ratePastRides.scoreOf5", { score, label: t(`ratePastRides.scores.${score}`) }) : t("ratePastRides.chooseARating1To")}
                            </span>
                          </div>
                        </div>

                        <label style={reviewField}>
                          <span style={fieldLabel}>{t("ratePastRides.yourReviewOptional")}</span>
                          <textarea
                            className="rf-textarea"
                            placeholder={t("ratePastRides.whatMadeTheJourneyMemorable")}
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
                          <span style={mutedSmall}>{t("ratePastRides.honestFeedbackHelpsTheWhole")}</span>
                          <Button
                            icon={ArrowRight}
                            disabled={!score || submitting[key]}
                            onClick={() => submitRating(ride.rideId, person)}
                          >
                            {submitting[key] ? t("common.saving") : t("ratePastRides.submitRating")}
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
              <h2 style={cardTitle}>{t("ratePastRides.forBetterRidesAhead")}</h2>
              <div style={tipIcon}><Star size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
              <p style={tipsText}>{t("ratePastRides.yourExperienceMattersAThoughtful")}</p>
              <div style={divider} />
              <div style={question}>{t("ratePastRides.wasTheDriverOnTime")}</div>
              <div style={question}>{t("ratePastRides.didYouFeelComfortable")}</div>
              <div style={question}>{t("ratePastRides.wasTheCarAsDescribed")}</div>
            </div>

            <div style={note}>
              <HeartHandshake size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
              <span>{t("ratePastRides.keepItKindHonestAnd")}</span>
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

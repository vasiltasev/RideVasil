import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { Ban, Flag, HeartHandshake, Search, Star } from "lucide-react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import StarRating from "../components/ui/StarRating";
import ReportUserDialog from "../components/ReportUserDialog";
import ConfirmDialog from "../components/ui/ConfirmDialog";
import { API_HOST } from "../config";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";
import { formatDate } from "../utils/dates";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

function UserReviews() {
  const { t } = useTranslation();
  const { userId } = useParams();
  const navigate = useNavigate();

  // each result remembers which user it belongs to, so following a reviewer link
  // never shows the previous person's data while the new page loads
  const [reviewsFor, setReviewsFor] = useState({ userId: null, list: [] });
  const [profileFor, setProfileFor] = useState({ userId: null, data: null, notFound: false });
  const [me, setMe] = useState(null);
  const [reporting, setReporting] = useState(false);
  const [blockedIds, setBlockedIds] = useState(null); // ids of people I blocked
  const [confirmBlock, setConfirmBlock] = useState(false);
  const [blockBusy, setBlockBusy] = useState(false);
  const [blockMessage, setBlockMessage] = useState("");

  useEffect(() => {
    const fetchProfile = async () => {
      try {
        const res = await api.get(`/users/${userId}`);
        setProfileFor({ userId, data: res.data, notFound: false });
      } catch (err) {
        console.error("PROFILE ERROR:", err);
        setProfileFor({ userId, data: null, notFound: true });
      }
    };

    const fetchReviews = async () => {
      try {
        const res = await api.get(`/ratings/user/${userId}`);
        // newest first
        const sorted = [...(res.data || [])].sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt));
        setReviewsFor({ userId, list: sorted });
      } catch (err) {
        console.error("REVIEWS ERROR:", err);
      }
    };

    // used only to say "Your reviews" on your own page
    const fetchMe = async () => {
      try {
        const res = await api.get("/users/me");
        setMe(res.data);
      } catch (err) {
        console.error(err);
      }
    };

    const fetchBlocks = async () => {
      try {
        const res = await api.get("/blocks");
        setBlockedIds((res.data || []).map(b => b.userId));
      } catch (err) {
        console.error("BLOCKS ERROR", err);
      }
    };

    fetchProfile();
    fetchReviews();
    fetchMe();
    fetchBlocks();
  }, [userId]);

  const block = async () => {
    setBlockBusy(true);
    try {
      await api.post(`/blocks/${userId}`);
      setBlockedIds(prev => [...(prev || []), userId]);
      setBlockMessage(i18n.t("userReviews.blockedYouWontSeeEach"));
      setConfirmBlock(false);
    } catch (err) {
      setBlockMessage(err.response?.data?.message || i18n.t("userReviews.couldNotBlockPleaseTry"));
      setConfirmBlock(false);
    } finally {
      setBlockBusy(false);
    }
  };

  const unblock = async () => {
    setBlockBusy(true);
    try {
      await api.delete(`/blocks/${userId}`);
      setBlockedIds(prev => (prev || []).filter(id => id !== userId));
      setBlockMessage(i18n.t("userReviews.unblocked"));
    } catch {
      setBlockMessage(i18n.t("common.couldNotUnblockPleaseTry"));
    } finally {
      setBlockBusy(false);
    }
  };

  const profile = profileFor.userId === userId ? profileFor.data : null;
  const notFound = profileFor.userId === userId && profileFor.notFound;
  const reviews = reviewsFor.userId === userId ? reviewsFor.list : [];

  const isMe = me && profile && me.id === profile.id;
  const fullName = profile ? `${profile.name} ${profile.lastName}` : "";
  const hasRating = profile && profile.totalRatings > 0;
  // not on your own page, and closed accounts can't be reported
  const canReport = me && profile && !isMe && !profile.isDeleted;
  const isBlocked = blockedIds?.includes(userId);

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>

        {notFound && (
          <Card style={emptyState}>
            <div style={emptyIcon}><Search size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
            <h2 style={cardTitle}>{t("userReviews.thisProfileCouldntBeFound")}</h2>
            <p style={emptyText}>{t("userReviews.theLinkMayBeWrong")}</p>
            <Button variant="secondary" icon={Search} onClick={() => navigate("/")}>
              {t("userReviews.backToSearch")}
            </Button>
          </Card>
        )}

        {!notFound && !profile && <p style={mutedText}>{t("userReviews.loadingReviews")}</p>}

        {profile && (
          <>
            {/* PAGE INTRODUCTION */}

            <div>
              <div style={eyebrow}>{t("userReviews.reviewsLabel")}</div>
              <h1 style={pageTitle}>{isMe ? t("userReviews.yourReviews") : t("userReviews.titleOther", { name: profile.name })}</h1>
              <p style={pageSubtitle}>
                {isMe
                  ? t("userReviews.ratingsAndCommentsFromPeople")
                  : t("userReviews.introOther", { name: profile.name })}
              </p>
            </div>

            <div className="rf-search-layout" style={layout}>

              {/* REVIEWS LIST */}

              <div style={mainColumn}>
                <Card style={{ gap: "20px" }}>
                  <h2 style={cardTitle}>{t("userReviews.count", { count: reviews.length })}</h2>

                  {reviews.length === 0 && (
                    <div style={emptyInline}>
                      <div style={emptyIcon}><Star size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
                      <h3 style={emptyTitle}>{t("userReviews.noReviewsYet")}</h3>
                      <p style={emptyText}>{t("userReviews.reviewsAppearAfterCompletedRides")}</p>
                    </div>
                  )}

                  {reviews.map(r => (
                    <div key={r.id} style={reviewBlock}>
                      <div style={divider} />

                      <div style={reviewTop}>
                        <div style={reviewer} onClick={() => navigate(`/users/${r.fromUserId}/reviews`)}>
                          <Avatar size={32} name={`${r.fromUserName} ${r.fromUserLastName}`} src={photo(r.fromUserProfilePictureUrl)} />
                          <span style={strong}>{me && r.fromUserId === me.id ? t("common.you") : `${r.fromUserName} ${r.fromUserLastName}`}</span>
                        </div>
                        <span style={mutedSmall}>{formatDate(new Date(r.createdAt))}</span>
                      </div>

                      <StarRating value={r.score} size={18} />

                      {r.comment?.trim() && <p style={comment}>{r.comment}</p>}
                    </div>
                  ))}
                </Card>
              </div>

              {/* SUMMARY */}

              <div style={sideColumn}>
                <Card style={{ gap: "20px" }}>
                  <div style={summaryTop}>
                    <Avatar size={112} name={fullName} src={photo(profile.profilePictureUrl)} />
                    <div style={{ minWidth: 0 }}>
                      <h2 style={cardTitle}>{fullName}</h2>
                      <div style={mutedText}>
                        {[profile.gender && t(`common.gender.${profile.gender.toLowerCase()}`), profile.age ? t("common.years", { count: profile.age }) : null].filter(Boolean).join(" · ")}
                      </div>
                    </div>
                  </div>

                  {hasRating ? (
                    <div style={ratingSummary}>
                      <span style={ratingValue}>{profile.averageRating.toFixed(1)}</span>
                      <div style={{ display: "flex", flexDirection: "column", gap: "6px" }}>
                        <StarRating value={profile.averageRating} size={20} />
                        <span style={mutedSmall}>
                          {t("common.basedOn", { count: profile.totalRatings })}
                        </span>
                      </div>
                    </div>
                  ) : (
                    <p style={mutedText}>{t("userReviews.noRatingsYet")}</p>
                  )}

                  <div style={stats}>
                    <div style={statTile}>
                      <span style={statValue}>{profile.driverCompletedRides ?? 0}</span>
                      <span style={mutedSmall}>{t("common.ridesAsDriver")}</span>
                    </div>
                    <div style={statTile}>
                      <span style={statValue}>{profile.passengerCompletedRides ?? 0}</span>
                      <span style={mutedSmall}>{t("common.ridesAsPassenger")}</span>
                    </div>
                  </div>
                </Card>

                <div style={note}>
                  <HeartHandshake size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
                  <span>{t("userReviews.reviewsAreLeftAfterCompleted")}</span>
                </div>

                {canReport && (
                  <div style={safetyLinks}>
                    {blockedIds !== null && (
                      <button
                        type="button"
                        className="rf-link"
                        style={reportLink}
                        disabled={blockBusy}
                        onClick={() => { setBlockMessage(""); if (isBlocked) unblock(); else setConfirmBlock(true); }}
                      >
                        <Ban size={15} strokeWidth={1.75} /> {isBlocked ? t("userReviews.unblockName", { name: profile.name }) : t("userReviews.blockName", { name: profile.name })}
                      </button>
                    )}
                    <button type="button" className="rf-link" style={reportLink} onClick={() => setReporting(true)}>
                      <Flag size={15} strokeWidth={1.75} /> {t("common.reportUser", { name: profile.name })}
                    </button>
                  </div>
                )}

                {blockMessage && <p role="status" style={mutedSmall}>{blockMessage}</p>}
              </div>

            </div>
          </>
        )}

      </div>

      <ConfirmDialog
        open={confirmBlock && !!profile}
        title={t("userReviews.blockTitle", { name: profile?.name ?? "" })}
        description={t("userReviews.blockText", { name: profile?.name ?? "" })}
        confirmLabel={t("userReviews.block")}
        confirmVariant="danger"
        busy={blockBusy}
        onConfirm={block}
        onCancel={() => setConfirmBlock(false)}
      />

      {reporting && profile && (
        <ReportUserDialog userId={profile.id} userName={profile.name} onClose={() => setReporting(false)} />
      )}
    </div>
  );
}

export default UserReviews;


/* PAGE */

const safetyLinks = {
  display: "flex",
  flexWrap: "wrap",
  gap: "20px"
};

const reportLink = {
  alignSelf: "flex-start",
  display: "inline-flex",
  alignItems: "center",
  gap: "6px",
  padding: 0,
  border: "none",
  background: "none",
  color: "var(--rf-text-secondary)",
  fontFamily: "inherit",
  fontSize: "13px",
  fontWeight: 700,
  cursor: "pointer"
};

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
  width: "440px",
  flexShrink: 0,
  display: "flex",
  flexDirection: "column",
  gap: "20px"
};


/* REVIEWS */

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

const reviewBlock = {
  display: "flex",
  flexDirection: "column",
  gap: "12px"
};

const reviewTop = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  gap: "12px"
};

const reviewer = {
  display: "flex",
  alignItems: "center",
  gap: "10px",
  cursor: "pointer"
};

const strong = {
  fontSize: "14px",
  fontWeight: 700
};

const comment = {
  margin: 0,
  fontSize: "14px",
  lineHeight: 1.45,
  whiteSpace: "pre-line",
  overflowWrap: "anywhere"
};


/* SUMMARY */

const summaryTop = {
  display: "flex",
  alignItems: "center",
  gap: "18px"
};

const ratingSummary = {
  display: "flex",
  alignItems: "center",
  gap: "18px"
};

const ratingValue = {
  fontSize: "40px",
  fontWeight: 900,
  letterSpacing: "-1px"
};

const stats = {
  display: "flex",
  gap: "12px"
};

const statTile = {
  flex: 1,
  display: "flex",
  flexDirection: "column",
  gap: "2px",
  padding: "14px 16px",
  borderRadius: "10px",
  background: "var(--rf-muted)"
};

const statValue = {
  fontSize: "20px",
  fontWeight: 700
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

const mutedText = {
  margin: 0,
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const mutedSmall = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};


/* EMPTY STATES */

const emptyState = {
  alignItems: "center",
  textAlign: "center",
  gap: "12px",
  padding: "40px 32px"
};

const emptyInline = {
  display: "flex",
  flexDirection: "column",
  alignItems: "center",
  textAlign: "center",
  gap: "10px",
  padding: "24px 0"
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

const emptyTitle = {
  margin: 0,
  fontSize: "18px",
  fontWeight: 700
};

const emptyText = {
  margin: 0,
  maxWidth: "360px",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

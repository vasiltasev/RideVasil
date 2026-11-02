import { useEffect, useRef, useState } from "react";
import api from "../api/axios";
import { logout } from "../api/auth";
import Navbar from "../components/Navbar";
import { useNavigate } from "react-router-dom";
import { Camera, Check, ChevronRight, Lock, LogOut, Mail, Phone, ShieldCheck, Star } from "lucide-react";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import StarRating from "../components/ui/StarRating";
import TextField from "../components/ui/TextField";
import { LIMITS, passwordError } from "../utils/validation";
import BlockedUsersCard from "../components/BlockedUsersCard";
import MyCarsCard from "../components/MyCarsCard";
import DeleteAccountCard from "../components/DeleteAccountCard";

const API_HOST = "https://localhost:7261";

export default function UserProfile() {
  const navigate = useNavigate();
  const fileInput = useRef(null);

  const [user, setUser] = useState(null);
  const [passwordForm, setPasswordForm] = useState({
    currentPassword: "",
    newPassword: ""
  });

  const [refreshKey, setRefreshKey] = useState(0);

  const [uploading, setUploading] = useState(false);
  const [photoMessage, setPhotoMessage] = useState(null);
  const [passwordMessage, setPasswordMessage] = useState(null);
  const [savingPassword, setSavingPassword] = useState(false);

  useEffect(() => {
    const fetchUser = async () => {
      try {
        const res = await api.get("/users/me");
        setUser(res.data);
      } catch (err) {
        console.error(err);
      }
    };

    fetchUser();
  }, [refreshKey]);

  const handlePasswordChange = (e) => {
    setPasswordForm({
      ...passwordForm,
      [e.target.name]: e.target.value
    });
  };

  const handleChangePassword = async (e) => {
    e.preventDefault();
    setPasswordMessage(null);

    const problem = !passwordForm.currentPassword
      ? "Enter your current password"
      : passwordError(passwordForm.newPassword, "New password") ||
        (passwordForm.newPassword === passwordForm.currentPassword ? "The new password must be different from the current one" : "");
    if (problem) {
      setPasswordMessage({ type: "error", text: problem });
      return;
    }

    setSavingPassword(true);

    try {
      await api.put("/users/change-password", passwordForm);
      setPasswordMessage({ type: "success", text: "Password changed successfully." });
      setPasswordForm({
        currentPassword: "",
        newPassword: ""
      });
    } catch (err) {
      setPasswordMessage({ type: "error", text: err.response?.data?.message || "Password change failed" });
    } finally {
      setSavingPassword(false);
    }
  };

  const handleUpload = async (e) => {
    const file = e.target.files[0];
    e.target.value = "";
    if (!file) return;

    setPhotoMessage(null);
    setUploading(true);

    const formData = new FormData();
    formData.append("file", file);

    try {
      await api.post("/users/upload-profile-picture", formData, {
        headers: { "Content-Type": "multipart/form-data" }
      });
      setPhotoMessage({ type: "success", text: "Profile picture updated." });
      setRefreshKey(k => k + 1);
      window.dispatchEvent(new Event("rf-profile-updated"));
    } catch (err) {
      console.error(err);
      setPhotoMessage({ type: "error", text: err.response?.data?.message || "Failed to upload the picture." });
    } finally {
      setUploading(false);
    }
  };

  const handleLogout = () => {
    logout();
    navigate("/login");
  };

  const fullName = user ? `${user.name} ${user.lastName}` : "";
  const hasRating = user && user.totalRatings > 0;

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>

        {/* PAGE INTRODUCTION */}

        <div>
          <div style={eyebrow}>YOUR ACCOUNT</div>
          <h1 style={pageTitle}>Your profile</h1>
          <p style={pageSubtitle}>Your details, your rating, and your account settings — all in one place.</p>
        </div>

        {!user && <p style={mutedText}>Loading profile…</p>}

        {user && (
          <div className="rf-search-layout" style={layout}>

            {/* LEFT — ACCOUNT */}

            <div style={mainColumn}>

              <Card>
                <div style={member}>
                  <Avatar
                    size={112}
                    name={fullName}
                    src={user.profilePictureUrl ? `${API_HOST}${user.profilePictureUrl}` : null}
                  />

                  <div style={memberDetails}>
                    <h2 style={nameTitle}>{fullName}</h2>
                    <div style={mutedText}>
                      {[user.gender, user.age ? `${user.age} years` : null].filter(Boolean).join(" · ") || "Ride Fixer member"}
                    </div>

                    <div style={photoActions}>
                      <input
                        ref={fileInput}
                        type="file"
                        accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp"
                        onChange={handleUpload}
                        style={{ display: "none" }}
                      />
                      <Button variant="secondary" icon={Camera} disabled={uploading} onClick={() => fileInput.current.click()}>
                        {uploading ? "Uploading…" : "Change photo"}
                      </Button>
                      <span style={mutedSmall}>JPG, PNG or WEBP, up to 5 MB. Shown on your rides and reviews.</span>
                    </div>
                  </div>
                </div>

                {photoMessage && (
                  <div role={photoMessage.type === "error" ? "alert" : "status"} style={photoMessage.type === "error" ? errorBox : successBox}>
                    {photoMessage.text}
                  </div>
                )}

                <div style={divider} />

                <div className="rf-ride-facts" style={infoRow}>
                  <InfoItem icon={Mail} label="Email" value={user.email} />
                  <InfoItem icon={Phone} label="Phone" value={user.phone || "—"} />
                </div>

                <div className="rf-ride-facts" style={infoRow}>
                  <div style={statTile}>
                    <span style={statValue}>{user.driverCompletedRides ?? 0}</span>
                    <span style={mutedSmall}>rides as driver</span>
                  </div>
                  <div style={statTile}>
                    <span style={statValue}>{user.passengerCompletedRides ?? 0}</span>
                    <span style={mutedSmall}>rides as passenger</span>
                  </div>
                </div>
              </Card>

              <Card>
                <div style={cardTop}>
                  <h2 style={cardTitle}>Your rating</h2>
                  <button type="button" className="rf-link" onClick={() => navigate(`/users/${user.id}/reviews`)} style={linkButton}>
                    See all reviews <ChevronRight size={16} strokeWidth={1.5} />
                  </button>
                </div>

                {hasRating ? (
                  <div style={ratingSummary}>
                    <span style={ratingValue}>{user.averageRating.toFixed(1)}</span>
                    <div style={{ display: "flex", flexDirection: "column", gap: "6px" }}>
                      <StarRating value={user.averageRating} size={22} />
                      <span style={mutedText}>
                        Based on {user.totalRatings} {user.totalRatings === 1 ? "rating" : "ratings"}
                      </span>
                    </div>
                  </div>
                ) : (
                  <p style={mutedText}>No ratings yet. Ratings appear after your completed rides.</p>
                )}

                <div style={note}>
                  <Star size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
                  <span>Your rating is the average of every rating you have received on Ride Fixer, from your rides as a driver and as a passenger.</span>
                </div>
              </Card>

              <MyCarsCard />

            </div>

            {/* RIGHT — SETTINGS */}

            <div style={sideColumn}>

              <Card style={{ gap: "20px" }}>
                <div>
                  <h2 style={cardTitle}>Change password</h2>
                  <p style={helperText}>Enter your current password, then choose a new one.</p>
                </div>

                <form onSubmit={handleChangePassword} style={passwordForm_} noValidate>
                  <TextField
                    label="Current password"
                    icon={Lock}
                    type="password"
                    name="currentPassword"
                    placeholder="Enter current password"
                    value={passwordForm.currentPassword}
                    onChange={handlePasswordChange}
                    required
                  />
                  <TextField
                    label="New password"
                    icon={Lock}
                    type="password"
                    name="newPassword"
                    maxLength={LIMITS.passwordMax}
                    placeholder="8+ characters, a letter and a number"
                    value={passwordForm.newPassword}
                    onChange={handlePasswordChange}
                    required
                  />

                  {passwordMessage && (
                    <div role={passwordMessage.type === "error" ? "alert" : "status"} style={passwordMessage.type === "error" ? errorBox : successBox}>
                      {passwordMessage.text}
                    </div>
                  )}

                  <Button type="submit" icon={Check} fullWidth disabled={savingPassword}>
                    {savingPassword ? "Updating…" : "Update password"}
                  </Button>
                </form>
              </Card>

              <BlockedUsersCard />

              <div style={logoutCard}>
                <h2 style={cardTitle}>Leaving for now?</h2>
                <p style={helperText}>You can log back in any time with your email and password.</p>
                <Button variant="dark" icon={LogOut} onClick={handleLogout} style={{ alignSelf: "flex-start" }}>
                  Log out
                </Button>
              </div>

              <div style={note}>
                <ShieldCheck size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
                <span>Keep your photo and phone number up to date so your fellow travelers can recognize and reach you.</span>
              </div>

              <DeleteAccountCard />

            </div>

          </div>
        )}

      </div>
    </div>
  );
}

function InfoItem({ icon, label, value }) {
  const Icon = icon;
  return (
    <div style={infoItem}>
      <div style={infoIcon}><Icon size={18} strokeWidth={1.5} color="var(--rf-coral)" /></div>
      <div style={{ minWidth: 0 }}>
        <div style={mutedSmall}>{label}</div>
        <div style={infoValue}>{value}</div>
      </div>
    </div>
  );
}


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


/* PROFILE CARD */

const member = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "24px"
};

const memberDetails = {
  flex: 1,
  minWidth: "240px",
  display: "flex",
  flexDirection: "column",
  gap: "4px"
};

const nameTitle = {
  margin: 0,
  fontSize: "27px",
  fontWeight: 700,
  lineHeight: 1.3
};

const photoActions = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "14px",
  paddingTop: "12px"
};

const divider = {
  height: "1px",
  background: "var(--rf-border)"
};

const infoRow = {
  display: "flex",
  gap: "24px"
};

const infoItem = {
  flex: 1,
  minWidth: 0,
  display: "flex",
  alignItems: "center",
  gap: "12px"
};

const infoIcon = {
  width: "40px",
  height: "40px",
  flexShrink: 0,
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "10px",
  background: "var(--rf-accent-soft)"
};

const infoValue = {
  fontSize: "14px",
  fontWeight: 700,
  overflowWrap: "anywhere"
};

const statTile = {
  flex: 1,
  display: "flex",
  alignItems: "baseline",
  gap: "8px",
  padding: "14px 16px",
  borderRadius: "10px",
  background: "var(--rf-muted)"
};

const statValue = {
  fontSize: "20px",
  fontWeight: 700
};


/* RATING CARD */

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

const linkButton = {
  display: "inline-flex",
  alignItems: "center",
  gap: "4px",
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "14px",
  fontWeight: 700,
  color: "var(--rf-text-accent)",
  cursor: "pointer"
};

const ratingSummary = {
  display: "flex",
  alignItems: "center",
  gap: "20px"
};

const ratingValue = {
  fontSize: "40px",
  fontWeight: 900,
  letterSpacing: "-1px"
};


/* SETTINGS */

const helperText = {
  margin: "6px 0 0",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const passwordForm_ = {
  display: "flex",
  flexDirection: "column",
  gap: "18px"
};

const logoutCard = {
  display: "flex",
  flexDirection: "column",
  gap: "12px",
  padding: "28px",
  borderRadius: "18px",
  background: "var(--rf-accent-soft)"
};


/* MESSAGES */

const successBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-success-soft)",
  color: "var(--rf-text-success)",
  fontSize: "13px",
  fontWeight: 700
};

const errorBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "13px",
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

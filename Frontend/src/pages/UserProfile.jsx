import { useEffect, useState } from "react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import { useNavigate } from "react-router-dom";

export default function UserProfile() {
  const navigate = useNavigate();

  const [user, setUser] = useState(null);

  const [passwordForm, setPasswordForm] = useState({
    currentPassword: "",
    newPassword: ""
  });

  const [refreshKey, setRefreshKey] = useState(0);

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

  const handleChangePassword = async () => {
    try {
      await api.put("/users/change-password", passwordForm);

      alert("Password changed successfully");

      setPasswordForm({
        currentPassword: "",
        newPassword: ""
      });

    } catch (err) {
      alert(err.response?.data?.message || "Password change failed");
    }
  };

  const handleUpload = async (e) => {
    const file = e.target.files[0];
    if (!file) return;

    const formData = new FormData();
    formData.append("file", file);

    try {
      await api.post("/users/upload-profile-picture", formData, {
        headers: { "Content-Type": "multipart/form-data" }
      });

      alert("Profile picture updated");
      setRefreshKey(k => k + 1);
    } catch (err) {
      console.error(err);
    }
  };

  const handleLogout = () => {
    localStorage.removeItem("token");
    navigate("/login");
  };

  if (!user) return <div><Navbar />Loading...</div>;

  return (
    <>
      <Navbar />

      <div style={pageContainer}>

        <h2 style={pageTitle}>User Profile</h2>

        {/* PROFILE CARD */}

        <div style={profileCard}>

          <div style={avatarSection}>

            <img
              src={
                user.profilePictureUrl
                  ? `https://localhost:7261${user.profilePictureUrl}`
                  : "/default-avatar.png"
              }
              style={avatar}
            />

            <input type="file" onChange={handleUpload} style={fileInput} />

          </div>

          <div style={userInfo}>

            <div style={infoRow}>
              <strong>Name:</strong> {user.name} {user.lastName}
            </div>

            <div style={infoRow}>
              <strong>Email:</strong> {user.email}
            </div>

            <div style={infoRow}>
              <strong>Phone:</strong> {user.phone}
            </div>

            <div style={infoRow}>
              <strong>Rating:</strong> {user.averageRating?.toFixed(2) || "N/A"}
            </div>

            <div style={infoRow}>
              <strong>Total Ratings:</strong> {user.totalRatings}
            </div>

          </div>

        </div>

        {/* PASSWORD + LOGOUT ROW */}

        <div style={passwordRow}>

          <div style={passwordCard}>

            <h3 style={{ color: "#1E3A8A" }}>Change Password</h3>

            <input
              type="password"
              name="currentPassword"
              placeholder="Current Password"
              value={passwordForm.currentPassword}
              onChange={handlePasswordChange}
              style={input}
            />

            <input
              type="password"
              name="newPassword"
              placeholder="New Password"
              value={passwordForm.newPassword}
              onChange={handlePasswordChange}
              style={{ ...input, marginTop: "10px" }}
            />

            <button
              onClick={handleChangePassword}
              style={primaryButton}
            >
              Change Password
            </button>

          </div>

          <div style={logoutContainer}>
            <button onClick={handleLogout} style={logoutButton}>
              Logout
            </button>
          </div>

        </div>

      </div>
    </>
  );
}

/* PAGE */

const pageContainer = {
  padding: "40px",
  maxWidth: "900px",
  margin: "0 auto"
};

const pageTitle = {
  color: "#1E3A8A"
};

/* PROFILE CARD */

const profileCard = {
  marginTop: "30px",
  display: "flex",
  gap: "40px",
  alignItems: "center",
  background: "white",
  padding: "30px",
  borderRadius: "12px",
  boxShadow: "0 2px 10px rgba(0,0,0,0.08)"
};

const avatarSection = {
  display: "flex",
  flexDirection: "column",
  alignItems: "center",
  gap: "10px"
};

const avatar = {
  width: "140px",
  height: "140px",
  borderRadius: "50%",
  objectFit: "cover",
  border: "3px solid #1E3A8A"
};

const fileInput = {
  fontSize: "13px"
};

const userInfo = {
  display: "flex",
  flexDirection: "column",
  gap: "10px",
  fontSize: "15px"
};

const infoRow = {
  display: "flex",
  gap: "6px"
};

/* PASSWORD */

const passwordRow = {
  marginTop: "35px",
  display: "flex",
  gap: "25px",
  alignItems: "flex-start"
};

const passwordCard = {
  background: "white",
  padding: "25px",
  borderRadius: "10px",
  boxShadow: "0 2px 10px rgba(0,0,0,0.08)",
  maxWidth: "400px",
  width: "100%"
};

const input = {
  width: "100%",
  padding: "10px",
  borderRadius: "6px",
  border: "1px solid #ccc",
  marginTop: "10px"
};

const primaryButton = {
  marginTop: "12px",
  width: "100%",
  padding: "10px",
  background: "#1E3A8A",
  color: "white",
  border: "none",
  borderRadius: "6px",
  cursor: "pointer"
};

/* LOGOUT */

const logoutContainer = {
  display: "flex",
  alignItems: "center"
};

const logoutButton = {
  backgroundColor: "#ff4d4f",
  color: "white",
  padding: "10px 20px",
  border: "none",
  borderRadius: "6px",
  cursor: "pointer",
  height: "42px"
};
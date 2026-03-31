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

  useEffect(() => {
    fetchUser();
  }, []);

  const fetchUser = async () => {
    try {
      const res = await api.get("/users/me");
      setUser(res.data);
    } catch (err) {
      console.error(err);
    }
  };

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
      fetchUser();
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

      <div style={{ padding: "30px", maxWidth: "700px", margin: "0 auto" }}>
        <h2>User Profile</h2>

        <div
          style={{
            marginTop: "30px",
            display: "flex",
            gap: "40px",
            alignItems: "flex-start"
          }}
        >
          <div>
            <img
              src={
                user.profilePictureUrl
                  ? `https://localhost:7261${user.profilePictureUrl}`
                  : "/default-avatar.png"
              }
              style={{
                width: "140px",
                height: "140px",
                borderRadius: "50%",
                objectFit: "cover"
              }}
            />

            <div style={{ marginTop: "10px" }}>
              <input type="file" onChange={handleUpload} />
            </div>
          </div>

          <div style={{ display: "flex", flexDirection: "column", gap: "8px" }}>
            <strong>Name:</strong> {user.name} {user.lastName}

            <strong>Email:</strong> {user.email}

            <strong>Phone:</strong> {user.phone}

            <strong>Rating:</strong> {user.averageRating?.toFixed(2)}

            <strong>Total Ratings:</strong> {user.totalRatings}
          </div>
        </div>

        <div style={{ marginTop: "40px", maxWidth: "350px" }}>
          <h3>Change Password</h3>

          <input
            type="password"
            name="currentPassword"
            placeholder="Current Password"
            value={passwordForm.currentPassword}
            onChange={handlePasswordChange}
            style={{ width: "100%", marginTop: "10px" }}
          />

          <input
            type="password"
            name="newPassword"
            placeholder="New Password"
            value={passwordForm.newPassword}
            onChange={handlePasswordChange}
            style={{ width: "100%", marginTop: "10px" }}
          />

          <button
            onClick={handleChangePassword}
            style={{ marginTop: "10px" }}
          >
            Change Password
          </button>
        </div>

        <div style={{ marginTop: "40px" }}>
          <button
            onClick={handleLogout}
            style={{
              backgroundColor: "#ff4d4f",
              color: "white",
              padding: "8px 16px"
            }}
          >
            Logout
          </button>
        </div>
      </div>
    </>
  );
}
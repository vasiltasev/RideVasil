import { useNavigate } from "react-router-dom";
import { useEffect, useState } from "react";
import api from "../api/axios";

function Navbar() {
  const navigate = useNavigate();
  const [user, setUser] = useState(null);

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
  }, []);

  return (
    <div style={navbarStyle}>
      <div style={logoStyle} onClick={() => navigate("/")}>
        RideVasil
      </div>

      <div style={menuContainer}>
        <button style={navButton} onClick={() => navigate("/")}>
          Search Ride
        </button>

        <button style={navButton} onClick={() => navigate("/create-ride")}>
          Create Ride
        </button>

        <button style={navButton} onClick={() => navigate("/upcoming-rides")}>
          Upcoming Rides
        </button>

        <button style={navButton} onClick={() => navigate("/past-rides")}>
          Past Rides
        </button>

        <button style={navButton} onClick={() => navigate("/rate-rides")}>
          Rate Rides
        </button>

        <button style={navButton} onClick={() => navigate("/my-requests")}>
          My Sent Requests
        </button>

        <button style={navButton} onClick={() => navigate("/my-rides")}>
          My Posted Rides
        </button>

        <button style={navButton} onClick={() => navigate("/profile")}>
          Profile
        </button>

        {user && user.profilePictureUrl && (
          <img
            src={`https://localhost:7261${user.profilePictureUrl}`}
            style={avatarStyle}
            onClick={() => navigate("/profile")}
          />
        )}
      </div>
    </div>
  );
}

const navbarStyle = {
  width: "100%",
  backgroundColor: "#0a0a0a",
  borderBottom: "2px solid #c1121f",
  padding: "10px 20px",
  boxSizing: "border-box",
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  flexWrap: "wrap",
  gap: "10px",
  position: "sticky",
  top: 0,
  zIndex: 1000
};

const logoStyle = {
  fontSize: "22px",
  fontWeight: "bold",
  color: "#c1121f",
  cursor: "pointer"
};

const menuContainer = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "10px",
  justifyContent: "flex-end"
};

const navButton = {
  backgroundColor: "transparent",
  color: "#e5e5e5",
  border: "1px solid #c1121f",
  padding: "6px 12px",
  borderRadius: "6px",
  cursor: "pointer",
  fontSize: "13px"
};

const avatarStyle = {
  width: 36,
  height: 36,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer",
  border: "2px solid #c1121f"
};

export default Navbar;
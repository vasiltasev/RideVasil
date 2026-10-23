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
    <div style={navbar}>
      <div style={logo} onClick={() => navigate("/")}>
        Ride Fixer
      </div>

      <div style={menu}>
        <button className="nav-button" onClick={() => navigate("/")}>
          Search Ride
        </button>

        <button className="nav-button" onClick={() => navigate("/create-ride")}>
          Create Ride
        </button>

        <button className="nav-button" onClick={() => navigate("/upcoming-rides")}>
          Upcoming Rides
        </button>

        <button className="nav-button"   onClick={() => navigate("/past-rides")}>
          Past Rides
        </button>

        <button className="nav-button" onClick={() => navigate("/rate-rides")}>
          Rate Rides
        </button>

        <button className="nav-button"   onClick={() => navigate("/my-requests")}>
          My Sent Requests
        </button>

        <button className="nav-button" onClick={() => navigate("/my-rides")}>
          My Posted Rides
        </button>

        <button className="nav-button"   onClick={() => navigate("/profile")}>
          Profile
        </button>

        {user && user.profilePictureUrl && (
          <img
            src={`https://localhost:7261${user.profilePictureUrl}`}
            style={avatar}
            onClick={() => navigate("/profile")}
          />
        )}
      </div>
    </div>
  );
}

const navbar = {
  width: "100%",
  background: "#1E3A8A",
  color: "white",
  padding: "12px 24px",
  paddingRight: "10%",
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "10px",
  boxSizing: "border-box"
};

const logo = {
  fontSize: "22px",
  fontWeight: "bold",
  cursor: "pointer"
};

const menu = {
  display: "flex",
  flexWrap: "wrap",
  gap: "10px",
  alignItems: "center"
};

const avatar = {
  width: 36,
  height: 36,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer",
  border: "2px solid white"
};

export default Navbar;
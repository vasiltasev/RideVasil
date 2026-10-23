import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import api from "../api/axios";
import Navbar from "../components/Navbar";

function UpcomingRides() {
  const [rides, setRides] = useState([]);
  const [messages, setMessages] = useState({});
  const [texts, setTexts] = useState({});
  const [loading, setLoading] = useState(true);

  const navigate = useNavigate();

  useEffect(() => {
    fetchUpcomingRides();

    const interval = setInterval(() => {
      rides.forEach(r => fetchMessages(r.id));
    }, 4000);

    return () => clearInterval(interval);
  }, [rides]);

  const fetchUpcomingRides = async () => {
    try {
      const res = await api.get("/rides/upcoming");
      const ridesData = res.data || [];

      setRides(ridesData);
      ridesData.forEach(r => fetchMessages(r.id));
    } catch (err) {
      console.error("UPCOMING RIDES ERROR:", err);
    } finally {
      setLoading(false);
    }
  };

  const fetchMessages = async (rideId) => {
    try {
      const res = await api.get(`/rides/${rideId}/messages`);
      setMessages(prev => ({
        ...prev,
        [rideId]: res.data || []
      }));
    } catch (err) {
      console.error("CHAT LOAD ERROR", err);
    }
  };

  const sendMessage = async (rideId) => {
    const text = texts[rideId];
    if (!text || !text.trim()) return;

    try {
      await api.post(`/rides/${rideId}/messages`, { text });

      setTexts(prev => ({
        ...prev,
        [rideId]: ""
      }));

      fetchMessages(rideId);
    } catch (err) {
      console.error("SEND MESSAGE ERROR", err);
    }
  };

  const handleLeaveRide = async (rideId) => {
    try {
      await api.post(`/RideRequests/${rideId}/leave`);
      setRides(prev => prev.filter(r => r.id !== rideId));
    } catch (err) {
      alert(err.response?.data?.message || "Failed to leave ride");
    }
  };

  if (loading)
    return (
      <>
        <Navbar />
        <div style={page}>
          <p>Loading rides...</p>
        </div>
      </>
    );

  return (
    <>
      <Navbar />

      <div style={page}>
        <div style={container}>

          <h2 style={title}>Upcoming Rides</h2>

          {rides.length === 0 && <p>You have no upcoming rides.</p>}

          {rides.map((ride) => (
            <div key={ride.id} style={card}>

              <div style={twoColumnLayout}>

                {/* LEFT SIDE — RIDE INFO */}

                <div style={leftPanel}>

                  <div style={driverRow}>
                    <img
                      src={
                        ride.driverProfilePictureUrl
                          ? `https://localhost:7261${ride.driverProfilePictureUrl}`
                          : "/default-avatar.png"
                      }
                      style={avatar}
                      onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                    />

                    <strong
                      style={driverName}
                      onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                    >
                      {ride.driverName} {ride.driverLastName}
                    </strong>
                  </div>

                  <div style={route}>
                    {ride.fromCityName} → {ride.toCityName}
                  </div>

                  <div>{new Date(ride.departureTime).toLocaleString()}</div>
                  <div>Seats available: {ride.availableSeats}</div>
                  <div>Price: {ride.pricePerSeat}</div>

                  <div style={{ marginTop: "6px" }}>
                    <strong>Car:</strong> {ride.carYear} {ride.carMake} {ride.carModel}
                  </div>

                  <div>Color: {ride.carColor}</div>
                  <div>Plate: {ride.licensePlate}</div>
                  <div>Driver rating: {ride.driverRating ?? "N/A"}</div>

                  {/* PASSENGERS */}

                  {ride.passengers && ride.passengers.length > 0 && (
                    <div style={{ marginTop: "12px" }}>
                      <strong>Passengers:</strong>

                      <div style={passengerList}>
                        {ride.passengers.map(p => (
                          <div key={p.id} style={passengerItem}>
                            <img
                              src={
                                p.profilePictureUrl
                                  ? `https://localhost:7261${p.profilePictureUrl}`
                                  : "/default-avatar.png"
                              }
                              style={avatarSmall}
                              onClick={() => navigate(`/users/${p.id}/reviews`)}
                            />

                            <span
                              style={{ cursor: "pointer" }}
                              onClick={() => navigate(`/users/${p.id}/reviews`)}
                            >
                              {p.name} {p.lastName}
                            </span>
                          </div>
                        ))}
                      </div>
                    </div>
                  )}

                  {ride.externalPassengers && ride.externalPassengers.length > 0 && (
                    <div style={{ marginTop: "12px" }}>
                      <strong>Additional passengers:</strong>

                      <div style={externalPassengers}>
                        {ride.externalPassengers.map(p => (
                          <div key={p.id}>
                            {p.name} {p.lastName}
                          </div>
                        ))}
                      </div>
                    </div>
                  )}

                  <button
                    style={leaveButton}
                    onClick={() => handleLeaveRide(ride.id)}
                  >
                    Leave Ride
                  </button>

                </div>

                {/* RIGHT SIDE — CHAT */}

                <div style={chatPanel}>

                  <div style={chatBox}>
                    {(messages[ride.id] || []).map(m => (
                      <div key={m.id} style={{ marginBottom: "6px" }}>
                        <strong>{m.senderName}</strong>: {m.text}
                      </div>
                    ))}
                  </div>

                  <div style={chatInputRow}>

                    <input
                      type="text"
                      value={texts[ride.id] || ""}
                      onChange={(e) =>
                        setTexts(prev => ({
                          ...prev,
                          [ride.id]: e.target.value
                        }))
                      }
                      onKeyDown={(e) => {
                        if (e.key === "Enter" && !e.shiftKey) {
                          e.preventDefault();
                          sendMessage(ride.id);
                        }
                      }}
                      style={chatInput}
                    />

                    <button
                      style={sendButton}
                      onClick={() => sendMessage(ride.id)}
                    >
                      Send
                    </button>

                  </div>

                </div>

              </div>

            </div>
          ))}

        </div>
      </div>
    </>
  );
}

/* STYLES */

const page = {
  background: "#F3F4F6",
  minHeight: "100vh",
  padding: "40px 20px",
  display: "flex",
  justifyContent: "center"
};

const container = {
  width: "100%",
  maxWidth: "1100px"
};

const title = {
  color: "#1E3A8A",
  marginBottom: "25px"
};

const card = {
  background: "white",
  border: "1px solid #E5E7EB",
  borderRadius: "10px",
  padding: "20px",
  marginBottom: "20px",
  boxShadow: "0 2px 6px rgba(0,0,0,0.05)"
};

const twoColumnLayout = {
  display: "flex",
  gap: "20px"
};

const leftPanel = {
  width: "45%"
};

const chatPanel = {
  width: "55%",
  display: "flex",
  flexDirection: "column"
};

const driverRow = {
  display: "flex",
  alignItems: "center",
  gap: "10px"
};

const avatar = {
  width: 40,
  height: 40,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer"
};

const avatarSmall = {
  width: 30,
  height: 30,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer"
};

const driverName = {
  cursor: "pointer",
  color: "#1E3A8A"
};

const route = {
  fontWeight: "600",
  marginTop: "8px",
  fontSize: "16px"
};

const passengerList = {
  display: "flex",
  flexWrap: "wrap",
  gap: "10px",
  marginTop: "6px"
};

const passengerItem = {
  display: "flex",
  alignItems: "center",
  gap: "6px"
};

const externalPassengers = {
  marginTop: "6px",
  display: "flex",
  flexDirection: "column",
  gap: "4px"
};

const chatBox = {
  border: "1px solid #ddd",
  padding: "10px",
  height: "50%",
  overflowY: "auto",
  borderRadius: "6px",
  background: "#fafafa"
};

const chatInputRow = {
  display: "flex",
  gap: "6px",
  marginTop: "6px"
};

const chatInput = {
  flex: 1,
  padding: "6px",
  borderRadius: "6px",
  border: "1px solid #ccc"
};

const sendButton = {
  padding: "6px 12px",
  background: "#1E3A8A",
  color: "white",
  border: "none",
  borderRadius: "6px",
  cursor: "pointer"
};

const leaveButton = {
  marginTop: "14px",
  padding: "6px 12px",
  background: "#dc2626",
  color: "white",
  border: "none",
  borderRadius: "6px",
  cursor: "pointer"
};

export default UpcomingRides;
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
      await api.post(`/rides/${rideId}/messages`, {
        text
      });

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
        <p style={{ padding: "30px" }}>Loading rides...</p>
      </>
    );

  return (
    <>
      <Navbar />

      <div style={{ padding: "30px" }}>
        <h2>Upcoming Rides</h2>

        {rides.length === 0 && <p>You have no upcoming rides.</p>}

        {rides.map((ride) => (
          <div
            key={ride.id}
            style={{
              border: "1px solid #ddd",
              padding: "15px",
              marginTop: "10px",
              maxWidth: "550px",
              borderRadius: "6px"
            }}
          >
            {/* DRIVER */}
            <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
              <img
                src={
                  ride.driverProfilePictureUrl
                    ? `https://localhost:7261${ride.driverProfilePictureUrl}`
                    : "/default-avatar.png"
                }
                style={{
                  width: 35,
                  height: 35,
                  borderRadius: "50%",
                  objectFit: "cover",
                  cursor: "pointer"
                }}
                onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
              />

              <strong
                style={{ cursor: "pointer" }}
                onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
              >
                {ride.driverName} {ride.driverLastName}
              </strong>
            </div>

            <div>
              <strong>{ride.fromCityName} → {ride.toCityName}</strong>
            </div>

            <div>{new Date(ride.departureTime).toLocaleString()}</div>
            <div>Seats available: {ride.availableSeats}</div>
            <div>Price: {ride.pricePerSeat}</div>
            <div style={{ marginTop: "6px" }}>
            <strong>Car:</strong> {ride.carYear} {ride.carMake} {ride.carModel}
            </div>

            <div>
            Color: {ride.carColor}
            </div>

            <div>
            Plate: {ride.licensePlate}
            </div>
            <div>Driver rating: {ride.driverRating ?? "N/A"}</div>
            {ride.passengers && ride.passengers.length > 0 && (

                <div style={{ marginTop: "10px" }}>

                    <strong>Passengers:</strong>

                    <div
                    style={{
                        display: "flex",
                        gap: "8px",
                        marginTop: "5px",
                        flexWrap: "wrap"
                    }}
                    >

                    {ride.passengers.map(p => (

                        <div
                        key={p.id}
                        style={{
                            display: "flex",
                            alignItems: "center",
                            gap: "6px"
                        }}
                        >

                        <img
                            src={
                            p.profilePictureUrl
                                ? `https://localhost:7261${p.profilePictureUrl}`
                                : "/default-avatar.png"
                            }
                            style={{
                            width: 30,
                            height: 30,
                            borderRadius: "50%",
                            objectFit: "cover",
                            cursor: "pointer"
                            }}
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

                    <div style={{ marginTop: "10px" }}>

                        <strong>Additional passengers:</strong>

                        <div
                        style={{
                            display: "flex",
                            flexDirection: "column",
                            gap: "4px",
                            marginTop: "5px"
                        }}
                        >

                        {ride.externalPassengers.map(p => (

                            <div key={p.id}>
                            {p.name} {p.lastName}
                            </div>

                        ))}

                        </div>

                    </div>

                    )}

            {/* CHAT */}
            <div style={{
              border: "1px solid #ccc",
              padding: "10px",
              marginTop: "10px",
              height: "150px",
              overflowY: "auto"
            }}>
              {(messages[ride.id] || []).map(m => (
                <div key={m.id} style={{ marginBottom: "6px" }}>
                  <strong>{m.senderName}</strong>: {m.text}
                </div>
              ))}
            </div>

            <div style={{ display: "flex", gap: "5px", marginTop: "5px" }}>
              <input
                type="text"
                value={texts[ride.id] || ""}
                onChange={(e) =>
                  setTexts(prev => ({
                    ...prev,
                    [ride.id]: e.target.value
                  }))
                }
                style={{ flex: 1 }}
              />

              <button onClick={() => sendMessage(ride.id)}>
                Send
              </button>
            </div>

            <div style={{ marginTop: "10px" }}>
              <button onClick={() => handleLeaveRide(ride.id)}>
                Leave Ride
              </button>
            </div>

          </div>
        ))}
      </div>
    </>
  );
}

export default UpcomingRides;
import { useEffect, useState } from "react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import { useNavigate } from "react-router-dom";

export default function DriverRides() {

  const [rides, setRides] = useState([]);
  const [rideRequests, setRideRequests] = useState({});
  const [messages, setMessages] = useState({});
  const [texts, setTexts] = useState({});
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [editingSeats, setEditingSeats] = useState({});
  const [editingRideData, setEditingRideData] = useState({});

  const navigate = useNavigate();

  useEffect(() => {
    fetchRides();
  }, []);

  useEffect(() => {
    const interval = setInterval(() => {
      rides.forEach(r => {
        if (r.status === 1) fetchMessages(r.id);
      });
    }, 4000);

    return () => clearInterval(interval);
  }, [rides]);

  const fetchRides = async () => {

    try {

      setLoading(true);

      const res = await api.get("/Rides/my");
      const data = res.data || [];

      setRides(data);

      data.forEach(r => {
        fetchRideRequests(r.id);
        if (r.status === 1) fetchMessages(r.id);
      });

    } catch (err) {

      console.error(err);

      if (err.response?.status === 401)
        setError("Session expired.");
      else
        setError("Failed to load rides.");

    } finally {
      setLoading(false);
    }

  };

  const fetchRideRequests = async (rideId) => {
    try {
      const res = await api.get(`/RideRequests/ride/${rideId}`);

      setRideRequests(prev => ({
        ...prev,
        [rideId]: res.data || []
      }));

    } catch (err) {
      console.error("Failed to load requests", err);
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
      console.error("Failed to load messages", err);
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
      console.error("Send message failed", err);
    }

  };

  const handleRideFieldChange = (rideId, field, value) => {

    setEditingRideData(prev => ({
      ...prev,
      [rideId]: {
        ...prev[rideId],
        [field]: value
      }
    }));

  };

  const addExternalPassenger = (rideId) => {

    setEditingRideData(prev => {

      const existingRide = rides.find(r => r.id === rideId);

      const ride = prev[rideId] || {};
      const passengers =
        ride.externalPassengers ??
        existingRide?.externalPassengers ??
        [];

      return {
        ...prev,
        [rideId]: {
          ...ride,
          externalPassengers: [
            ...passengers,
            {
              id: crypto.randomUUID(),
              name: "",
              lastName: ""
            }
          ]
        }
      };

    });

  };

  const updateExternalPassenger = (rideId, passengerId, field, value) => {

    setEditingRideData(prev => {

      const ride = prev[rideId] || {};
      const passengers = ride.externalPassengers || [];

      const updated = passengers.map(p =>
        p.id === passengerId ? { ...p, [field]: value } : p
      );

      return {
        ...prev,
        [rideId]: {
          ...ride,
          externalPassengers: updated
        }
      };

    });

  };

  const saveDriverUpdate = async (ride) => {

    const edit = editingRideData[ride.id] || {};

    try {

      await api.put(`/Rides/${ride.id}/driver-update`, {
        carMake: edit.carMake ?? ride.carMake,
        carModel: edit.carModel ?? ride.carModel,
        carYear: Number(edit.carYear ?? ride.carYear),
        licensePlate: edit.licensePlate ?? ride.licensePlate,
        carColor: edit.carColor ?? ride.carColor,
        externalPassengers: edit.externalPassengers ?? ride.externalPassengers ?? []
      });

      fetchRides();

    } catch (err) {
      alert(err.response?.data?.message || "Failed to update ride");
    }

  };

  const handleAccept = async (rideRequestId) => {
    try {
      await api.post("/RideRequests/accept", { rideRequestId });
      fetchRides();
    } catch (err) {
      alert(err.response?.data?.message || "Failed to accept request");
    }
  };

  const handleReject = async (rideRequestId, rideId) => {
    try {
      await api.post("/RideRequests/reject", { rideRequestId });
      fetchRideRequests(rideId);
    } catch (err) {
      alert(err.response?.data?.message || "Failed to reject request");
    }
  };

  const handleKick = async (rideRequestId) => {
    try {
      await api.post(`/RideRequests/${rideRequestId}/driver-cancel`);
      fetchRides();
    } catch {
      alert("Failed to remove passenger");
    }
  };

    const handleActivate = async (rideId) => {

    try {

      await api.post(`/Rides/${rideId}/activate`);

      fetchRides();

    } catch (err) {

      alert(err.response?.data?.message || "Failed to activate ride");

    }
  };

  const handleComplete = async (rideId) => {

    try {

      await api.post(`/Rides/${rideId}/complete`);

      fetchRides();

    } catch (err) {

      alert(err.response?.data?.message || "Failed to complete ride");

    }
  };

  const handleCancel = async (rideId) => {

    try {

      await api.post(`/Rides/${rideId}/cancel`);

      fetchRides();

    } catch (err) {

      alert(err.response?.data?.message || "Failed to cancel ride");

    }
  };

  const handleSeatChange = (rideId, value) => {
    setEditingSeats(prev => ({
      ...prev,
      [rideId]: value
    }));
  };

  const handleSeatSave = async (rideId) => {

    const newSeats = Number(editingSeats[rideId]);

    if (newSeats <= 0) {
      alert("Seats must be greater than 0");
      return;
    }

    await api.patch(`/Rides/${rideId}/seats`, {
      availableSeats: newSeats
    });

    fetchRides();

  };

  if (loading) {
    return (
      <>
        <Navbar />
        <p style={{ padding: "30px" }}>Loading rides...</p>
      </>
    );
  }

  const visibleRides = rides.filter(r => r.status === 0 || r.status === 1);

  return (
    <>
      <Navbar />

      <div style={page}>

        <h2 style={{ color: "#1E3A8A", marginBottom: "20px" }}>
          My Posted Driver Rides
        </h2>

        {error && <p style={{ color: "red" }}>{error}</p>}

        {visibleRides.map(ride => {

          const edit = editingRideData[ride.id] || {};
          const canEditSeats = ride.status === 0 || ride.status === 1;

          return (

            <div key={ride.id} style={card}>

              <div style={columns}>

                {/* LEFT COLUMN */}

                <div style={column}>

                  <p><strong>Route:</strong> {ride.fromCityName} → {ride.toCityName}</p>
                  <p><strong>Departure:</strong> {new Date(ride.departureTime).toLocaleString()}</p>

                  <p><strong>Seats:</strong></p>

                  {canEditSeats && (
                    <div style={inlineRow}>
                      <input
                        type="number"
                        value={editingSeats[ride.id] ?? ride.availableSeats}
                        onChange={(e) =>
                          handleSeatChange(ride.id, e.target.value)
                        }
                        style={smallInput}
                      />

                      <button style={{width: "50%"}} className="primary-button" onClick={() => handleSeatSave(ride.id)}>
                        Save seat count
                      </button>
                    </div>
                  )}

                  <p><strong>Price:</strong> {ride.pricePerSeat}</p>

                  <strong style={sectionTitle}>Car Details</strong>

                  <input style={input} value={edit.carMake ?? ride.carMake}
                    onChange={(e) => handleRideFieldChange(ride.id,"carMake",e.target.value)} />

                  <input style={input} value={edit.carModel ?? ride.carModel}
                    onChange={(e) => handleRideFieldChange(ride.id,"carModel",e.target.value)} />

                  <input style={input} value={edit.carYear ?? ride.carYear}
                    onChange={(e) => handleRideFieldChange(ride.id,"carYear",e.target.value)} />

                  <input style={input} value={edit.carColor ?? ride.carColor}
                    onChange={(e) => handleRideFieldChange(ride.id,"carColor",e.target.value)} />

                  <input style={input} value={edit.licensePlate ?? ride.licensePlate}
                    onChange={(e) => handleRideFieldChange(ride.id,"licensePlate",e.target.value)} />

                  <strong style={sectionTitle}>Additional passengers</strong>

                  {(edit.externalPassengers ?? ride.externalPassengers ?? []).map(p => (

                    <div key={p.id} style={inlineRow}>

                      <input style={input}
                        value={p.name}
                        onChange={(e) =>
                          updateExternalPassenger(ride.id,p.id,"name",e.target.value)
                        }
                      />

                      <input style={input}
                        value={p.lastName}
                        onChange={(e) =>
                          updateExternalPassenger(ride.id,p.id,"lastName",e.target.value)
                        }
                      />

                    </div>

                  ))}

                  <button className="primary-button" onClick={() => addExternalPassenger(ride.id)}>
                    Add Passenger
                  </button>

                  <button className="primary-button" onClick={() => saveDriverUpdate(ride)}>
                    Save Ride Info
                  </button>

                  <div style={{ display: "flex", gap: "10px", marginTop: "10px" }}>

                  {ride.status === 0 && (
                    <>
                      <button className="primary-button" onClick={() => handleActivate(ride.id)}>
                        Activate ride
                      </button>
                      <button style={{backgroundColor: "#FF0000"}} className="primary-button" onClick={() => handleCancel(ride.id)}>
                        Cancel ride
                      </button>
                    </>
                  )}

                  {ride.status === 1 && (
                    <>
                      <button className="primary-button" onClick={() => handleComplete(ride.id)}>
                        Complete ride
                      </button>
                      <button style={{backgroundColor: "#FF0000"}} className="primary-button" onClick={() => handleCancel(ride.id)}>
                        Cancel ride
                      </button>
                    </>
                  )}

                </div>

                </div>

                {/* MIDDLE COLUMN — REQUESTS */}

                <div style={column}>

                  <strong style={sectionTitle}>Requests</strong>

                  {(rideRequests[ride.id] || []).map(req => (

                    <div key={req.id} style={requestCard}>

                      <div style={requestUserRow}>

                        <img
                          src={
                            req.passengerProfilePictureUrl
                              ? `https://localhost:7261${req.passengerProfilePictureUrl}`
                              : "/default-avatar.png"
                          }
                          style={avatar}
                          onClick={() => navigate(`/users/${req.passengerId}/reviews`)}
                        />

                        <span
                          style={userName}
                          onClick={() => navigate(`/users/${req.passengerId}/reviews`)}
                        >
                          {req.passengerName} {req.passengerLastName}
                          {req.status === 2 && (
                            <span style={rejectedLabel}>
                              Rejected / Kicked
                            </span>
                          )}
                        </span>

                      </div>

                      {req.status === 0 && (
                        <div style={buttonRow}>
                          <button className="secondary-button" onClick={() => handleAccept(req.id)}>Accept</button>
                          <button className="secondary-button" onClick={() => handleReject(req.id, ride.id)}>Reject</button>
                        </div>
                      )}

                      {req.status === 1 && (
                        <button style={{width: "50%", backgroundColor: "#FF0000", color: "white", border: "none",}} className="secondary-button" onClick={() => handleKick(req.id)}>
                          Kick Passenger
                        </button>
                      )}

                    </div>

                  ))}

                </div>

                {/* RIGHT COLUMN — CHAT */}

                <div style={column}>

                  {ride.status === 1 && (
                    <>
                      <div style={chatBox}>
                        {(messages[ride.id] || []).map(m => (
                          <div key={m.id}>
                            <strong>{m.senderName}</strong>: {m.text}
                          </div>
                        ))}
                      </div>

                      <div style={chatInputRow}>

                        <input
                          value={texts[ride.id] || ""}
                          onChange={(e) =>
                            setTexts(prev => ({
                              ...prev,
                              [ride.id]: e.target.value
                            }))
                          }
                          onKeyDown={(e) => {
                            if (e.key === "Enter") {
                              e.preventDefault();
                              sendMessage(ride.id);
                            }
                          }}
                          style={chatInput}
                        />

                        <button className="primary-button" onClick={() => sendMessage(ride.id)}>
                          Send
                        </button>

                      </div>
                    </>
                  )}

                </div>

              </div>

            </div>

          );

        })}

      </div>
    </>
  );

}

const page = {
  padding: "40px",
  maxWidth: "1300px",
  margin: "0 auto"
};

const card = {
  border: "1px solid #E5E7EB",
  borderRadius: "12px",
  padding: "24px",
  marginBottom: "24px",
  background: "white",
  boxShadow: "0 3px 10px rgba(0,0,0,0.06)"
};

const columns = {
  display: "flex",
  gap: "28px"
};

const column = {
  flex: 1,
  display: "flex",
  flexDirection: "column",
  gap: "12px"
};

const sectionTitle = {
  marginTop: "8px",
  fontWeight: "600"
};

const input = {
  padding: "7px 10px",
  borderRadius: "6px",
  border: "1px solid #D1D5DB"
};

const smallInput = {
  width: "80px",
  padding: "6px",
  borderRadius: "6px",
  border: "1px solid #D1D5DB"
};

const inlineRow = {
  display: "flex",
  gap: "8px",
  alignItems: "center"
};

const requestCard = {
  border: "1px solid #E5E7EB",
  padding: "10px",
  borderRadius: "8px",
  display: "flex",
  flexDirection: "column",
  gap: "8px",
  background: "#FAFAFA"
};

const requestUserRow = {
  display: "flex",
  alignItems: "center",
  gap: "10px"
};

const avatar = {
  width: 36,
  height: 36,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer",
  border: "2px solid #E5E7EB"
};

const userName = {
  cursor: "pointer",
  color: "#1E3A8A",
  fontWeight: "500"
};

const buttonRow = {
  display: "flex",
  gap: "8px"
};

const chatBox = {
  border: "1px solid #D1D5DB",
  borderRadius: "8px",
  height: "220px",
  overflowY: "auto",
  padding: "10px",
  background: "#FAFAFA"
};

const chatInputRow = {
  display: "flex",
  gap: "8px"
};

const chatInput = {
  flex: 1,
  padding: "8px",
  borderRadius: "6px",
  border: "1px solid #D1D5DB"
};

const rejectedLabel = {
  marginLeft: "6px",
  fontSize: "12px",
  color: "#dc2626",
  fontWeight: "600"
};
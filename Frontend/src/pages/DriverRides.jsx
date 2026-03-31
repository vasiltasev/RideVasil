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

        if (r.status === 1) {
          fetchMessages(r.id);
        }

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

    try {

      await api.patch(`/Rides/${rideId}/seats`, {
        availableSeats: newSeats
      });

      fetchRides();

    } catch (err) {

      alert(err.response?.data?.message || "Failed to update seats");

    }
  };

  const getStatusLabel = (status) => {

    switch (status) {

      case 0: return "Created";
      case 1: return "Active";
      case 2: return "Completed";
      case 3: return "Cancelled";
      default: return "Unknown";

    }
  };

  const getRequestStatusLabel = (status) => {

    switch (status) {

      case 0: return "Pending";
      case 1: return "Accepted";
      case 2: return "Rejected";
      default: return "Unknown";

    }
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

      <div style={{ padding: "30px" }}>

        <h2>My Active Driver Rides</h2>

        {error && <p style={{ color: "red" }}>{error}</p>}

        {visibleRides.length === 0 ? (
          <p>No rides available.</p>
        ) : (

          visibleRides.map(ride => {

            const edit = editingRideData[ride.id] || {};
            const canEditSeats = ride.status === 0 || ride.status === 1;

            return (

              <div
                key={ride.id}
                style={{
                  border: "1px solid #ddd",
                  padding: "15px",
                  marginBottom: "12px",
                  maxWidth: "520px",
                  borderRadius: "8px"
                }}
              >

                <p><strong>Route:</strong> {ride.fromCityName} → {ride.toCityName}</p>

                <p>
                  <strong>Departure:</strong>{" "}
                  {new Date(ride.departureTime).toLocaleString()}
                </p>

                <p><strong>Seats:</strong></p>

                {canEditSeats ? (
                  <div style={{ display: "flex", gap: "10px", alignItems: "center" }}>
                    <input
                      type="number"
                      value={editingSeats[ride.id] ?? ride.availableSeats}
                      onChange={(e) =>
                        handleSeatChange(ride.id, e.target.value)
                      }
                      style={{ width: "70px" }}
                    />

                    <button onClick={() => handleSeatSave(ride.id)}>
                      Save
                    </button>
                  </div>
                ) : (
                  <p>{ride.availableSeats}</p>
                )}

                <p><strong>Price:</strong> {ride.pricePerSeat}</p>

                <div style={{ marginTop: "10px" }}>
                  <strong>Car Details</strong>

                  <div style={{ display: "flex", flexDirection: "column", gap: "5px", marginTop: "5px" }}>

                    <input
                      placeholder="Car Make"
                      value={edit.carMake ?? ride.carMake}
                      onChange={(e) => handleRideFieldChange(ride.id, "carMake", e.target.value)}
                    />

                    <input
                      placeholder="Car Model"
                      value={edit.carModel ?? ride.carModel}
                      onChange={(e) => handleRideFieldChange(ride.id, "carModel", e.target.value)}
                    />

                    <input
                      type="number"
                      placeholder="Car Year"
                      value={edit.carYear ?? ride.carYear}
                      onChange={(e) => handleRideFieldChange(ride.id, "carYear", e.target.value)}
                    />

                    <input
                      placeholder="Car Color"
                      value={edit.carColor ?? ride.carColor}
                      onChange={(e) => handleRideFieldChange(ride.id, "carColor", e.target.value)}
                    />

                    <input
                      placeholder="License Plate"
                      value={edit.licensePlate ?? ride.licensePlate}
                      onChange={(e) => handleRideFieldChange(ride.id, "licensePlate", e.target.value)}
                    />

                  </div>
                </div>

                <p><strong>Status:</strong> {getStatusLabel(ride.status)}</p>

                {ride.passengers && ride.passengers.length > 0 && (

                  <div style={{ marginTop: "10px" }}>

                    <strong>Passengers:</strong>

                    <div style={{
                      display: "flex",
                      gap: "8px",
                      marginTop: "5px",
                      flexWrap: "wrap"
                    }}>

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

                <div style={{ marginTop: "10px" }}>
                  <strong>Additional passengers:</strong>

                  {(edit.externalPassengers ?? ride.externalPassengers ?? []).map(p => (

                    <div key={p.id} style={{ display: "flex", gap: "6px", marginTop: "6px" }}>

                      <input
                        placeholder="Name"
                        value={p.name}
                        onChange={(e) =>
                          updateExternalPassenger(ride.id, p.id, "name", e.target.value)
                        }
                      />

                      <input
                        placeholder="Last Name"
                        value={p.lastName}
                        onChange={(e) =>
                          updateExternalPassenger(ride.id, p.id, "lastName", e.target.value)
                        }
                      />

                    </div>

                  ))}

                  <button
                    style={{ marginTop: "6px" }}
                    onClick={() => addExternalPassenger(ride.id)}
                  >
                    Add Passenger
                  </button>

                </div>

                <button
                  style={{ marginTop: "10px" }}
                  onClick={() => saveDriverUpdate(ride)}
                >
                  Save Ride Info
                </button>

                {ride.status === 1 && (

                  <>
                    <div style={{
                      border: "1px solid #ccc",
                      padding: "10px",
                      marginTop: "12px",
                      height: "150px",
                      overflowY: "auto"
                    }}>

                      {(messages[ride.id] || []).map(m => (

                        <div key={m.id} style={{ marginBottom: "6px" }}>
                          <strong>{m.senderName}</strong>: {m.text}
                        </div>

                      ))}

                    </div>

                    <div style={{ display: "flex", gap: "6px", marginTop: "6px" }}>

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

                  </>

                )}

                {rideRequests[ride.id] && rideRequests[ride.id].length > 0 && (

                  <div style={{ marginTop: "12px" }}>

                    <strong>Requests:</strong>

                    {rideRequests[ride.id].map(req => (

                      <div key={req.id} style={{ marginTop: "8px" }}>

                        <div style={{ display: "flex", alignItems: "center", gap: "8px" }}>

                          <img
                            src={
                              req.passengerProfilePictureUrl
                                ? `https://localhost:7261${req.passengerProfilePictureUrl}`
                                : "/default-avatar.png"
                            }
                            style={{
                              width: 30,
                              height: 30,
                              borderRadius: "50%",
                              cursor: "pointer"
                            }}
                            onClick={() => navigate(`/users/${req.passengerId}/reviews`)}
                          />

                          <span
                            style={{ cursor: "pointer" }}
                            onClick={() => navigate(`/users/${req.passengerId}/reviews`)}
                          >
                            {req.passengerName} {req.passengerLastName}
                          </span>

                        </div>

                        <p>Status: {getRequestStatusLabel(req.status)}</p>

                        {req.status === 0 && (
                          <>
                            <button onClick={() => handleAccept(req.id)}>Accept</button>
                            <button onClick={() => handleReject(req.id, ride.id)}>Reject</button>
                          </>
                        )}

                        {req.status === 1 && (
                          <button onClick={() => handleKick(req.id)}>
                            Kick Passenger
                          </button>
                        )}

                      </div>

                    ))}

                  </div>

                )}

                <div style={{ display: "flex", gap: "10px", marginTop: "10px" }}>

                  {ride.status === 0 && (
                    <>
                      <button onClick={() => handleActivate(ride.id)}>Activate</button>
                      <button onClick={() => handleCancel(ride.id)}>Cancel</button>
                    </>
                  )}

                  {ride.status === 1 && (
                    <>
                      <button onClick={() => handleComplete(ride.id)}>Complete</button>
                      <button onClick={() => handleCancel(ride.id)}>Cancel</button>
                    </>
                  )}

                </div>

              </div>

            );

          })

        )}

      </div>

    </>
  );
}
import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import api from "../api/axios";
import Navbar from "../components/Navbar";

function MyRideRequests() {
  const [requests, setRequests] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const navigate = useNavigate();

  useEffect(() => {
    fetchRequests();
  }, []);

  const fetchRequests = async () => {
    try {
      setLoading(true);

      const res = await api.get("/RideRequests/my");

      const allRequests = res.data || [];

      const pending = allRequests.filter(r => r.status === 0);

      setRequests(pending);

    } catch (err) {

      console.error("FETCH ERROR:", err);

      if (err.response?.status === 401)
        setError("Session expired. Please login again.");
      else
        setError("Failed to load ride requests.");

    } finally {
      setLoading(false);
    }
  };

  const handleCancel = async (requestId) => {
    try {

      await api.post(`/RideRequests/${requestId}/cancel`);

      setRequests(prev =>
        prev.filter(r => r.id !== requestId)
      );

    } catch (err) {

      console.error("CANCEL ERROR:", err);

      if (err.response?.status === 400)
        alert(err.response.data.message);
      else if (err.response?.status === 401)
        alert("Session expired. Login again.");
      else
        alert("Failed to cancel request.");

    }
  };

  const getStatusLabel = (status) => {
    switch (status) {
      case 0: return "Pending";
      case 1: return "Accepted";
      case 2: return "Rejected";
      case 3: return "Cancelled";
      default: return "Unknown";
    }
  };

  if (loading)
    return (
      <>
        <Navbar />
        <div style={page}>
          <p>Loading requests...</p>
        </div>
      </>
    );

  return (
    <>
      <Navbar />

      <div style={page}>
        <div style={container}>

          <h2 style={title}>My Ride Requests</h2>

          {error && (
            <p style={{ color: "red" }}>{error}</p>
          )}

          {requests.length === 0 ? (
            <p>No pending ride requests.</p>
          ) : (
            <div style={{ marginTop: "20px" }}>
              {requests.map(req => (
                <div key={req.id} style={card}>

                  <div style={route}>
                    {req.fromCityName} → {req.toCityName}
                  </div>

                  <div style={infoRow}>
                    <strong>Departure:</strong>
                    {new Date(req.departureTime).toLocaleString()}
                  </div>

                  <div style={infoRow}>
                    <strong>Status:</strong>
                    {getStatusLabel(req.status)}
                  </div>

                  <div style={driverRow}>

                    <strong>Driver:</strong>

                    <img
                      src={
                        req.driverProfilePictureUrl
                          ? `https://localhost:7261${req.driverProfilePictureUrl}`
                          : "/default-avatar.png"
                      }
                      style={driverAvatar}
                      onClick={() => navigate(`/users/${req.driverId}/reviews`)}
                    />

                    <span
                      style={driverName}
                      onClick={() => navigate(`/users/${req.driverId}/reviews`)}
                    >
                      {req.driverName} {req.driverLastName}
                    </span>

                  </div>

                  {/* PASSENGERS */}

                  {req.passengers && req.passengers.length > 0 && (

                    <div style={{ marginTop: "12px" }}>

                      <strong>Passengers:</strong>

                      <div style={passengerList}>

                        {req.passengers.map(p => (

                          <div key={p.id} style={passengerItem}>

                            <img
                              src={
                                p.profilePictureUrl
                                  ? `https://localhost:7261${p.profilePictureUrl}`
                                  : "/default-avatar.png"
                              }
                              style={passengerAvatar}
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

                  {/* EXTERNAL PASSENGERS */}

                  {req.externalPassengers && req.externalPassengers.length > 0 && (

                    <div style={{ marginTop: "12px" }}>

                      <strong>Additional passengers:</strong>

                      <div style={externalPassengers}>

                        {req.externalPassengers.map(p => (

                          <div key={p.id}>
                            {p.name} {p.lastName}
                          </div>

                        ))}

                      </div>

                    </div>

                  )}

                  <button
                    onClick={() => handleCancel(req.id)}
                    style={cancelButton}
                  >
                    Cancel Request
                  </button>

                </div>
              ))}
            </div>
          )}

        </div>
      </div>
    </>
  );
}

/* PAGE */

const page = {
  background: "#F3F4F6",
  minHeight: "100vh",
  padding: "40px 20px",
  display: "flex",
  justifyContent: "center"
};

const container = {
  width: "100%",
  maxWidth: "900px"
};

const title = {
  color: "#1E3A8A",
  marginBottom: "20px"
};

/* CARD */

const card = {
  background: "white",
  border: "1px solid #E5E7EB",
  borderRadius: "10px",
  padding: "20px",
  marginBottom: "16px",
  boxShadow: "0 2px 6px rgba(0,0,0,0.05)"
};

const route = {
  fontSize: "18px",
  fontWeight: "600",
  color: "#1E3A8A",
  marginBottom: "8px"
};

const infoRow = {
  marginBottom: "6px"
};

/* DRIVER */

const driverRow = {
  display: "flex",
  alignItems: "center",
  gap: "10px",
  marginTop: "10px"
};

const driverAvatar = {
  width: 36,
  height: 36,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer"
};

const driverName = {
  cursor: "pointer",
  color: "#1E3A8A",
  fontWeight: "500"
};

/* PASSENGERS */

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

const passengerAvatar = {
  width: 30,
  height: 30,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer"
};

const externalPassengers = {
  marginTop: "6px",
  display: "flex",
  flexDirection: "column",
  gap: "4px"
};

/* BUTTON */

const cancelButton = {
  marginTop: "14px",
  padding: "8px 14px",
  background: "#dc2626",
  color: "white",
  border: "none",
  borderRadius: "6px",
  cursor: "pointer"
};

export default MyRideRequests;
import { useEffect, useState } from "react";
import { useParams, useNavigate } from "react-router-dom";
import api from "../api/axios";
import Navbar from "../components/Navbar";

export default function RideRequests() {
  const { rideId } = useParams();
  const navigate = useNavigate();

  const [ride, setRide] = useState(null);
  const [requests, setRequests] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    fetchRide();
    fetchRequests();
  }, []);

  const fetchRide = async () => {
    try {
      const res = await api.get(`/Rides/${rideId}`);
      setRide(res.data);
    } catch (err) {
      console.error(err);
    }
  };

  const fetchRequests = async () => {
    try {
      setLoading(true);
      const res = await api.get(`/RideRequests/ride/${rideId}`);
      setRequests(res.data || []);
    } catch (err) {
      console.error(err);
      setError("Failed to load requests");
    } finally {
      setLoading(false);
    }
  };

  const handleAccept = async (rideRequestId) => {
    try {
      await api.post("/RideRequests/accept", { rideRequestId });

      setRequests(prev =>
        prev.map(r =>
          r.id === rideRequestId ? { ...r, status: 1 } : r
        )
      );
    } catch (err) {
      alert(err.response?.data?.message || "Failed to accept request");
    }
  };

  const handleReject = async (rideRequestId) => {
    try {
      await api.post("/RideRequests/reject", { rideRequestId });

      setRequests(prev =>
        prev.map(r =>
          r.id === rideRequestId ? { ...r, status: 2 } : r
        )
      );
    } catch (err) {
      alert(err.response?.data?.message || "Failed to reject request");
    }
  };

  const handleKick = async (rideRequestId) => {
    try {
      await api.post(`/RideRequests/${rideRequestId}/kick`);

      setRequests(prev =>
        prev.map(r =>
          r.id === rideRequestId ? { ...r, status: 2 } : r
        )
      );
    } catch (err) {
      alert("Failed to remove passenger");
    }
  };

  const getStatusLabel = (status) => {
    switch (status) {
      case 0: return "Pending";
      case 1: return "Accepted";
      case 2: return "Rejected";
      default: return "Unknown";
    }
  };

  const getRideStatusLabel = (status) => {
    switch (status) {
      case 0: return "Created";
      case 1: return "Active";
      case 2: return "Completed";
      case 3: return "Cancelled";
      default: return "Unknown";
    }
  };

  if (loading) {
    return (
      <>
        <Navbar />
        <p style={{ padding: "30px" }}>Loading requests...</p>
      </>
    );
  }

  return (
    <>
      <Navbar />

      <div style={{ padding: "30px" }}>
        <h2>Ride Requests</h2>

        {ride && (
          <div
            style={{
              border: "1px solid #ffffff",
              padding: "20px",
              marginBottom: "25px",
              maxWidth: "520px",
              borderRadius: "12px",
              backgroundColor: "dark grey",
              boxShadow: "0 4px 12px rgba(0,0,0,0.08)"
            }}
          >
            <h3 style={{ marginTop: 0, marginBottom: "15px" }}>
              Ride Details
            </h3>

            <p><strong>Route:</strong> {ride.fromCityId} → {ride.toCityId}</p>
            <p><strong>Departure:</strong> {new Date(ride.departureTime).toLocaleString()}</p>
            <p><strong>Seats:</strong> {ride.availableSeats}</p>
            <p><strong>Price:</strong> {ride.pricePerSeat}</p>
            <p><strong>Status:</strong> {getRideStatusLabel(ride.status)}</p>
          </div>
        )}

        {error && <p style={{ color: "red" }}>{error}</p>}

        {requests.length === 0 ? (
          <p>No requests for this ride.</p>
        ) : (
          requests.map(req => (
            <div
              key={req.id}
              style={{
                border: "1px solid #ddd",
                padding: "15px",
                marginBottom: "10px",
                maxWidth: "500px",
                borderRadius: "6px"
              }}
            >
              <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
                <img
                  src={
                    req.passengerProfilePictureUrl
                      ? `https://localhost:7261${req.passengerProfilePictureUrl}`
                      : "/default-avatar.png"
                  }
                  style={{
                    width: 35,
                    height: 35,
                    borderRadius: "50%",
                    objectFit: "cover",
                    cursor: "pointer"
                  }}
                  onClick={() => navigate(`/users/${req.passengerId}/reviews`)}
                />

                <span
                  style={{ cursor: "pointer" }}
                  onClick={() => navigate(`/users/${req.passengerId}/reviews`)}
                >
                  {req.passengerName}
                </span>
              </div>

              <p>
                <strong>Status:</strong> {getStatusLabel(req.status)}
              </p>

              {req.status === 0 && (
                <div style={{ display: "flex", gap: "10px", marginTop: "10px" }}>
                  <button onClick={() => handleAccept(req.id)}>Accept</button>
                  <button onClick={() => handleReject(req.id)}>Reject</button>
                </div>
              )}

              {req.status === 1 && (
                <div style={{ marginTop: "10px" }}>
                  <button onClick={() => handleKick(req.id)}>
                    Kick Passenger
                  </button>
                </div>
              )}
            </div>
          ))
        )}
      </div>
    </>
  );
}
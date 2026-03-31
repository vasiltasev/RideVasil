import { useEffect, useState } from "react";
import { useParams, useNavigate } from "react-router-dom";
import api from "../api/axios";
import Navbar from "../components/Navbar";

function RideDetails() {
  const { id } = useParams();
  const navigate = useNavigate();

  const [ride, setRide] = useState(null);
  const [error, setError] = useState("");
  const [requesting, setRequesting] = useState(false);
  const [leaving, setLeaving] = useState(false);

  useEffect(() => {
    fetchRide();
  }, [id]);

  const fetchRide = async () => {
    try {
      const res = await api.get(`/rides/${id}`);
      setRide(res.data);
    } catch (err) {
      console.error(err);
      setError("Failed to load ride");
    }
  };

  const handleRequestSeat = async () => {
    setError("");
    setRequesting(true);

    try {
      await api.post("/RideRequests/request", {
        rideId: id
      });

      fetchRide();

    } catch (err) {
      console.error("REQUEST ERROR:", err);

      if (err.response?.status === 400)
        setError(err.response.data.message);
      else if (err.response?.status === 401)
        setError("Session expired. Login again.");
      else
        setError("Failed to request seat");

    } finally {
      setRequesting(false);
    }
  };

  const handleLeaveRide = async () => {
    setLeaving(true);
    setError("");

    try {
      await api.post(`/RideRequests/${id}/leave`);
      fetchRide();
    } catch (err) {
      console.error("LEAVE ERROR:", err);
      setError("Failed to leave ride");
    } finally {
      setLeaving(false);
    }
  };

  const getRequestStatusLabel = (status) => {
    switch (status) {
      case 0: return "Pending";
      case 1: return "Accepted";
      case 2: return "Rejected";
      case 3: return "Cancelled";
      default: return null;
    }
  };

  if (!ride)
    return (
      <>
        <Navbar />
        <p style={{ padding: "30px" }}>Loading ride...</p>
      </>
    );

  return (
    <>
      <Navbar />

      <div style={{ padding: "30px" }}>
        <h2>Ride Details</h2>

        <div
          style={{
            border: "1px solid #ddd",
            padding: "20px",
            marginTop: "15px",
            maxWidth: "500px"
          }}
        >
          {/* DRIVER CARD */}
          <div
            onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
            style={{
              display: "flex",
              alignItems: "center",
              gap: "12px",
              marginBottom: "15px",
              cursor: "pointer"
            }}
          >
            <img
              src={
                ride.driverProfilePictureUrl
                  ? `https://localhost:7261${ride.driverProfilePictureUrl}`
                  : "/default-avatar.png"
              }
              style={{
                width: 45,
                height: 45,
                borderRadius: "50%",
                objectFit: "cover"
              }}
            />

            <div>
              <strong>{ride.driverName}</strong>
              <div style={{ fontSize: "12px", color: "#777" }}>
                View reviews
              </div>
            </div>
          </div>

          <p><strong>From City:</strong> {ride.fromCityName}</p>
          <p><strong>To City:</strong> {ride.toCityName}</p>

          <p>
            <strong>Departure:</strong>{" "}
            {new Date(ride.departureTime).toLocaleString()}
          </p>

          <p><strong>Status:</strong> {ride.status}</p>
          <p><strong>Available Seats:</strong> {ride.availableSeats}</p>
          <p><strong>Price per Seat:</strong> {ride.pricePerSeat}</p>

          <p><strong>Driver Rating:</strong> {ride.driverRating ?? "N/A"}</p>
          <p><strong>Notes:</strong> {ride.notes || "None"}</p>

          {/* REQUEST BUTTON */}
          {ride.myRequestStatus == null && (
            <button
              onClick={handleRequestSeat}
              disabled={requesting}
              style={{ marginTop: "15px" }}
            >
              {requesting ? "Requesting..." : "Request Seat"}
            </button>
          )}

          {/* REQUEST STATUS */}
          {ride.myRequestStatus != null && (
            <p style={{ marginTop: "15px" }}>
              <strong>Your Request Status:</strong>{" "}
              {getRequestStatusLabel(ride.myRequestStatus)}
            </p>
          )}

          {/* LEAVE BUTTON */}
          {ride.myRequestStatus === 1 && (
            <button
              onClick={handleLeaveRide}
              disabled={leaving}
              style={{ marginTop: "10px" }}
            >
              {leaving ? "Leaving..." : "Leave Ride"}
            </button>
          )}

          {error && (
            <p style={{ color: "red", marginTop: "10px" }}>
              {error}
            </p>
          )}
        </div>
      </div>
    </>
  );
}

export default RideDetails;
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

      // only keep pending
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

      // remove cancelled request from list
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
        <p style={{ padding: "30px" }}>Loading requests...</p>
      </>
    );

  return (
    <>
      <Navbar />

      <div style={{ padding: "30px" }}>
        <h2>My Ride Requests</h2>

        {error && (
          <p style={{ color: "red" }}>{error}</p>
        )}

        {requests.length === 0 ? (
          <p>No pending ride requests.</p>
        ) : (
          <div style={{ marginTop: "20px" }}>
            {requests.map(req => (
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

                <p>
                  <strong>Route:</strong> {req.fromCityName} → {req.toCityName}
                </p>

                <p>
                  <strong>Departure:</strong>{" "}
                  {new Date(req.departureTime).toLocaleString()}
                </p>

                <p>
                  <strong>Status:</strong>{" "}
                  {getStatusLabel(req.status)}
                </p>

                <div
                  style={{
                    display: "flex",
                    alignItems: "center",
                    gap: "10px",
                    marginTop: "5px"
                  }}
                >
                  <strong>Driver:</strong>

                  <img
                    src={
                      req.driverProfilePictureUrl
                        ? `https://localhost:7261${req.driverProfilePictureUrl}`
                        : "/default-avatar.png"
                    }
                    style={{
                      width: 35,
                      height: 35,
                      borderRadius: "50%",
                      objectFit: "cover",
                      cursor: "pointer"
                    }}
                    onClick={() => navigate(`/users/${req.driverId}/reviews`)}
                  />

                  <span
                    style={{ cursor: "pointer" }}
                    onClick={() => navigate(`/users/${req.driverId}/reviews`)}
                  >
                    {req.driverName} {req.driverLastName}
                  </span>
                </div>
                
                {/* PASSENGERS (registered users) */}
                {req.passengers && req.passengers.length > 0 && (

                  <div style={{ marginTop: "10px" }}>

                    <strong>Passengers:</strong>

                    <div style={{
                      display: "flex",
                      gap: "8px",
                      marginTop: "5px",
                      flexWrap: "wrap"
                    }}>

                      {req.passengers.map(p => (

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

                {/* EXTERNAL PASSENGERS */}
                {req.externalPassengers && req.externalPassengers.length > 0 && (

                  <div style={{ marginTop: "10px" }}>

                    <strong>Additional passengers:</strong>

                    <div style={{
                      marginTop: "5px",
                      display: "flex",
                      flexDirection: "column",
                      gap: "4px"
                    }}>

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
                  style={{ marginTop: "10px" }}
                >
                  Cancel Request
                </button>

              </div>
            ))}
          </div>
        )}
      </div>
    </>
  );
}

export default MyRideRequests;
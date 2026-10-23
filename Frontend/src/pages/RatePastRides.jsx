import { useEffect, useState } from "react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import { useNavigate } from "react-router-dom";

function RatePastRides() {
  const [rides, setRides] = useState([]);
  const [participants, setParticipants] = useState({});
  const [ratings, setRatings] = useState({});
  const [comments, setComments] = useState({});
  const [loading, setLoading] = useState(true);

  const navigate = useNavigate();

  useEffect(() => {
    fetchRides();
  }, []);

  const fetchRides = async () => {
    try {
      const res = await api.get("/rides/past");
      const ridesData = res.data || [];

      setRides(ridesData);

      ridesData.forEach(r => fetchParticipants(r.rideId));

    } catch (err) {
      console.error("PAST RIDES ERROR:", err);
    } finally {
      setLoading(false);
    }
  };

  const fetchParticipants = async (rideId) => {
    try {

      const res = await api.get(`/rides/${rideId}/participants-to-rate`);

      setParticipants(prev => ({
        ...prev,
        [rideId]: res.data
      }));

    } catch (err) {
      console.error("PARTICIPANTS ERROR:", err);
    }
  };

  const submitRating = async (rideId, ratedUserId) => {

    try {

      await api.post("/ratings", {
        rideId: rideId,
        toUserId: ratedUserId,
        score: ratings[ratedUserId],
        comment: comments[ratedUserId] || ""
      });

      alert("Rating submitted");

      setParticipants(prev => {

        const ride = prev[rideId];
        if (!ride) return prev;

        if (ride.isDriver) {

          return {
            ...prev,
            [rideId]: {
              ...ride,
              passengers: ride.passengers.filter(p => p.id !== ratedUserId)
            }
          };

        } else {

          return {
            ...prev,
            [rideId]: {
              ...ride,
              driver: null
            }
          };

        }

      });

    } catch (err) {

      console.error("RATING ERROR:", err);
      alert(err.response?.data?.message || "Failed to rate user");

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

  const ridesToRate = rides.filter(ride => {

    const rp = participants[ride.rideId];

    if (!rp) return false;

    if (rp.isDriver) {
      return rp.passengers && rp.passengers.length > 0;
    }

    return rp.driver != null;

  });

  return (
    <>
      <Navbar />

      <div style={page}>
        <div style={container}>

          <h2 style={title}>Rate Your Past Rides</h2>

          {ridesToRate.length === 0 ? (
            <p>No users left to rate.</p>
          ) : (
            ridesToRate.map((ride) => {

              const rideParticipants = participants[ride.rideId];

              return (
                <div key={ride.rideId} style={rideCard}>

                  {/* DRIVER INFO */}

                  <div style={driverHeader}>

                    <img
                      src={
                        ride.driverProfilePictureUrl
                          ? `https://localhost:7261${ride.driverProfilePictureUrl}`
                          : "/default-avatar.png"
                      }
                      style={avatar}
                      onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                    />

                    <div>

                      <strong
                        style={driverName}
                        onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                      >
                        {ride.driverName} {rideParticipants.driverLastName}
                      </strong>

                      <div style={route}>
                        {ride.fromCityName} → {ride.toCityName}
                      </div>

                      <div style={date}>
                        {new Date(ride.departureTime).toLocaleString()}
                      </div>

                    </div>

                  </div>

                  <div style={roleLabel}>
                    {ride.isDriver ? "You were the driver" : "You were a passenger"}
                  </div>

                  {rideParticipants && (

                    <div style={{ marginTop: "18px" }}>

                      {/* DRIVER VIEW */}

                      {rideParticipants.isDriver && (
                        <>
                          <strong>Rate Passengers</strong>

                          {rideParticipants.passengers.map(p => (
                            <div key={p.id} style={rateCard}>

                              <div style={userRow}>

                                <img
                                  src={
                                    p.profilePictureUrl
                                      ? `https://localhost:7261${p.profilePictureUrl}`
                                      : "/default-avatar.png"
                                  }
                                  style={avatarSmall}
                                  onClick={() => navigate(`/users/${p.id}/reviews`)}
                                />

                                <strong
                                  style={driverName}
                                  onClick={() => navigate(`/users/${p.id}/reviews`)}
                                >
                                  {p.name} {p.lastName}
                                </strong>

                              </div>

                              <div style={ratingRow}>

                                <select
                                  style={select}
                                  onChange={(e) =>
                                    setRatings({
                                      ...ratings,
                                      [p.id]: Number(e.target.value)
                                    })
                                  }
                                >
                                  <option value="">Rate</option>
                                  <option value="1">1 ⭐</option>
                                  <option value="2">2 ⭐</option>
                                  <option value="3">3 ⭐</option>
                                  <option value="4">4 ⭐</option>
                                  <option value="5">5 ⭐</option>
                                </select>

                                <button
                                  style={submitButton}
                                  onClick={() => submitRating(ride.rideId, p.id)}
                                >
                                  Submit
                                </button>

                              </div>

                              <textarea
                                placeholder="Leave a comment"
                                style={textarea}
                                onChange={(e) =>
                                  setComments({
                                    ...comments,
                                    [p.id]: e.target.value
                                  })
                                }
                              />

                            </div>
                          ))}
                        </>
                      )}

                      {/* PASSENGER VIEW */}

                      {!rideParticipants.isDriver && rideParticipants.driver && (
                        <>
                          <strong>Rate Driver</strong>

                          <div style={rateCard}>

                            <div style={userRow}>

                              <img
                                src={
                                  rideParticipants.driver.profilePictureUrl
                                    ? `https://localhost:7261${rideParticipants.driver.profilePictureUrl}`
                                    : "/default-avatar.png"
                                }
                                style={avatarSmall}
                                onClick={() => navigate(`/users/${rideParticipants.driver.id}/reviews`)}
                              />

                              <strong
                                style={driverName}
                                onClick={() => navigate(`/users/${rideParticipants.driver.id}/reviews`)}
                              >
                                {rideParticipants.driver.name} {rideParticipants.driver.lastName}
                              </strong>

                            </div>

                            <div style={ratingRow}>

                              <select
                                style={select}
                                onChange={(e) =>
                                  setRatings({
                                    ...ratings,
                                    [rideParticipants.driver.id]: Number(e.target.value)
                                  })
                                }
                              >
                                <option value="">Rate</option>
                                <option value="1">1 ⭐</option>
                                <option value="2">2 ⭐</option>
                                <option value="3">3 ⭐</option>
                                <option value="4">4 ⭐</option>
                                <option value="5">5 ⭐</option>
                              </select>

                              <button
                                style={submitButton}
                                onClick={() =>
                                  submitRating(ride.rideId, rideParticipants.driver.id)
                                }
                              >
                                Submit
                              </button>

                            </div>

                            <textarea
                              placeholder="Leave a comment"
                              style={textarea}
                              onChange={(e) =>
                                setComments({
                                  ...comments,
                                  [rideParticipants.driver.id]: e.target.value
                                })
                              }
                            />

                          </div>
                        </>
                      )}

                    </div>
                  )}

                </div>
              );
            })
          )}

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
  maxWidth: "900px"
};

const title = {
  color: "#1E3A8A",
  marginBottom: "25px"
};

const rideCard = {
  background: "white",
  border: "1px solid #E5E7EB",
  borderRadius: "10px",
  padding: "22px",
  marginBottom: "20px",
  boxShadow: "0 2px 6px rgba(0,0,0,0.05)"
};

const driverHeader = {
  display: "flex",
  alignItems: "center",
  gap: "12px"
};

const avatar = {
  width: 45,
  height: 45,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer"
};

const avatarSmall = {
  width: 36,
  height: 36,
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer"
};

const driverName = {
  cursor: "pointer",
  color: "#1E3A8A"
};

const route = {
  fontSize: "14px"
};

const date = {
  fontSize: "13px",
  color: "#666"
};

const roleLabel = {
  marginTop: "10px",
  fontSize: "14px",
  color: "#777"
};

const rateCard = {
  border: "1px solid #E5E7EB",
  padding: "12px",
  marginTop: "10px",
  borderRadius: "8px"
};

const userRow = {
  display: "flex",
  alignItems: "center",
  gap: "10px"
};

const ratingRow = {
  marginTop: "8px",
  display: "flex",
  gap: "10px",
  alignItems: "center"
};

const select = {
  padding: "6px",
  borderRadius: "6px",
  border: "1px solid #ccc"
};

const submitButton = {
  padding: "6px 12px",
  background: "#1E3A8A",
  color: "white",
  border: "none",
  borderRadius: "6px",
  cursor: "pointer"
};

const textarea = {
  marginTop: "8px",
  width: "100%",
  height: "60px",
  borderRadius: "6px",
  border: "1px solid #ccc",
  padding: "6px"
};

export default RatePastRides;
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
        <p style={{ padding: "30px" }}>Loading rides...</p>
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

      <div style={{ padding: "30px" }}>
        <h2>Rate Your Past Rides</h2>

        {ridesToRate.length === 0 ? (
          <p>No users left to rate.</p>
        ) : (
          ridesToRate.map((ride) => {

            const rideParticipants = participants[ride.rideId];

            return (
              <div
                key={ride.rideId}
                style={{
                  border: "1px solid #ddd",
                  padding: "15px",
                  marginBottom: "15px",
                  borderRadius: "6px",
                  maxWidth: "520px"
                }}
              >

                {/* DRIVER INFO */}
                <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
                  <img
                    src={
                      ride.driverProfilePictureUrl
                        ? `https://localhost:7261${ride.driverProfilePictureUrl}`
                        : "/default-avatar.png"
                    }
                    style={{
                      width: 40,
                      height: 40,
                      borderRadius: "50%",
                      objectFit: "cover",
                      cursor: "pointer"
                    }}
                    onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                  />

                  <div>
                    <strong
                      style={{ cursor: "pointer" }}
                      onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                    >
                      {ride.driverName} {rideParticipants.driverLastName}
                    </strong>

                    <div>
                      {ride.fromCityName} → {ride.toCityName}
                    </div>

                    <div>
                      {new Date(ride.departureTime).toLocaleString()}
                    </div>
                  </div>
                </div>

                <div style={{ marginTop: "8px", fontSize: "14px", color: "#888" }}>
                  {ride.isDriver ? "You were the driver" : "You were a passenger"}
                </div>

                {rideParticipants && (
                  <div style={{ marginTop: "15px" }}>

                    {/* DRIVER VIEW */}
                    {rideParticipants.isDriver && (
                      <>
                        <strong>Rate Passengers</strong>

                        {rideParticipants.passengers.map(p => (
                          <div
                            key={p.id}
                            style={{
                              border: "1px solid #eee",
                              padding: "10px",
                              marginTop: "8px",
                              borderRadius: "6px"
                            }}
                          >

                            <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
                              <img
                                src={
                                  p.profilePictureUrl
                                    ? `https://localhost:7261${p.profilePictureUrl}`
                                    : "/default-avatar.png"
                                }
                                style={{
                                  width: 35,
                                  height: 35,
                                  borderRadius: "50%",
                                  objectFit: "cover",
                                  cursor: "pointer"
                                }}
                                onClick={() => navigate(`/users/${p.id}/reviews`)}
                              />

                              <strong
                                style={{ cursor: "pointer" }}
                                onClick={() => navigate(`/users/${p.id}/reviews`)}
                              >
                                {p.name} {p.lastName}
                              </strong>
                            </div>

                            <div style={{ marginTop: "8px" }}>
                              <select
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
                                onClick={() => submitRating(ride.rideId, p.id)}
                                style={{ marginLeft: "10px" }}
                              >
                                Submit
                              </button>
                            </div>

                            <textarea
                              placeholder="Leave a comment"
                              style={{
                                marginTop: "8px",
                                width: "100%",
                                height: "60px"
                              }}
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

                        <div
                          style={{
                            border: "1px solid #eee",
                            padding: "10px",
                            marginTop: "8px",
                            borderRadius: "6px"
                          }}
                        >

                          <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
                            <img
                              src={
                                rideParticipants.driver.profilePictureUrl
                                  ? `https://localhost:7261${rideParticipants.driver.profilePictureUrl}`
                                  : "/default-avatar.png"
                              }
                              style={{
                                width: 35,
                                height: 35,
                                borderRadius: "50%",
                                objectFit: "cover",
                                cursor: "pointer"
                              }}
                              onClick={() => navigate(`/users/${rideParticipants.driver.id}/reviews`)}
                            />

                            <strong
                              style={{ cursor: "pointer" }}
                              onClick={() => navigate(`/users/${rideParticipants.driver.id}/reviews`)}
                            >
                              {rideParticipants.driver.name} {rideParticipants.driver.lastName}
                            </strong>
                          </div>

                          <div style={{ marginTop: "8px" }}>
                            <select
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
                              onClick={() =>
                                submitRating(ride.rideId, rideParticipants.driver.id)
                              }
                              style={{ marginLeft: "10px" }}
                            >
                              Submit
                            </button>
                          </div>

                          <textarea
                            placeholder="Leave a comment"
                            style={{
                              marginTop: "8px",
                              width: "100%",
                              height: "60px"
                            }}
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
    </>
  );
}

export default RatePastRides;
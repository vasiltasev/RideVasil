import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import api from "../api/axios";
import Navbar from "../components/Navbar";

function PastRideDetails() {
  const { rideId } = useParams();

  const [participants, setParticipants] = useState(null);
  const [ratings, setRatings] = useState({});
  const [comments, setComments] = useState({});
  const [rated, setRated] = useState({});

  useEffect(() => {
    const fetchParticipants = async () => {
      try {
        const res = await api.get(`/rides/${rideId}/participants`);
        setParticipants(res.data);
      } catch (err) {
        console.error("PARTICIPANTS ERROR:", err);
      }
    };

    fetchParticipants();
  }, [rideId]);

  const submitRating = async (ratedUserId) => {
    try {
      await api.post("/ratings", {
        rideId: rideId,
        toUserId: ratedUserId,
        score: ratings[ratedUserId],
        comment: comments[ratedUserId] || ""
      });

      setRated(prev => ({ ...prev, [ratedUserId]: true }));
      alert("Rating submitted");
    } catch (err) {
      console.error("RATING ERROR:", err);
      alert(err.response?.data?.message || "Failed to rate user");
    }
  };

  if (!participants)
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
        <h2>Ride Participants</h2>

        {/* DRIVER VIEW */}
        {participants.isDriver && (
          <>
            <h3>Passengers</h3>

            {participants.passengers.map(p => (
              <div
                key={p.id}
                style={{
                  border: "1px solid #ddd",
                  padding: "15px",
                  marginBottom: "10px",
                  borderRadius: "6px",
                  maxWidth: "450px"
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
                      width: 40,
                      height: 40,
                      borderRadius: "50%",
                      objectFit: "cover"
                    }}
                  />

                  <strong>{p.name} {p.lastName}</strong>
                </div>

                {rated[p.id] ? (
                  <p style={{ marginTop: "10px", color: "#16A34A" }}>Rated ✓</p>
                ) : (
                <>
                <div style={{ marginTop: "10px" }}>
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
                    onClick={() => submitRating(p.id)}
                    style={{ marginLeft: "10px" }}
                  >
                    Submit
                  </button>
                </div>

                <textarea
                  placeholder="Leave a comment"
                  style={{
                    marginTop: "10px",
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
                </>
                )}
              </div>
            ))}

            {/* EXTERNAL PASSENGERS */}
            {participants.externalPassengers && participants.externalPassengers.length > 0 && (
              <>
                <h3>Additional passengers (no account)</h3>

                {participants.externalPassengers.map(p => (
                  <div
                    key={p.id}
                    style={{
                      border: "1px solid #ddd",
                      padding: "10px",
                      marginBottom: "8px",
                      borderRadius: "6px",
                      maxWidth: "450px"
                    }}
                  >
                    {p.name} {p.lastName}
                  </div>
                ))}
              </>
            )}
          </>
        )}

        {/* PASSENGER VIEW */}
        {!participants.isDriver && (
        <>
            <h3>Driver</h3>

            <div
            style={{
                border: "1px solid #ddd",
                padding: "15px",
                borderRadius: "6px",
                maxWidth: "450px"
            }}
            >
            <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
                <img
                src={
                    participants.driver.profilePictureUrl
                    ? `https://localhost:7261${participants.driver.profilePictureUrl}`
                    : "/default-avatar.png"
                }
                style={{
                    width: 40,
                    height: 40,
                    borderRadius: "50%",
                    objectFit: "cover"
                }}
                />

                <strong>
                {participants.driver.name} {participants.driver.lastName}
                </strong>
            </div>

            {rated[participants.driver.id] ? (
                <p style={{ marginTop: "10px", color: "#16A34A" }}>Rated ✓</p>
            ) : (
            <>
            <div style={{ marginTop: "10px" }}>
                <select
                onChange={(e) =>
                    setRatings({
                    ...ratings,
                    [participants.driver.id]: Number(e.target.value)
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
                onClick={() => submitRating(participants.driver.id)}
                style={{ marginLeft: "10px" }}
                >
                Submit
                </button>
            </div>

            <textarea
                placeholder="Leave a comment"
                style={{
                marginTop: "10px",
                width: "100%",
                height: "60px"
                }}
                onChange={(e) =>
                setComments({
                    ...comments,
                    [participants.driver.id]: e.target.value
                })
                }
            />
            </>
            )}
            </div>

            {/* PASSENGERS */}
            <h3 style={{ marginTop: "20px" }}>Passengers</h3>

            {participants.passengers.map(p => (
            <div
                key={p.id}
                style={{
                border: "1px solid #ddd",
                padding: "10px",
                marginBottom: "8px",
                borderRadius: "6px",
                maxWidth: "450px"
                }}
            >
                {p.name} {p.lastName}
            </div>
            ))}

            {/* EXTERNAL PASSENGERS */}
            {participants.externalPassengers &&
            participants.externalPassengers.length > 0 && (
                <>
                <h3 style={{ marginTop: "20px" }}>
                    Additional passengers (no account)
                </h3>

                {participants.externalPassengers.map(p => (
                    <div
                    key={p.id}
                    style={{
                        border: "1px solid #ddd",
                        padding: "10px",
                        marginBottom: "8px",
                        borderRadius: "6px",
                        maxWidth: "450px"
                    }}
                    >
                    {p.name} {p.lastName}
                    </div>
                ))}
                </>
            )}
        </>
        )}
      </div>
    </>
  );
}

export default PastRideDetails;
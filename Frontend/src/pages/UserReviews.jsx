import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import api from "../api/axios";
import Navbar from "../components/Navbar";

function UserReviews() {
  const { userId } = useParams();

  const [reviews, setReviews] = useState([]);
  const [profile, setProfile] = useState(null);

  useEffect(() => {
    const fetchProfile = async () => {
      try {
        const res = await api.get(`/users/${userId}`);
        setProfile(res.data);
      } catch (err) {
        console.error("PROFILE ERROR:", err);
      }
    };

    const fetchReviews = async () => {
      try {
        const res = await api.get(`/ratings/user/${userId}`);
        setReviews(res.data || []);
      } catch (err) {
        console.error("REVIEWS ERROR:", err);
      }
    };

    fetchProfile();
    fetchReviews();
  }, [userId]);

  return (
    <>
      <Navbar />

      <div style={{ padding: "30px", maxWidth: "700px", margin: "auto" }}>

        {profile && (
          <div
            style={{
              border: "1px solid #ddd",
              padding: "20px",
              borderRadius: "8px",
              marginBottom: "25px"
            }}
          >
            <div style={{ display: "flex", alignItems: "center", gap: "20px" }}>

              <img
                src={
                  profile.profilePictureUrl
                    ? `https://localhost:7261${profile.profilePictureUrl}`
                    : "/default-avatar.png"
                }
                alt="avatar"
                style={{
                  width: "80px",
                  height: "80px",
                  borderRadius: "50%",
                  objectFit: "cover"
                }}
              />

              <div>
                <h2 style={{ margin: 0 }}>{profile.name} {profile.lastName}</h2>

                <div style={{ color: "#777", fontSize: "14px" }}>
                  {profile.gender} • {profile.age} years old
                </div>

                <div style={{ marginTop: "5px" }}>
                  ⭐ {profile.averageRating.toFixed(2)} ({profile.totalRatings} reviews)
                </div>
              </div>
            </div>

            <div
              style={{
                display: "flex",
                gap: "40px",
                marginTop: "20px",
                fontSize: "14px"
              }}
            >
              <div>
                <strong>{profile.driverCompletedRides}</strong>
                <div>Driver rides</div>
              </div>

              <div>
                <strong>{profile.passengerCompletedRides}</strong>
                <div>Passenger rides</div>
              </div>
            </div>
          </div>
        )}

        <h3>Reviews</h3>

        {reviews.length === 0 && <p>No reviews yet.</p>}

        {reviews.map(r => (
          <div
            key={r.id}
            style={{
              border: "1px solid #ddd",
              padding: "15px",
              marginBottom: "10px",
              borderRadius: "6px"
            }}
          >
            <div style={{ fontWeight: "bold" }}>
              {r.score} ⭐
            </div>

            {r.comment && (
              <p style={{ marginTop: "8px" }}>
                {r.comment}
              </p>
            )}

            <div style={{ fontSize: "12px", color: "#777" }}>
              {new Date(r.createdAt).toLocaleDateString()}
            </div>
          </div>
        ))}

      </div>
    </>
  );
}

export default UserReviews;
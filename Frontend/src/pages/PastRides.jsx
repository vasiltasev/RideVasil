import { useEffect, useState } from "react";
import api from "../api/axios";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";

function PastRides() {
  const [rides, setRides] = useState([]);
  const navigate = useNavigate();

  useEffect(() => {
    fetchPastRides();
  }, []);

  const fetchPastRides = async () => {
    try {
      const res = await api.get("/rides/completed-user-rides");
      setRides(res.data);
    } catch (err) {
      console.error("Failed to load past rides", err);
    }
  };

  return (
    <>
      <Navbar />

      <div style={{ padding: "30px" }}>
        <h2>Past Rides</h2>

        {rides.length === 0 && <p>No past rides.</p>}

        {rides.map((ride) => (
          <div
            key={ride.id}
            style={{
              border: "1px solid #ccc",
              padding: "20px",
              marginBottom: "20px",
              borderRadius: "8px",
            }}
          >
            <h3>
              {ride.fromCityName} → {ride.toCityName}
            </h3>

            <p>
              <strong>Departure:</strong>{" "}
              {new Date(ride.departureTime).toLocaleString()}
            </p>

            <p>
              <strong>Price per seat:</strong> {ride.pricePerSeat}
            </p>

            <p>
              <strong>Driver:</strong>{" "}
              <span
                style={{ cursor: "pointer", color: "#4ea1ff" }}
                onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
              >
                {ride.driverName} {ride.driverLastName}
              </span>
            </p>

            <p>
              <strong>Car:</strong>{" "}
              {ride.carMake} {ride.carModel} ({ride.carYear}) – {ride.carColor}
            </p>

            <p>
              <strong>License Plate:</strong> {ride.licensePlate}
            </p>

            {ride.notes && (
              <p>
                <strong>Notes:</strong> {ride.notes}
              </p>
            )}

            {/* REGISTERED PASSENGERS */}
            {ride.passengers && ride.passengers.length > 0 && (
              <div style={{ marginTop: "10px" }}>
                <strong>Passengers:</strong>

                <div style={{ display: "flex", gap: "10px", marginTop: "5px" }}>
                  {ride.passengers.map((p) => (
                    <img
                      key={p.id}
                      title={`${p.name} ${p.lastName}`}
                      src={
                        p.profilePictureUrl
                          ? `https://localhost:7261${p.profilePictureUrl}`
                          : "/default-avatar.png"
                      }
                      style={{
                        width: "35px",
                        height: "35px",
                        borderRadius: "50%",
                        cursor: "pointer",
                      }}
                      onClick={() => navigate(`/users/${p.id}/reviews`)}
                    />
                  ))}
                </div>
              </div>
            )}

            {/* EXTERNAL PASSENGERS */}
            {ride.externalPassengers && ride.externalPassengers.length > 0 && (
              <div style={{ marginTop: "15px" }}>
                <strong>Additional passengers (no account):</strong>

                <ul style={{ marginTop: "5px", paddingLeft: "18px" }}>
                  {ride.externalPassengers.map((p) => (
                    <li key={p.id}>
                      {p.name} {p.lastName}
                    </li>
                  ))}
                </ul>
              </div>
            )}
          </div>
        ))}
      </div>
    </>
  );
}

export default PastRides;
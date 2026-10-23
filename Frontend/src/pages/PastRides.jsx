import { useEffect, useState } from "react";
import api from "../api/axios";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";

function PastRides() {
  const [rides, setRides] = useState([]);
  const navigate = useNavigate();

  useEffect(() => {
    const fetchPastRides = async () => {
      try {
        const res = await api.get("/rides/completed-user-rides");
        setRides(res.data);
      } catch (err) {
        console.error("Failed to load past rides", err);
      }
    };

    fetchPastRides();
  }, []);

  return (
    <>
      <Navbar />

      <div style={pageStyle}>
        <div style={container}>

          <h2 style={title}>Past Rides</h2>

          {rides.length === 0 && <p>No past rides.</p>}

          {rides.map((ride) => (
            <div key={ride.id} style={rideCard}>

              <h3 style={route}>
                {ride.fromCityName} → {ride.toCityName}
              </h3>

              <div style={infoRow}>
                <strong>Departure:</strong>
                {new Date(ride.departureTime).toLocaleString()}
              </div>

              <div style={infoRow}>
                <strong>Price per seat:</strong> {ride.pricePerSeat}
              </div>

              <div style={infoRow}>
                <strong>Driver:</strong>

                <span
                  style={driverLink}
                  onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                >
                  {ride.driverName} {ride.driverLastName}
                </span>
              </div>

              <div style={infoRow}>
                <strong>Car:</strong>
                {ride.carMake} {ride.carModel} ({ride.carYear}) – {ride.carColor}
              </div>

              <div style={infoRow}>
                <strong>License Plate:</strong> {ride.licensePlate}
              </div>

              {ride.notes && (
                <div style={infoRow}>
                  <strong>Notes:</strong> {ride.notes}
                </div>
              )}

              {/* REGISTERED PASSENGERS */}

              {ride.passengers && ride.passengers.length > 0 && (
                <div style={{ marginTop: "15px" }}>
                  <strong>Passengers:</strong>

                  <div style={passengerList}>
                    {ride.passengers.map((p) => (
                      <img
                        key={p.id}
                        title={`${p.name} ${p.lastName}`}
                        src={
                          p.profilePictureUrl
                            ? `https://localhost:7261${p.profilePictureUrl}`
                            : "/default-avatar.png"
                        }
                        style={passengerAvatar}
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

                  <ul style={externalList}>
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
      </div>
    </>
  );
}

/* PAGE */

const pageStyle = {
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

/* RIDE CARD */

const rideCard = {
  background: "white",
  border: "1px solid #E5E7EB",
  padding: "22px",
  marginBottom: "20px",
  borderRadius: "10px",
  boxShadow: "0 2px 6px rgba(0,0,0,0.05)"
};

const route = {
  marginBottom: "12px",
  color: "#1E3A8A"
};

const infoRow = {
  marginBottom: "6px",
  fontSize: "15px"
};

/* DRIVER */

const driverLink = {
  cursor: "pointer",
  color: "#1E3A8A",
  marginLeft: "6px",
  fontWeight: "500"
};

/* PASSENGERS */

const passengerList = {
  display: "flex",
  gap: "10px",
  marginTop: "8px",
  flexWrap: "wrap"
};

const passengerAvatar = {
  width: "38px",
  height: "38px",
  borderRadius: "50%",
  objectFit: "cover",
  cursor: "pointer",
  border: "2px solid #E5E7EB"
};

const externalList = {
  marginTop: "6px",
  paddingLeft: "20px"
};

export default PastRides;
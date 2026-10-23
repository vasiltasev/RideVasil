import { useState } from "react";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";
import api from "../api/axios";

function Home() {

  const navigate = useNavigate();

  const [fromCity, setFromCity] = useState("");
  const [toCity, setToCity] = useState("");

  const [fromCityId, setFromCityId] = useState(null);
  const [toCityId, setToCityId] = useState(null);

  const [fromSuggestions, setFromSuggestions] = useState([]);
  const [toSuggestions, setToSuggestions] = useState([]);

  const [departureDate, setDepartureDate] = useState("");

  const [driverGender, setDriverGender] = useState("");
  const [sortBy, setSortBy] = useState("");
  const [sortOrder, setSortOrder] = useState("");

  const [rides, setRides] = useState([]);
  const [loading, setLoading] = useState(false);

  const [page, setPage] = useState(1);

  const searchCities = async (query, setSuggestions) => {

    if (!query) {
      setSuggestions([]);
      return;
    }

    try {

      const res = await api.get("/cities/search", {
        params: { query }
      });

      setSuggestions(res.data);

    } catch (err) {
      console.error("City search error:", err);
    }
  };

  const handleFromChange = (e) => {

    const value = e.target.value;

    setFromCity(value);
    setFromCityId(null);

    searchCities(value, setFromSuggestions);
  };

  const handleToChange = (e) => {

    const value = e.target.value;

    setToCity(value);
    setToCityId(null);

    searchCities(value, setToSuggestions);
  };

  const selectFromCity = (city) => {

    setFromCity(city.name);
    setFromCityId(city.id);
    setFromSuggestions([]);
  };

  const selectToCity = (city) => {

    setToCity(city.name);
    setToCityId(city.id);
    setToSuggestions([]);
  };

  const performSearch = async (targetPage) => {

    if (!fromCityId || !toCityId) {
      alert("Please select cities from the list.");
      return;
    }

    setLoading(true);

    try {

      const params = {
        FromCityId: fromCityId,
        ToCityId: toCityId,
        DepartureDate: departureDate || null,
        Page: targetPage,
        PageSize: 10
      };

      if (driverGender !== "")
        params.DriverGender = parseInt(driverGender);

      if (sortBy)
        params.SortBy = sortBy;

      if (sortOrder)
        params.SortOrder = sortOrder;

      const res = await api.get("/rides/search", { params });

      setRides(res.data || []);
      setPage(targetPage);

    } catch (err) {

      console.error("SEARCH ERROR:", err);
      alert("Failed to search rides");

    } finally {

      setLoading(false);

    }
  };

  const handleSearch = () => {
    performSearch(1);
  };

  const changePage = (newPage) => {

    if (newPage < 1) return;

    performSearch(newPage);
  };

  const handleRequestSeat = async (rideId) => {

    try {

      await api.post("/RideRequests/request", { rideId });

      performSearch(page);

    } catch (err) {

      alert(err.response?.data?.message || "Failed to request seat");

    }
  };

  const handleLeaveRide = async (rideId) => {

    try {

      await api.post(`/RideRequests/${rideId}/leave`);

      performSearch(page);

    } catch {

      alert("Failed to leave ride");

    }
  };

  const getRequestStatusLabel = (status) => {

    switch (status) {

      case 0: return "Pending";
      case 1: return "Accepted";
      case 2: return "Rejected";
      case 3: return "Cancelled";
      default: return "Unknown";

    }
  };

  const getStatusLabel = (status) => {

    switch (status) {

      case 0: return "Created";
      case 1: return "Active";
      case 2: return "Completed";
      case 3: return "Cancelled";
      default: return "Unknown";

    }
  };

  return (

    <>
      <Navbar />

      <div style={pageLayout}>

        {/* LEFT FILTER PANEL */}

        <div style={filterPanel}>

          <h2 style={panelTitle}>Search Rides</h2>

          <div style={{ position: "relative" }}>
            <input
              type="text"
              placeholder="From city"
              value={fromCity}
              onChange={handleFromChange}
              style={input}
            />

            {fromSuggestions.length > 0 && (
              <div style={suggestionsBox}>
                {fromSuggestions.map(city => (
                  <div
                    key={city.id}
                    onClick={() => selectFromCity(city)}
                    style={suggestionItem}
                  >
                    {city.name}
                  </div>
                ))}
              </div>
            )}
          </div>

          <div style={{ position: "relative", marginTop: "12px" }}>
            <input
              type="text"
              placeholder="To city"
              value={toCity}
              onChange={handleToChange}
              style={input}
            />

            {toSuggestions.length > 0 && (
              <div style={suggestionsBox}>
                {toSuggestions.map(city => (
                  <div
                    key={city.id}
                    onClick={() => selectToCity(city)}
                    style={suggestionItem}
                  >
                    {city.name}
                  </div>
                ))}
              </div>
            )}
          </div>

          <input
            type="date"
            value={departureDate}
            onChange={(e) => setDepartureDate(e.target.value)}
            style={{ ...input, marginTop: "12px" }}
          />

          <select
            value={driverGender}
            onChange={(e) => setDriverGender(e.target.value)}
            style={{ ...input, marginTop: "12px" }}
          >
            <option value="">Any driver</option>
            <option value="0">Male driver</option>
            <option value="1">Female driver</option>
          </select>

          <select
            value={sortBy}
            onChange={(e) => setSortBy(e.target.value)}
            style={{ ...input, marginTop: "12px" }}
          >
            <option value="">Sort By</option>
            <option value="price">Price</option>
            <option value="departure">Departure Time</option>
          </select>

          <select
            value={sortOrder}
            onChange={(e) => setSortOrder(e.target.value)}
            style={{ ...input, marginTop: "12px" }}
          >
            <option value="">Order</option>
            <option value="asc">Ascending</option>
            <option value="desc">Descending</option>
          </select>
            <hr></hr>
          <button onClick={handleSearch} className="primary-button">
            Search
          </button>

        </div>

        {/* RESULTS */}

        <div style={resultsPanel}>

          {loading && <p>Searching rides...</p>}

          {rides.length > 0 && (

            <>
              <h3 style={{ color: "#1E3A8A" }}>Results</h3>

              {rides.map(ride => (

                <div key={ride.id} style={rideCard}>

                  <div
                    onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                    style={driverHeader}
                  >

                    <img
                      src={
                        ride.driverProfilePictureUrl
                          ? `https://localhost:7261${ride.driverProfilePictureUrl}`
                          : "/default-avatar.png"
                      }
                      style={avatar}
                    />

                    <div>
                      <strong>{ride.driverName} {ride.driverLastName}</strong>
                      <div style={{ fontSize: 12, color: "#777" }}>
                        Rating: {ride.driverRating ?? "N/A"}
                      </div>
                    </div>

                  </div>

                  <div style={route}>
                    {ride.fromCityName} → {ride.toCityName}
                  </div>

                  <div>Departure: {new Date(ride.departureTime).toLocaleString()}</div>
                  <div>Status: {getStatusLabel(ride.status)}</div>
                  <div>Seats: {ride.availableSeats}</div>
                  <div>Price: {ride.pricePerSeat}</div>

                  <div style={{ marginTop: 8 }}>
                    <strong>Car:</strong> {ride.carMake} {ride.carModel} ({ride.carYear})
                  </div>

                  <div>Color: {ride.carColor}</div>
                  {ride.passengers && ride.passengers.length > 0 && (

                    <div style={{ marginTop: "12px" }}>

                      <strong>Passengers:</strong>

                      <div style={{
                        marginTop: "8px",
                        display: "flex",
                        flexDirection: "column",
                        gap: "6px"
                      }}>

                        {ride.passengers.map(p => (

                          <div
                            key={p.id}
                            onClick={() => navigate(`/users/${p.id}/reviews`)}
                            style={{
                              display: "flex",
                              alignItems: "center",
                              gap: "8px",
                              cursor: "pointer"
                            }}
                          >

                            <img
                              src={
                                p.profilePictureUrl
                                  ? `https://localhost:7261${p.profilePictureUrl}`
                                  : "/default-avatar.png"
                              }
                              style={{
                                width: 28,
                                height: 28,
                                borderRadius: "50%",
                                objectFit: "cover"
                              }}
                            />

                            <span style={{ fontSize: "14px" }}>
                              {p.name} {p.lastName}
                            </span>

                          </div>

                        ))}

                      </div>

                    </div>

                  )}
                  {ride.externalPassengers && ride.externalPassengers.length > 0 && (

                    <div style={{ marginTop: "10px" }}>

                      <strong>Additional passengers:</strong>

                      <div style={{
                        marginTop: "5px",
                        display: "flex",
                        flexDirection: "column",
                        gap: "4px"
                      }}>

                        {ride.externalPassengers.map(p => (

                          <div key={p.id}>
                            {p.name} {p.lastName}
                          </div>

                        ))}

                      </div>

                    </div>

                  )}

                  {ride.myRequestStatus == null && (
                    <button
                      className="primary-button"
                      onClick={() => handleRequestSeat(ride.id)}
                      style={{width: "40%"}}
                    >
                      Request Seat
                    </button>
                  )}

                  {ride.myRequestStatus != null && (
                    <div style={{ marginTop: 10 }}>
                      Your Request: {getRequestStatusLabel(ride.myRequestStatus)}
                    </div>
                  )}

                  {ride.myRequestStatus === 1 && (
                    <button
                      style={actionButton}
                      onClick={() => handleLeaveRide(ride.id)}
                    >
                      Leave Ride
                    </button>
                  )}

                </div>

              ))}

              <div style={pagination}>

                <button disabled={page === 1} onClick={() => changePage(page - 1)}>
                  Previous
                </button>

                <span>Page {page}</span>

                <button disabled={rides.length < 10} onClick={() => changePage(page + 1)}>
                  Next
                </button>

              </div>

            </>
          )}

        </div>

      </div>
    </>
  );
}

/* LAYOUT */

const pageLayout = {
  display: "flex",
  gap: "40px",
  padding: "40px",
  maxWidth: "1400px",
  margin: "0 auto",
  alignItems: "flex-start",
  flexWrap: "wrap"
};

const filterPanel = {
  width: "320px",
  minWidth: "260px",
  background: "white",
  padding: "25px",
  borderRadius: "10px",
  boxShadow: "0 2px 10px rgba(0,0,0,0.08)",
  height: "fit-content",
  top: "100px"
};

const resultsPanel = {
  flex: 1
};

const panelTitle = {
  color: "#1E3A8A",
  marginBottom: "20px"
};

/* INPUTS */

const input = {
  width: "100%",
  padding: "10px",
  borderRadius: "6px",
  border: "1px solid #ccc"
};

/* RIDE CARD */

const rideCard = {
  border: "1px solid #E5E7EB",
  borderRadius: "10px",
  padding: "18px",
  marginTop: "15px",
  background: "white",
  boxShadow: "0 1px 4px rgba(0,0,0,0.05)"
};

const driverHeader = {
  display: "flex",
  alignItems: "center",
  gap: "10px",
  marginBottom: "10px",
  cursor: "pointer"
};

const avatar = {
  width: 36,
  height: 36,
  borderRadius: "50%",
  objectFit: "cover"
};

const route = {
  fontWeight: "bold",
  marginBottom: "6px"
};

const actionButton = {
  marginTop: "12px",
  padding: "8px 14px",
  background: "#1E3A8A",
  color: "white",
  border: "none",
  borderRadius: "6px",
  cursor: "pointer"
};

const pagination = {
  marginTop: "25px",
  display: "flex",
  gap: "10px",
  alignItems: "center"
};

const suggestionsBox = {
  position: "absolute",
  width: "100%",
  background: "white",
  border: "1px solid #ddd",
  zIndex: 10
};

const suggestionItem = {
  padding: "8px",
  cursor: "pointer",
  borderBottom: "1px solid #eee"
};

export default Home;
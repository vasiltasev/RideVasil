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

      <div style={{ padding: "30px", display: "flex", justifyContent: "center" }}>

        <div style={{ width: "450px" }}>

          <h2>Search Rides</h2>

          {/* FROM CITY */}

          <div style={{ position: "relative" }}>

            <input
              type="text"
              placeholder="From city"
              value={fromCity}
              onChange={handleFromChange}
              style={{ width: "100%" }}
            />

            {fromSuggestions.length > 0 && (

              <div style={{
                border: "1px solid #ddd",
                background: "white",
                position: "absolute",
                width: "100%",
                zIndex: 10
              }}>

                {fromSuggestions.map(city => (

                  <div
                    key={city.id}
                    onClick={() => selectFromCity(city)}
                    style={{
                      padding: "8px",
                      cursor: "pointer",
                      borderBottom: "1px solid #eee",
                      color: "black"
                    }}
                  >
                    {city.name}
                  </div>

                ))}

              </div>

            )}

          </div>

          {/* TO CITY */}

          <div style={{ position: "relative", marginTop: "10px" }}>

            <input
              type="text"
              placeholder="To city"
              value={toCity}
              onChange={handleToChange}
              style={{ width: "100%" }}
            />

            {toSuggestions.length > 0 && (

              <div style={{
                border: "1px solid #ddd",
                background: "white",
                position: "absolute",
                width: "100%",
                zIndex: 10
              }}>

                {toSuggestions.map(city => (

                  <div
                    key={city.id}
                    onClick={() => selectToCity(city)}
                    style={{
                      padding: "8px",
                      cursor: "pointer",
                      borderBottom: "1px solid #eee",
                      color: "black"
                    }}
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
            style={{ width: "100%", marginTop: "10px" }}
          />

          {/* DRIVER FILTER */}

          <select
            value={driverGender}
            onChange={(e) => setDriverGender(e.target.value)}
            style={{ width: "100%", marginTop: "10px" }}
          >
            <option value="">Any driver</option>
            <option value="0">Male driver</option>
            <option value="1">Female driver</option>
          </select>

          {/* SORT */}

          <select
            value={sortBy}
            onChange={(e) => setSortBy(e.target.value)}
            style={{ width: "100%", marginTop: "10px" }}
          >
            <option value="">Sort By</option>
            <option value="price">Price</option>
            <option value="departure">Departure Time</option>
          </select>

          <select
            value={sortOrder}
            onChange={(e) => setSortOrder(e.target.value)}
            style={{ width: "100%", marginTop: "10px" }}
          >
            <option value="">Order</option>
            <option value="asc">Ascending</option>
            <option value="desc">Descending</option>
          </select>

          <button
            onClick={handleSearch}
            style={{
              width: "100%",
              padding: "10px",
              marginTop: "10px"
            }}
          >
            Search
          </button>

          {loading && <p style={{ marginTop: "20px" }}>Searching rides...</p>}

          {rides.length > 0 && (

            <div style={{ marginTop: "25px" }}>

              <h3>Results</h3>

              {rides.map(ride => (

                <div
                  key={ride.id}
                  style={{
                    border: "1px solid #ddd",
                    padding: "18px",
                    marginTop: "12px",
                    borderRadius: "8px"
                  }}
                >

                  <div
                    onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                    style={{
                      display: "flex",
                      alignItems: "center",
                      gap: "10px",
                      marginBottom: "12px",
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
                        width: 36,
                        height: 36,
                        borderRadius: "50%",
                        objectFit: "cover"
                      }}
                    />

                    <div>
                      <strong>{ride.driverName} {ride.driverLastName}</strong>
                      <div style={{ fontSize: "12px", color: "#777" }}>
                        Rating: {ride.driverRating ?? "N/A"}
                      </div>
                    </div>

                  </div>

                  <div>
                    <strong>{ride.fromCityName} → {ride.toCityName}</strong>
                  </div>

                  <div>
                    Departure: {new Date(ride.departureTime).toLocaleString()}
                  </div>

                  <div>Status: {getStatusLabel(ride.status)}</div>
                  <div>Seats: {ride.availableSeats}</div>
                  <div>Price: {ride.pricePerSeat}</div>
                  <div style={{ marginTop: "8px" }}>
                    <strong>Car:</strong> {ride.carMake} {ride.carModel} ({ride.carYear})
                  </div>

                  <div>
                    Color: {ride.carColor}
                  </div>

                  

                  {ride.passengers && ride.passengers.length > 0 && (

                    <div style={{ marginTop: "10px" }}>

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
                      style={{ marginTop: "12px" }}
                      onClick={() => handleRequestSeat(ride.id)}
                    >
                      Request Seat
                    </button>

                  )}

                  {ride.myRequestStatus != null && (

                    <div style={{ marginTop: "10px" }}>
                      Your Request: {getRequestStatusLabel(ride.myRequestStatus)}
                    </div>

                  )}

                  {ride.myRequestStatus === 1 && (

                    <button
                      style={{ marginTop: "8px" }}
                      onClick={() => handleLeaveRide(ride.id)}
                    >
                      Leave Ride
                    </button>

                  )}

                </div>

              ))}

              {/* PAGINATION */}

              <div style={{
                marginTop: "20px",
                display: "flex",
                justifyContent: "center",
                gap: "10px"
              }}>

                <button
                  disabled={page === 1}
                  onClick={() => changePage(page - 1)}
                >
                  Previous
                </button>

                <span>Page {page}</span>

                <button
                  disabled={rides.length < 10}
                  onClick={() => changePage(page + 1)}
                >
                  Next
                </button>

              </div>

            </div>

          )}

        </div>

      </div>

    </>
  );
}

export default Home;
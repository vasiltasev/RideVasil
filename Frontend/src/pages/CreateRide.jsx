import { useState } from "react";
import api from "../api/axios";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";

const CreateRide = () => {
  const navigate = useNavigate();

  const [form, setForm] = useState({
    fromCityId: null,
    toCityId: null,
    departureTime: "",
    availableSeats: "",
    pricePerSeat: "",
    notes: "",

    carMake: "",
    carModel: "",
    carYear: "",
    licensePlate: "",
    carColor: ""
  });

  const [externalPassengers, setExternalPassengers] = useState([]);

  const [fromCityInput, setFromCityInput] = useState("");
  const [toCityInput, setToCityInput] = useState("");

  const [fromSuggestions, setFromSuggestions] = useState([]);
  const [toSuggestions, setToSuggestions] = useState([]);

  const handleChange = (e) => {
    setForm({
      ...form,
      [e.target.name]: e.target.value
    });
  };

  const addExternalPassenger = () => {
    setExternalPassengers(prev => [...prev, { name: "", lastName: "" }]);
  };

  const updateExternalPassenger = (index, field, value) => {
    const copy = [...externalPassengers];
    copy[index][field] = value;
    setExternalPassengers(copy);
  };

  const removeExternalPassenger = (index) => {
    const copy = [...externalPassengers];
    copy.splice(index, 1);
    setExternalPassengers(copy);
  };

  const searchCities = async (query, setSuggestions) => {
    if (!query) {
      setSuggestions([]);
      return;
    }

    try {
      const res = await api.get("/cities/search", { params: { query } });
      setSuggestions(res.data);
    } catch (err) {
      console.error(err);
    }
  };

  const handleFromCityChange = (e) => {
    const value = e.target.value;
    setFromCityInput(value);
    setForm({ ...form, fromCityId: null });
    searchCities(value, setFromSuggestions);
  };

  const handleToCityChange = (e) => {
    const value = e.target.value;
    setToCityInput(value);
    setForm({ ...form, toCityId: null });
    searchCities(value, setToSuggestions);
  };

  const selectFromCity = (city) => {
    setFromCityInput(city.name);
    setForm({ ...form, fromCityId: city.id });
    setFromSuggestions([]);
  };

  const selectToCity = (city) => {
    setToCityInput(city.name);
    setForm({ ...form, toCityId: city.id });
    setToSuggestions([]);
  };

  const handleSubmit = async (e) => {
    e.preventDefault();

    if (!form.fromCityId || !form.toCityId) {
      alert("Please select cities from the dropdown.");
      return;
    }

    try {
      await api.post("/Rides/create", {
        fromCityId: form.fromCityId,
        toCityId: form.toCityId,
        departureTime: new Date(form.departureTime).toISOString(),
        availableSeats: Number(form.availableSeats),
        pricePerSeat: Number(form.pricePerSeat),
        notes: form.notes || null,

        carMake: form.carMake,
        carModel: form.carModel,
        carYear: Number(form.carYear),
        licensePlate: form.licensePlate,
        carColor: form.carColor,

        externalPassengers
      });

      navigate("/");
    } catch (err) {
      console.error(err.response?.data || err.message);
      alert("Failed to create ride");
    }
  };

  return (
    <>
      <Navbar />

      <div style={page}>
        <div style={card}>

          <h2 style={title}>Create Ride</h2>

          <form onSubmit={handleSubmit}>

            {/* FROM CITY */}
            <div style={fieldWrapper}>
              <input
                value={fromCityInput}
                placeholder="From city"
                onChange={handleFromCityChange}
                required
                style={input}
              />

              {fromSuggestions.length > 0 && (
                <div style={suggestions}>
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

            {/* TO CITY */}
            <div style={fieldWrapper}>
              <input
                value={toCityInput}
                placeholder="To city"
                onChange={handleToCityChange}
                required
                style={input}
              />

              {toSuggestions.length > 0 && (
                <div style={suggestions}>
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

            <input type="datetime-local" name="departureTime" onChange={handleChange} required style={input}/>
            <input name="availableSeats" placeholder="Seats" type="number" onChange={handleChange} required style={input}/>
            <input name="pricePerSeat" placeholder="Price per seat" type="number" onChange={handleChange} required style={input}/>
            <input name="notes" placeholder="Notes (optional)" onChange={handleChange} style={input}/>

            {/* CAR DETAILS */}
            <h3 style={section}>Car Details</h3>

            <input name="carMake" placeholder="Car Make" onChange={handleChange} required style={input}/>
            <input name="carModel" placeholder="Car Model" onChange={handleChange} required style={input}/>
            <input name="carYear" placeholder="Car Year" type="number" onChange={handleChange} required style={input}/>
            <input name="licensePlate" placeholder="License Plate" onChange={handleChange} required style={input}/>
            <input name="carColor" placeholder="Car Color" onChange={handleChange} required style={input}/>

            {/* EXTERNAL PASSENGERS */}
            <h3 style={section}>Passengers without account</h3>

            {externalPassengers.map((p, index) => (
              <div key={index} style={passengerRow}>
                <input
                  placeholder="Name"
                  value={p.name}
                  style={inputSmall}
                  onChange={(e) => updateExternalPassenger(index, "name", e.target.value)}
                />

                <input
                  placeholder="Last Name"
                  value={p.lastName}
                  style={inputSmall}
                  onChange={(e) => updateExternalPassenger(index, "lastName", e.target.value)}
                />

                <button type="button" style={removeButton} onClick={() => removeExternalPassenger(index)}>
                  ✕
                </button>
              </div>
            ))}

            <button type="button" onClick={addExternalPassenger} style={addPassengerBtn}>
              Add Passenger
            </button>

            <button type="submit" style={submitBtn}>
              Create Ride
            </button>

          </form>

        </div>
      </div>
    </>
  );
};

export default CreateRide;

/* STYLES */

const page = {
  padding: "40px",
  display: "flex",
  justifyContent: "center"
};

const card = {
  width: "100%",
  maxWidth: "520px",
  background: "white",
  padding: "28px",
  borderRadius: "12px",
  border: "1px solid #E5E7EB",
  boxShadow: "0 4px 14px rgba(0,0,0,0.08)"
};

const title = {
  marginBottom: "20px",
  color: "#1E3A8A"
};

const section = {
  marginTop: "18px",
  marginBottom: "10px",
  fontWeight: "600"
};

const fieldWrapper = {
  position: "relative",
  marginBottom: "12px"
};

const input = {
  width: "100%",
  padding: "9px 11px",
  borderRadius: "6px",
  border: "1px solid #D1D5DB",
  marginBottom: "10px"
};

const inputSmall = {
  flex: 1,
  padding: "7px 9px",
  borderRadius: "6px",
  border: "1px solid #D1D5DB"
};

const suggestions = {
  position: "absolute",
  width: "100%",
  background: "white",
  border: "1px solid #ccc",
  borderRadius: "6px",
  boxShadow: "0 4px 10px rgba(0,0,0,0.1)",
  zIndex: 10
};

const suggestionItem = {
  padding: "8px 10px",
  cursor: "pointer"
};

const passengerRow = {
  display: "flex",
  gap: "6px",
  marginBottom: "8px"
};

const removeButton = {
  background: "#ef4444",
  color: "white",
  border: "none",
  borderRadius: "6px",
  padding: "6px 10px",
  cursor: "pointer"
};

const addPassengerBtn = {
  marginTop: "5px",
  marginBottom: "18px",
  padding: "8px 12px",
  borderRadius: "6px",
  border: "none",
  background: "#1E3A8A",
  color: "white",
  cursor: "pointer"
};

const submitBtn = {
  width: "100%",
  padding: "12px",
  borderRadius: "8px",
  border: "none",
  background: "#1E3A8A",
  color: "white",
  fontWeight: "600",
  cursor: "pointer"
};
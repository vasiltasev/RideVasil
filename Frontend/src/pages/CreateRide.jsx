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
    setExternalPassengers(prev => [
      ...prev,
      { name: "", lastName: "" }
    ]);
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

      <div style={{ padding: "30px", maxWidth: "500px", margin: "auto" }}>
        <h2>Create Ride</h2>

        <form onSubmit={handleSubmit}>

          {/* FROM CITY */}
          <div style={{ position: "relative" }}>
            <input
              value={fromCityInput}
              placeholder="From city"
              onChange={handleFromCityChange}
              required
              style={{ width: "100%", marginBottom: "10px" }}
            />

            {fromSuggestions.length > 0 && (
              <div style={{ position: "absolute", background: "white", width: "100%", border: "1px solid #ccc", zIndex: 10 }}>
                {fromSuggestions.map(city => (
                  <div
                    key={city.id}
                    onClick={() => selectFromCity(city)}
                    style={{ padding: "8px", cursor: "pointer", color: "black" }}
                  >
                    {city.name}
                  </div>
                ))}
              </div>
            )}
          </div>

          {/* TO CITY */}
          <div style={{ position: "relative" }}>
            <input
              value={toCityInput}
              placeholder="To city"
              onChange={handleToCityChange}
              required
              style={{ width: "100%", marginBottom: "10px" }}
            />

            {toSuggestions.length > 0 && (
              <div style={{ position: "absolute", background: "white", width: "100%", border: "1px solid #ccc", zIndex: 10 }}>
                {toSuggestions.map(city => (
                  <div
                    key={city.id}
                    onClick={() => selectToCity(city)}
                    style={{ padding: "8px", cursor: "pointer", color: "black" }}
                  >
                    {city.name}
                  </div>
                ))}
              </div>
            )}
          </div>

          <input type="datetime-local" name="departureTime" onChange={handleChange} required style={{ width: "100%", marginBottom: "10px" }} />

          <input name="availableSeats" placeholder="Seats" type="number" onChange={handleChange} required style={{ width: "100%", marginBottom: "10px" }} />

          <input name="pricePerSeat" placeholder="Price per seat" type="number" onChange={handleChange} required style={{ width: "100%", marginBottom: "10px" }} />

          <input name="notes" placeholder="Notes (optional)" onChange={handleChange} style={{ width: "100%", marginBottom: "10px" }} />

          {/* CAR DETAILS */}
          <h3>Car Details</h3>

          <input name="carMake" placeholder="Car Make" onChange={handleChange} required style={{ width: "100%", marginBottom: "10px" }} />

          <input name="carModel" placeholder="Car Model" onChange={handleChange} required style={{ width: "100%", marginBottom: "10px" }} />

          <input name="carYear" placeholder="Car Year" type="number" onChange={handleChange} required style={{ width: "100%", marginBottom: "10px" }} />

          <input name="licensePlate" placeholder="License Plate" onChange={handleChange} required style={{ width: "100%", marginBottom: "10px" }} />

          <input name="carColor" placeholder="Car Color" onChange={handleChange} required style={{ width: "100%", marginBottom: "10px" }} />

          {/* EXTERNAL PASSENGERS */}
          <h3>Passengers without account</h3>

          {externalPassengers.map((p, index) => (
            <div key={index} style={{ display: "flex", gap: "5px", marginBottom: "8px" }}>
              <input
                placeholder="Name"
                value={p.name}
                onChange={(e) => updateExternalPassenger(index, "name", e.target.value)}
              />

              <input
                placeholder="Last Name"
                value={p.lastName}
                onChange={(e) => updateExternalPassenger(index, "lastName", e.target.value)}
              />

              <button type="button" onClick={() => removeExternalPassenger(index)}>
                X
              </button>
            </div>
          ))}

          <button type="button" onClick={addExternalPassenger} style={{ marginBottom: "15px" }}>
            Add Passenger
          </button>

          <button type="submit" style={{ width: "100%", padding: "10px" }}>
            Create Ride
          </button>

        </form>
      </div>
    </>
  );
};

export default CreateRide;
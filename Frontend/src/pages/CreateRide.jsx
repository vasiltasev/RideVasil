import { useEffect, useState } from "react";
import api from "../api/axios";
import { useNavigate } from "react-router-dom";
import { ArrowRight, CarFront, CircleDot, MapPin, MessageCircle, Plus, ShieldCheck, Users } from "lucide-react";
import Navbar from "../components/Navbar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import StatusBadge from "../components/ui/StatusBadge";
import RouteMap from "../components/ui/RouteMap";
import TextField from "../components/ui/TextField";
import { LIMITS, MAX_SAVED_CARS, carLabel, departureDateLimits, departureError, externalPassengersErrors, firstError, rideDetailsErrors, samePlate, seatsError } from "../utils/validation";

const dateLimits = departureDateLimits();

const CreateRide = () => {
  const navigate = useNavigate();

  const [form, setForm] = useState({
    fromCityId: null,
    toCityId: null,
    departureDate: "",
    departureClock: "",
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

  // Profile -> My cars; carChoice is a saved car id or "manual"
  const [cars, setCars] = useState(null);
  const [carChoice, setCarChoice] = useState("manual");
  const [saveCar, setSaveCar] = useState(false);

  // start with the default car filled in (the fields stay editable for this ride)
  useEffect(() => {
    api.get("/cars")
      .then(res => {
        const list = res.data || [];
        setCars(list);
        const def = list.find(c => c.isDefault);
        if (def) {
          setCarChoice(def.id);
          setForm(prev => ({ ...prev, carMake: def.make, carModel: def.model, carYear: String(def.year), carColor: def.color, licensePlate: def.licensePlate }));
        }
      })
      .catch(() => setCars([]));
  }, []);

  const chooseCar = (value) => {
    setCarChoice(value);
    const car = cars?.find(c => c.id === value);
    if (!car) return; // "Enter a car manually" keeps whatever is typed
    setForm(prev => ({ ...prev, carMake: car.make, carModel: car.model, carYear: String(car.year), carColor: car.color, licensePlate: car.licensePlate }));
    setFieldErrors(prev => ({ ...prev, carMake: "", carModel: "", carYear: "", carColor: "", licensePlate: "" }));
  };

  const [fromCityInput, setFromCityInput] = useState("");
  const [toCityInput, setToCityInput] = useState("");

  const [fromSuggestions, setFromSuggestions] = useState([]);
  const [toSuggestions, setToSuggestions] = useState([]);

  const [error, setError] = useState("");
  const [fieldErrors, setFieldErrors] = useState({});
  const [submitting, setSubmitting] = useState(false);

  const handleChange = (e) => {
    setForm({
      ...form,
      [e.target.name]: e.target.value
    });
    setFieldErrors(prev => ({ ...prev, [e.target.name]: "" }));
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
    setError("");

    const errors = {
      city: !form.fromCityId || !form.toCityId
        ? "Please select both cities from the suggestions list."
        : form.fromCityId === form.toCityId ? "From and To cities must be different" : "",
      departureDate: departureError(form.departureDate, form.departureClock),
      availableSeats: seatsError(form.availableSeats),
      ...rideDetailsErrors(form),
      ...externalPassengersErrors(externalPassengers)
    };
    setFieldErrors(errors);

    if (firstError(errors)) {
      setError(firstError(errors));
      return;
    }

    // "Save this car to my profile" (only for a car entered by hand)
    const wantsToSaveCar = saveCar && carChoice === "manual";
    if (wantsToSaveCar && cars?.some(c => samePlate(c.licensePlate, form.licensePlate))) {
      setError("You already saved a car with this license plate. Pick it from the list instead.");
      return;
    }

    setSubmitting(true);

    try {
      await api.post("/Rides/create", {
        fromCityId: form.fromCityId,
        toCityId: form.toCityId,
        departureTime: new Date(`${form.departureDate}T${form.departureClock}`).toISOString(),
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

      if (wantsToSaveCar) {
        try {
          await api.post("/cars", { make: form.carMake, model: form.carModel, year: Number(form.carYear), color: form.carColor, licensePlate: form.licensePlate, isDefault: false });
        } catch (carErr) {
          // the ride is created either way; the car just isn't added to My cars
          console.error("SAVE CAR ERROR", carErr);
        }
      }

      navigate("/my-rides");
    } catch (err) {
      console.error(err.response?.data || err.message);
      setError(err.response?.data?.message || "Failed to create ride. Please try again.");
    } finally {
      setSubmitting(false);
    }
  };

  const cityDropdown = (suggestions, onSelect) => suggestions.length > 0 && (
    <div style={suggestionsBox}>
      {suggestions.map(city => (
        <div
          key={city.id}
          className="rf-suggestion"
          onClick={() => onSelect(city)}
          style={suggestionItem}
        >
          {city.name}
        </div>
      ))}
    </div>
  );

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>

        {/* PAGE INTRODUCTION */}

        <div style={intro}>
          <div>
            <div style={eyebrow}>MAKE ROOM FOR A SHARED JOURNEY</div>
            <h1 style={pageTitle}>Create a ride</h1>
            <p style={pageSubtitle}>Your route, your car, a little good company. Add the details below.</p>
          </div>
          <StatusBadge tone="accent">New ride</StatusBadge>
        </div>

        <div className="rf-search-layout" style={layout}>

          {/* FORM */}

          <form onSubmit={handleSubmit} style={formColumn} noValidate>

            <Card>
              <div style={cardHeading}>
                <h2 style={cardTitle}>Trip details</h2>
                <span style={stepLabel}>01 / THE JOURNEY</span>
              </div>

              <div className="rf-field-row" style={row}>
                <div style={cityField}>
                  <TextField
                    label="From city"
                    icon={CircleDot}
                    placeholder="Where are you leaving from?"
                    value={fromCityInput}
                    onChange={handleFromCityChange}
                    autoComplete="off"
                    required
                  />
                  {cityDropdown(fromSuggestions, selectFromCity)}
                </div>

                <div style={cityField}>
                  <TextField
                    label="To city"
                    icon={MapPin}
                    placeholder="Where are you going?"
                    value={toCityInput}
                    onChange={handleToCityChange}
                    autoComplete="off"
                    required
                    error={fieldErrors.city}
                  />
                  {cityDropdown(toSuggestions, selectToCity)}
                </div>
              </div>

              <div className="rf-field-row" style={row}>
                <TextField label="Departure date" type="date" name="departureDate" min={dateLimits.min} max={dateLimits.max} value={form.departureDate} onChange={handleChange} required error={fieldErrors.departureDate} />
                <TextField label="Departure time" type="time" name="departureClock" value={form.departureClock} onChange={handleChange} required />
              </div>

              <div className="rf-field-row" style={row}>
                <TextField label="Available seats" icon={Users} type="number" min="1" max={LIMITS.seatsMax} step="1" name="availableSeats" placeholder="1-8 seats" value={form.availableSeats} onChange={handleChange} required error={fieldErrors.availableSeats} />
                <TextField label="Price per seat" type="number" min="1" max={LIMITS.priceMax} step="1" name="pricePerSeat" placeholder="MKD, up to 5000" value={form.pricePerSeat} onChange={handleChange} required error={fieldErrors.pricePerSeat} />
              </div>

              <label style={notesField}>
                <span style={fieldLabel}>Notes · optional</span>
                <textarea
                  className="rf-textarea"
                  name="notes"
                  placeholder="Meeting point, luggage space, or anything your passengers should know…"
                  value={form.notes}
                  onChange={handleChange}
                  rows={3}
                  maxLength={LIMITS.notesMax}
                  style={textarea}
                />
                <span style={{ alignSelf: "flex-end", fontSize: "12px", color: "var(--rf-text-secondary)" }}>{form.notes.length}/{LIMITS.notesMax}</span>
              </label>
            </Card>

            <Card>
              <div style={cardHeading}>
                <h2 style={cardTitle}>Car details</h2>
                <span style={stepLabel}>02 / YOUR WHEELS</span>
              </div>

              {cars?.length > 0 ? (
                <TextField as="select" label="Car" value={carChoice} onChange={(e) => chooseCar(e.target.value)}>
                  {cars.map(c => (
                    <option key={c.id} value={c.id}>{carLabel(c)}{c.isDefault ? " (default)" : ""}</option>
                  ))}
                  <option value="manual">Enter a car manually</option>
                </TextField>
              ) : cars && (
                <p style={helperText}>Tip: save your cars in Profile → My cars to pick them here next time.</p>
              )}

              <div className="rf-field-row" style={row}>
                <TextField label="Car make" name="carMake" maxLength={LIMITS.carTextMax} placeholder="e.g. Volkswagen" value={form.carMake} onChange={handleChange} required error={fieldErrors.carMake} />
                <TextField label="Car model" name="carModel" maxLength={LIMITS.carTextMax} placeholder="e.g. Golf" value={form.carModel} onChange={handleChange} required error={fieldErrors.carModel} />
              </div>

              <div className="rf-field-row" style={row}>
                <TextField label="Car year" type="number" min={LIMITS.carYearMin} max={new Date().getFullYear() + 1} step="1" name="carYear" placeholder="YYYY" value={form.carYear} onChange={handleChange} required error={fieldErrors.carYear} />
                <TextField label="Car color" name="carColor" maxLength={LIMITS.carColorMax} placeholder="Enter color" value={form.carColor} onChange={handleChange} required error={fieldErrors.carColor} />
              </div>

              <TextField label="License plate" icon={CarFront} name="licensePlate" maxLength={LIMITS.plateMax} placeholder="e.g. SK 1234 AB" value={form.licensePlate} onChange={handleChange} required error={fieldErrors.licensePlate} />

              {carChoice === "manual" && cars && (
                <label style={saveCarRow}>
                  <input
                    type="checkbox"
                    checked={saveCar}
                    disabled={cars.length >= MAX_SAVED_CARS}
                    onChange={(e) => setSaveCar(e.target.checked)}
                    style={saveCarBox}
                  />
                  {cars.length >= MAX_SAVED_CARS
                    ? `Save this car to my profile (you already have the maximum of ${MAX_SAVED_CARS})`
                    : "Save this car to my profile"}
                </label>
              )}
            </Card>

            <Card>
              <div style={cardHeading}>
                <h2 style={cardTitle}>Passengers without accounts</h2>
                <span style={stepLabel}>03 / BRING YOUR PEOPLE</span>
              </div>

              <p style={helperText}>Already bringing someone along? Add their name so everyone knows who’s joining.</p>

              {externalPassengers.map((p, index) => (
                <div key={index} className="rf-field-row" style={{ ...row, alignItems: "flex-end" }}>
                  <TextField
                    label="First name"
                    placeholder="First name"
                    value={p.name}
                    onChange={(e) => updateExternalPassenger(index, "name", e.target.value)}
                    required
                    maxLength={LIMITS.nameMax}
                    error={fieldErrors[`${index}.name`]}
                  />
                  <TextField
                    label="Last name"
                    placeholder="Last name"
                    value={p.lastName}
                    onChange={(e) => updateExternalPassenger(index, "lastName", e.target.value)}
                    required
                    maxLength={LIMITS.nameMax}
                    error={fieldErrors[`${index}.lastName`]}
                  />
                  <button
                    type="button"
                    className="rf-link"
                    onClick={() => removeExternalPassenger(index)}
                    style={removeButton}
                  >
                    Remove
                  </button>
                </div>
              ))}

              <Button variant="secondary" icon={Plus} onClick={addExternalPassenger} disabled={externalPassengers.length >= LIMITS.externalPassengersMax} style={{ alignSelf: "flex-start" }}>
                Add passenger
              </Button>
            </Card>

            {error && <div role="alert" style={errorBox}>{error}</div>}

            <div style={submitRow}>
              <span style={mutedSmall}>Review your details before sharing your ride.</span>
              <Button type="submit" icon={ArrowRight} disabled={submitting}>
                {submitting ? "Creating…" : "Create ride"}
              </Button>
            </div>

          </form>

          {/* SIDE COLUMN */}

          <div style={sideColumn}>

            <RouteMap
              from={form.fromCityId ? fromCityInput : "Your start"}
              to={form.toCityId ? toCityInput : "Your destination"}
            />

            <div style={tipsCard}>
              <h2 style={cardTitle}>A good ride starts here</h2>
              <div style={tip}><MapPin size={18} strokeWidth={1.5} color="var(--rf-coral)" /> Be clear about your meeting point.</div>
              <div style={tip}><CarFront size={18} strokeWidth={1.5} color="var(--rf-coral)" /> Help passengers recognize your car.</div>
              <div style={tip}><MessageCircle size={18} strokeWidth={1.5} color="var(--rf-coral)" /> Keep everyone in the loop in group chat.</div>
            </div>

            <div style={note}>
              <ShieldCheck size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
              <span>You’re in control. Review seat requests and manage your passengers from Driver hub.</span>
            </div>

          </div>

        </div>

      </div>
    </div>
  );
};

export default CreateRide;


/* PAGE */

const background = {
  minHeight: "100%",
  background: "var(--rf-page)"
};

const page = {
  boxSizing: "border-box",
  maxWidth: "1440px",
  margin: "0 auto",
  padding: "40px 56px 72px",
  display: "flex",
  flexDirection: "column",
  gap: "28px",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const intro = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "flex-end",
  flexWrap: "wrap",
  gap: "16px"
};

const eyebrow = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1.8px",
  color: "var(--rf-text-accent)"
};

const pageTitle = {
  margin: "10px 0 0",
  fontFamily: "'Inter', var(--rf-font)",
  fontSize: "40px",
  fontWeight: 600,
  lineHeight: 1.1,
  color: "var(--rf-text)"
};

const pageSubtitle = {
  margin: "10px 0 0",
  fontSize: "16px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const layout = {
  display: "flex",
  alignItems: "flex-start",
  gap: "28px"
};


/* FORM */

const formColumn = {
  flex: 1,
  minWidth: 0,
  display: "flex",
  flexDirection: "column",
  gap: "24px"
};

const cardHeading = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "baseline",
  gap: "12px"
};

const cardTitle = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const stepLabel = {
  fontSize: "11px",
  letterSpacing: "1px",
  color: "var(--rf-text-secondary)",
  whiteSpace: "nowrap"
};

const row = {
  display: "flex",
  gap: "16px"
};

const cityField = {
  position: "relative",
  flex: 1,
  minWidth: 0,
  display: "flex"
};

const suggestionsBox = {
  position: "absolute",
  top: "calc(100% + 6px)",
  left: 0,
  right: 0,
  zIndex: 10,
  padding: "6px",
  background: "var(--rf-surface)",
  border: "1px solid var(--rf-border)",
  borderRadius: "12px",
  boxShadow: "0 12px 32px rgba(50, 37, 31, 0.14)"
};

const suggestionItem = {
  padding: "10px 12px",
  borderRadius: "8px",
  fontSize: "14px",
  cursor: "pointer"
};

const notesField = {
  display: "flex",
  flexDirection: "column",
  gap: "8px"
};

const fieldLabel = {
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text)"
};

const textarea = {
  boxSizing: "border-box",
  width: "100%",
  minHeight: "96px",
  padding: "12px 14px",
  resize: "vertical",
  background: "var(--rf-field)",
  border: "1px solid var(--rf-border)",
  borderRadius: "10px",
  outline: "none",
  fontFamily: "inherit",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const saveCarRow = {
  display: "flex",
  alignItems: "center",
  gap: "10px",
  fontSize: "14px",
  fontWeight: 700,
  color: "var(--rf-text)",
  cursor: "pointer"
};

const saveCarBox = {
  width: "17px",
  height: "17px",
  margin: 0,
  accentColor: "var(--rf-coral)",
  cursor: "pointer"
};

const helperText = {
  margin: 0,
  fontSize: "13px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const removeButton = {
  flexShrink: 0,
  height: "48px",
  padding: "0 12px",
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "14px",
  fontWeight: 700,
  color: "var(--rf-text)",
  cursor: "pointer"
};

const errorBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "13px",
  fontWeight: 700
};

const submitRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px"
};

const mutedSmall = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};


/* SIDE COLUMN */

const sideColumn = {
  width: "420px",
  flexShrink: 0,
  display: "flex",
  flexDirection: "column",
  gap: "20px"
};

const tipsCard = {
  display: "flex",
  flexDirection: "column",
  gap: "16px",
  padding: "28px",
  borderRadius: "18px",
  background: "var(--rf-accent-soft)"
};

const tip = {
  display: "flex",
  alignItems: "center",
  gap: "12px",
  fontSize: "14px"
};

const note = {
  display: "flex",
  gap: "12px",
  padding: "16px",
  borderRadius: "10px",
  background: "var(--rf-muted)",
  fontSize: "12px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

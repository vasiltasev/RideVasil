// The same input rules as the backend (RideVasil.Services/Helpers/InputRules.cs).
// Each check returns an error message, or "" when the value is fine.
// The backend checks again, so these only give quicker, friendlier feedback.

export const LIMITS = {
  nameMax: 50,
  emailMax: 254,
  passwordMin: 8,
  passwordMax: 100,
  phoneMax: 20,
  minAge: 14,
  maxAge: 100,
  seatsMax: 8,
  priceMax: 5000,
  departureMinMinutes: 15,
  departureMaxMonths: 6,
  carTextMax: 30,
  carColorMax: 20,
  carYearMin: 1980,
  plateMax: 12,
  notesMax: 500,
  externalPassengersMax: 7,
  messageMax: 1000,
  ratingCommentMax: 500
};

const NAME = /^\p{L}+(?:[ '-]\p{L}+)*$/u;
const EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
const PHONE = /^\+?[0-9 -]+$/;
const PLATE = /^[A-Z0-9]+(?:[ -][A-Z0-9]+)*$/;

const clean = (v) => (v ?? "").toString().trim().replace(/\s+/g, " ");

const pad = (n) => String(n).padStart(2, "0");
const toDateInput = (d) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;

export function nameError(value, label) {
  const v = clean(value);
  if (!v) return `${label} is required`;
  if (v.length < 2 || v.length > LIMITS.nameMax) return `${label} must be 2-${LIMITS.nameMax} characters`;
  if (!NAME.test(v)) return `${label} can only contain letters, spaces, - and '`;
  return "";
}

export function emailError(value) {
  const v = (value ?? "").trim();
  if (!v) return "Email is required";
  if (v.length > LIMITS.emailMax || !EMAIL.test(v)) return "Please enter a valid email address";
  return "";
}

export function passwordError(value, label = "Password") {
  const v = value ?? "";
  if (v.length < LIMITS.passwordMin || v.length > LIMITS.passwordMax || !/\p{L}/u.test(v) || !/\d/.test(v))
    return `${label} must be ${LIMITS.passwordMin}-${LIMITS.passwordMax} characters and include a letter and a number`;
  return "";
}

export function phoneError(value) {
  const v = clean(value);
  if (!v) return "Phone number is required";
  const digits = (v.match(/\d/g) || []).length;
  if (!PHONE.test(v) || digits < 8 || digits > 15) return "Please enter a valid phone number (8-15 digits, e.g. 070 123 456)";
  return "";
}

// "YYYY-MM-DD" bounds for the date-of-birth picker
export function birthDateLimits() {
  const today = new Date();
  const max = new Date(today.getFullYear() - LIMITS.minAge, today.getMonth(), today.getDate());
  const min = new Date(today.getFullYear() - LIMITS.maxAge, today.getMonth(), today.getDate());
  return { min: toDateInput(min), max: toDateInput(max) };
}

export function birthDateError(value) {
  if (!value) return "Date of birth is required";
  const { min, max } = birthDateLimits();
  if (value > toDateInput(new Date())) return "Date of birth can't be in the future";
  if (value > max) return `You must be at least ${LIMITS.minAge} years old to register`;
  if (value < min) return "Please enter a valid date of birth";
  return "";
}

// "YYYY-MM-DD" bounds for the departure date picker
export function departureDateLimits() {
  const today = new Date();
  const max = new Date(today);
  max.setMonth(max.getMonth() + LIMITS.departureMaxMonths);
  return { min: toDateInput(today), max: toDateInput(max) };
}

export function departureError(date, clock) {
  if (!date) return "Departure date is required";
  if (!clock) return "Departure time is required";
  const when = new Date(`${date}T${clock}`);
  if (Number.isNaN(when.getTime())) return "Please enter a valid departure date and time";
  if (when.getTime() < Date.now() + LIMITS.departureMinMinutes * 60000)
    return `Departure must be at least ${LIMITS.departureMinMinutes} minutes from now`;
  const latest = new Date();
  latest.setMonth(latest.getMonth() + LIMITS.departureMaxMonths);
  if (when > latest) return `Departure can be at most ${LIMITS.departureMaxMonths} months ahead`;
  return "";
}

const wholeNumber = (value) => {
  const s = (value ?? "").toString().trim();
  return /^\d+$/.test(s) ? Number(s) : NaN;
};

export function seatsError(value) {
  const n = wholeNumber(value);
  if (Number.isNaN(n) || n < 1 || n > LIMITS.seatsMax) return `Seats must be between 1 and ${LIMITS.seatsMax}`;
  return "";
}

export function freeSeatsError(value) {
  const n = wholeNumber(value);
  if (Number.isNaN(n) || n > LIMITS.seatsMax) return `Free seats must be between 0 and ${LIMITS.seatsMax}`;
  return "";
}

export function priceError(value) {
  const n = wholeNumber(value);
  if (Number.isNaN(n) || n < 1 || n > LIMITS.priceMax)
    return `Price per seat must be a whole number of denars between 1 and ${LIMITS.priceMax}`;
  return "";
}

export function carTextError(value, label, max = LIMITS.carTextMax) {
  const v = clean(value);
  if (!v) return `${label} is required`;
  if (v.length < 2 || v.length > max) return `${label} must be 2-${max} characters`;
  return "";
}

export function carYearError(value) {
  const n = wholeNumber(value);
  const max = new Date().getFullYear() + 1;
  if (Number.isNaN(n) || n < LIMITS.carYearMin || n > max) return `Car year must be between ${LIMITS.carYearMin} and ${max}`;
  return "";
}

export function plateError(value) {
  const v = clean(value).toUpperCase();
  if (!v) return "License plate is required";
  if (v.length < 4 || v.length > LIMITS.plateMax || !PLATE.test(v))
    return `License plate must be 4-${LIMITS.plateMax} letters and digits (spaces and - allowed), e.g. SK 1234 AB`;
  return "";
}

export function maxLengthError(value, max, label) {
  return (value ?? "").trim().length > max ? `${label} can be at most ${max} characters` : "";
}

// offline passengers: [{ name, lastName }] -> { "0.name": "...", ... } plus a count error
export function externalPassengersErrors(list) {
  const errors = {};
  if (list.length > LIMITS.externalPassengersMax) errors.count = `You can add at most ${LIMITS.externalPassengersMax} offline passengers`;
  list.forEach((p, i) => {
    const first = nameError(p.name, "First name");
    const last = nameError(p.lastName, "Last name");
    if (first) errors[`${i}.name`] = first;
    if (last) errors[`${i}.lastName`] = last;
  });
  return errors;
}

// a car's details (saved cars in Profile, and the car on a ride)
export function carErrors(f) {
  return {
    carMake: carTextError(f.carMake, "Car make"),
    carModel: carTextError(f.carModel, "Car model"),
    carYear: carYearError(f.carYear),
    licensePlate: plateError(f.licensePlate),
    carColor: carTextError(f.carColor, "Car color", LIMITS.carColorMax)
  };
}

export const MAX_SAVED_CARS = 5;

// "Volkswagen Golf · 2019 · SK 1234 AB"
export const carLabel = (c) => `${c.make} ${c.model} · ${c.year} · ${c.licensePlate}`;

// compares plates the way the backend stores them (capitals, single spaces)
export const samePlate = (a, b) => clean(a).toUpperCase() === clean(b).toUpperCase();

// the car + price + notes part, shared by "create ride" and the driver's "edit ride" form
export function rideDetailsErrors(f) {
  return {
    pricePerSeat: priceError(f.pricePerSeat),
    notes: maxLengthError(f.notes, LIMITS.notesMax, "Notes"),
    carMake: carTextError(f.carMake, "Car make"),
    carModel: carTextError(f.carModel, "Car model"),
    carYear: carYearError(f.carYear),
    licensePlate: plateError(f.licensePlate),
    carColor: carTextError(f.carColor, "Car color", LIMITS.carColorMax)
  };
}

export const firstError = (errors) => Object.values(errors).find(Boolean) || "";

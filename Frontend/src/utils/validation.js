import i18n from "../i18n";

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
  if (!v) return i18n.t("validation.required", { label });
  if (v.length < 2 || v.length > LIMITS.nameMax) return i18n.t("validation.length", { label, min: 2, max: LIMITS.nameMax });
  if (!NAME.test(v)) return i18n.t("validation.letters", { label });
  return "";
}

export function emailError(value) {
  const v = (value ?? "").trim();
  if (!v) return i18n.t("validation.emailIsRequired");
  if (v.length > LIMITS.emailMax || !EMAIL.test(v)) return i18n.t("validation.pleaseEnterAValidEmail");
  return "";
}

export function passwordError(value, label = i18n.t("common.password")) {
  const v = value ?? "";
  if (v.length < LIMITS.passwordMin || v.length > LIMITS.passwordMax || !/\p{L}/u.test(v) || !/\d/.test(v))
    return i18n.t("validation.password", { label, min: LIMITS.passwordMin, max: LIMITS.passwordMax });
  return "";
}

export function phoneError(value) {
  const v = clean(value);
  if (!v) return i18n.t("validation.phoneNumberIsRequired");
  const digits = (v.match(/\d/g) || []).length;
  if (!PHONE.test(v) || digits < 8 || digits > 15) return i18n.t("validation.pleaseEnterAValidPhone");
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
  if (!value) return i18n.t("validation.dateOfBirthIsRequired");
  const { min, max } = birthDateLimits();
  if (value > toDateInput(new Date())) return i18n.t("validation.dateOfBirthCantBe");
  if (value > max) return i18n.t("validation.minAge", { age: LIMITS.minAge });
  if (value < min) return i18n.t("validation.pleaseEnterAValidDate");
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
  if (!date) return i18n.t("validation.departureDateIsRequired");
  if (!clock) return i18n.t("validation.departureTimeIsRequired");
  const when = new Date(`${date}T${clock}`);
  if (Number.isNaN(when.getTime())) return i18n.t("validation.pleaseEnterAValidDeparture");
  if (when.getTime() < Date.now() + LIMITS.departureMinMinutes * 60000)
    return i18n.t("validation.departureSoon", { minutes: LIMITS.departureMinMinutes });
  const latest = new Date();
  latest.setMonth(latest.getMonth() + LIMITS.departureMaxMonths);
  if (when > latest) return i18n.t("validation.departureFar", { months: LIMITS.departureMaxMonths });
  return "";
}

const wholeNumber = (value) => {
  const s = (value ?? "").toString().trim();
  return /^\d+$/.test(s) ? Number(s) : NaN;
};

export function seatsError(value) {
  const n = wholeNumber(value);
  if (Number.isNaN(n) || n < 1 || n > LIMITS.seatsMax) return i18n.t("validation.seats", { max: LIMITS.seatsMax });
  return "";
}

export function freeSeatsError(value) {
  const n = wholeNumber(value);
  if (Number.isNaN(n) || n > LIMITS.seatsMax) return i18n.t("validation.freeSeats", { max: LIMITS.seatsMax });
  return "";
}

export function priceError(value) {
  const n = wholeNumber(value);
  if (Number.isNaN(n) || n < 1 || n > LIMITS.priceMax)
    return i18n.t("validation.price", { max: LIMITS.priceMax });
  return "";
}

export function carTextError(value, label, max = LIMITS.carTextMax) {
  const v = clean(value);
  if (!v) return i18n.t("validation.required", { label });
  if (v.length < 2 || v.length > max) return i18n.t("validation.length", { label, min: 2, max });
  return "";
}

export function carYearError(value) {
  const n = wholeNumber(value);
  const max = new Date().getFullYear() + 1;
  if (Number.isNaN(n) || n < LIMITS.carYearMin || n > max) return i18n.t("validation.carYear", { min: LIMITS.carYearMin, max });
  return "";
}

export function plateError(value) {
  const v = clean(value).toUpperCase();
  if (!v) return i18n.t("validation.licensePlateIsRequired");
  if (v.length < 4 || v.length > LIMITS.plateMax || !PLATE.test(v))
    return i18n.t("validation.plate", { max: LIMITS.plateMax });
  return "";
}

export function maxLengthError(value, max, label) {
  return (value ?? "").trim().length > max ? i18n.t("validation.maxLength", { label, max }) : "";
}

// offline passengers: [{ name, lastName }] -> { "0.name": "...", ... } plus a count error
export function externalPassengersErrors(list) {
  const errors = {};
  if (list.length > LIMITS.externalPassengersMax) errors.count = i18n.t("validation.offlinePassengers", { max: LIMITS.externalPassengersMax });
  list.forEach((p, i) => {
    const first = nameError(p.name, i18n.t("common.firstName"));
    const last = nameError(p.lastName, i18n.t("common.lastName"));
    if (first) errors[`${i}.name`] = first;
    if (last) errors[`${i}.lastName`] = last;
  });
  return errors;
}

// a car's details (saved cars in Profile, and the car on a ride)
export function carErrors(f) {
  return {
    carMake: carTextError(f.carMake, i18n.t("common.carMake")),
    carModel: carTextError(f.carModel, i18n.t("common.carModel")),
    carYear: carYearError(f.carYear),
    licensePlate: plateError(f.licensePlate),
    carColor: carTextError(f.carColor, i18n.t("common.carColor"), LIMITS.carColorMax)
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
    notes: maxLengthError(f.notes, LIMITS.notesMax, i18n.t("validation.notes")),
    carMake: carTextError(f.carMake, i18n.t("common.carMake")),
    carModel: carTextError(f.carModel, i18n.t("common.carModel")),
    carYear: carYearError(f.carYear),
    licensePlate: plateError(f.licensePlate),
    carColor: carTextError(f.carColor, i18n.t("common.carColor"), LIMITS.carColorMax)
  };
}

export const firstError = (errors) => Object.values(errors).find(Boolean) || "";

import { describe, expect, it } from "vitest";
import {
  birthDateError, carLabel, departureError, emailError, externalPassengersErrors, firstError,
  nameError, passwordError, phoneError, plateError, priceError, samePlate, seatsError
} from "./validation";

// The form checks that mirror the backend's InputRules.cs. They run before anything is sent,
// so the user sees the same message the server would give, just sooner.

const pad = (n) => String(n).padStart(2, "0");
const dateInput = (d) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const yearsAgo = (years, days = 0) => {
  const d = new Date();
  d.setFullYear(d.getFullYear() - years);
  d.setDate(d.getDate() + days);
  return dateInput(d);
};

describe("names", () => {
  it("accepts letters from any alphabet, spaces, - and '", () => {
    expect(nameError("Ana", "First name")).toBe("");
    expect(nameError("Марија", "First name")).toBe("");
    expect(nameError("Anne-Marie O'Neil", "First name")).toBe("");
  });

  it("explains what is wrong", () => {
    expect(nameError("   ", "First name")).toBe("First name is required");
    expect(nameError("A", "First name")).toBe("First name must be 2-50 characters");
    expect(nameError("Ana3", "Last name")).toBe("Last name can only contain letters, spaces, - and '");
  });
});

describe("email, password and phone", () => {
  it("checks the email shape", () => {
    expect(emailError(" ana@example.com ")).toBe("");
    expect(emailError("")).toBe("Email is required");
    expect(emailError("ana@example")).toBe("Please enter a valid email address");
  });

  it("needs 8+ characters with a letter and a number", () => {
    expect(passwordError("Secret123")).toBe("");
    for (const weak of ["Secret", "12345678", "short1"])
      expect(passwordError(weak)).toBe("Password must be 8-100 characters and include a letter and a number");
  });

  it("accepts phone numbers with 8 to 15 digits", () => {
    expect(phoneError("070 123 456")).toBe("");
    expect(phoneError("+389 70 123 456")).toBe("");
    expect(phoneError("070 12")).toMatch(/valid phone number/);
    expect(phoneError("070-ABC-456")).toMatch(/valid phone number/);
  });
});

describe("date of birth", () => {
  it("needs the user to be at least 14", () => {
    expect(birthDateError(yearsAgo(14, -1))).toBe("");
    expect(birthDateError(yearsAgo(14, 1))).toBe("You must be at least 14 years old to register");
  });

  it("refuses future and impossible dates", () => {
    expect(birthDateError(yearsAgo(0, 1))).toBe("Date of birth can't be in the future");
    expect(birthDateError(yearsAgo(101))).toBe("Please enter a valid date of birth");
    expect(birthDateError("")).toBe("Date of birth is required");
  });
});

describe("rides", () => {
  it("needs a departure at least 15 minutes ahead and at most 6 months", () => {
    const at = (minutes) => {
      const d = new Date(Date.now() + minutes * 60000);
      return [dateInput(d), `${pad(d.getHours())}:${pad(d.getMinutes())}`];
    };
    expect(departureError(...at(60))).toBe("");
    expect(departureError(...at(5))).toBe("Departure must be at least 15 minutes from now");
    expect(departureError(...at(60 * 24 * 200))).toBe("Departure can be at most 6 months ahead");
    expect(departureError("", "10:00")).toBe("Departure date is required");
  });

  it("checks seats and whole-denar prices", () => {
    expect(seatsError("3")).toBe("");
    expect(seatsError("0")).toBe("Seats must be between 1 and 8");
    expect(seatsError("2.5")).toBe("Seats must be between 1 and 8");
    expect(priceError("450")).toBe("");
    expect(priceError("450.50")).toMatch(/whole number of denars/);
    expect(priceError("5001")).toMatch(/between 1 and 5000/);
  });

  it("cleans license plates the way the backend stores them", () => {
    expect(plateError("sk 1234 ab")).toBe("");
    expect(plateError("SK")).toMatch(/4-12 letters and digits/);
    expect(samePlate(" sk  1234 ab", "SK 1234 AB")).toBe(true);
    expect(carLabel({ make: "Volkswagen", model: "Golf", year: 2019, licensePlate: "SK 1234 AB" }))
      .toBe("Volkswagen Golf · 2019 · SK 1234 AB");
  });

  it("checks each offline passenger and their number", () => {
    const errors = externalPassengersErrors([{ name: "Dimitar", lastName: "" }]);
    expect(errors["0.lastName"]).toBe("Last name is required");
    expect(errors["0.name"]).toBeUndefined();

    const tooMany = externalPassengersErrors(Array(8).fill({ name: "Ana", lastName: "Petrova" }));
    expect(tooMany.count).toBe("You can add at most 7 offline passengers");
  });

  it("firstError picks the first real message", () => {
    expect(firstError({ a: "", b: "Car make is required", c: "x" })).toBe("Car make is required");
    expect(firstError({ a: "" })).toBe("");
  });
});

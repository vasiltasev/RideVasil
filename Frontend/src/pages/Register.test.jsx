import { screen } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { describe, expect, it } from "vitest";
import { API, apiError, server } from "../test/server";
import { renderPage } from "../test/utils";
import Register from "./Register";

describe("Register", () => {
  async function fillIn(user, overrides = {}) {
    const values = {
      "First name": "Ana", "Last name": "Petrova", "Email address": "ana@example.com",
      "Password": "Secret123", "Phone number": "070 123 456", ...overrides
    };
    for (const [label, value] of Object.entries(values))
      if (value) await user.type(screen.getByLabelText(label), value);
    await user.selectOptions(screen.getByLabelText("Gender"), "Female");
    await user.type(screen.getByLabelText("Date of birth"), "1995-05-20");
  }

  const submit = (user) => user.click(screen.getByRole("button", { name: /create account/i }));

  it("checks every field before sending anything", async () => {
    let called = false;
    server.use(http.post(`${API}/users/register`, () => { called = true; return HttpResponse.json({}); }));
    const { user } = renderPage(<Register />, { route: "/register", path: "/register" });

    await submit(user);

    expect(screen.getByRole("alert")).toHaveTextContent("Please fix the highlighted fields.");
    expect(screen.getByText("First name is required")).toBeInTheDocument();
    expect(screen.getByText("Email is required")).toBeInTheDocument();
    expect(screen.getByText("Please choose a gender")).toBeInTheDocument();
    expect(screen.getByText("Date of birth is required")).toBeInTheDocument();
    expect(called).toBe(false);
  });

  it("shows the exact rule a weak password breaks", async () => {
    const { user } = renderPage(<Register />, { route: "/register", path: "/register" });

    await fillIn(user, { Password: "password" });
    await submit(user);

    expect(screen.getByText("Password must be 8-100 characters and include a letter and a number")).toBeInTheDocument();
  });

  it("sends gender as the number the backend expects and goes to login", async () => {
    let sent;
    server.use(http.post(`${API}/users/register`, async ({ request }) => {
      sent = await request.json();
      return HttpResponse.json({ id: "u1" });
    }));
    const { user } = renderPage(<Register />, { route: "/register", path: "/register" });

    await fillIn(user);
    await submit(user);

    const location = await screen.findByText("/login");
    // Gender enum: 0 = Male, 1 = Female (RideVasil.Domain/Enums/Gender.cs)
    expect(sent).toMatchObject({ name: "Ana", email: "ana@example.com", gender: 1, dateOfBirth: "1995-05-20" });
    expect(JSON.parse(location.dataset.state)).toEqual({ registered: true, email: "ana@example.com" });
  });

  it("shows the server's reason, e.g. an email that is taken", async () => {
    server.use(http.post(`${API}/users/register`, () => apiError(400, "User already exists")));
    const { user } = renderPage(<Register />, { route: "/register", path: "/register" });

    await fillIn(user);
    await submit(user);

    expect(await screen.findByRole("alert")).toHaveTextContent("User already exists");
    expect(screen.getByTestId("location")).toHaveTextContent("/register");
  });
});

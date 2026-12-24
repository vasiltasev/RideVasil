import { screen, waitFor } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { describe, expect, it } from "vitest";
import { API, apiError, DEMO_ON, server } from "../test/server";
import { renderPage } from "../test/utils";
import Login from "./Login";

// The login page with the real axios client; only the backend's answers are faked.
describe("Login", () => {
  async function logInAs(user, email = "ana@example.com", password = "Secret123") {
    await user.type(screen.getByLabelText("Email address"), email);
    await user.type(screen.getByLabelText("Password"), password);
    await user.click(screen.getByRole("button", { name: /log in/i }));
  }

  it("saves both tokens and opens the app", async () => {
    let sent;
    server.use(http.post(`${API}/users/login`, async ({ request }) => {
      sent = await request.json();
      return HttpResponse.json({ token: "jwt-1", refreshToken: "refresh-1", role: "User" });
    }));
    const { user } = renderPage(<Login />, { route: "/login", path: "/login" });

    await logInAs(user);

    expect(await screen.findByTestId("location")).toHaveTextContent(/^\/$/);
    expect(sent).toEqual({ email: "ana@example.com", password: "Secret123" });
    expect(localStorage.getItem("token")).toBe("jwt-1");
    expect(localStorage.getItem("refreshToken")).toBe("refresh-1");
  });

  it("opens the admin area for the admin account", async () => {
    server.use(http.post(`${API}/users/login`, () => HttpResponse.json({ token: "jwt", refreshToken: "r", role: "Admin" })));
    const { user } = renderPage(<Login />, { route: "/login", path: "/login" });

    await logInAs(user);

    expect(await screen.findByText("/admin")).toBeInTheDocument();
  });

  it.each([
    [401, "Invalid credentials", "Invalid email or password."],
    [403, "This account is suspended until 14 Nov 2026, 13:00. Please contact Ride Fixer support if you have questions.",
      "This account is suspended until 14 Nov 2026, 13:00. Please contact Ride Fixer support if you have questions."],
    [429, "Too many login attempts. Please wait a minute and try again.", "Too many login attempts. Please wait a minute and try again."],
    [500, "Unexpected error", "Login failed. Please try again."]
  ])("shows the right message for a %i", async (status, serverMessage, shown) => {
    server.use(http.post(`${API}/users/login`, () => apiError(status, serverMessage)));
    const { user } = renderPage(<Login />, { route: "/login", path: "/login" });

    await logInAs(user);

    expect(await screen.findByRole("alert")).toHaveTextContent(shown);
    expect(localStorage.getItem("token")).toBeNull();
    expect(screen.getByTestId("location")).toHaveTextContent("/login");    // stays on the page
  });

  it("can show the password while typing", async () => {
    const { user } = renderPage(<Login />, { route: "/login", path: "/login" });
    const password = screen.getByLabelText("Password");
    expect(password).toHaveAttribute("type", "password");

    await user.click(screen.getByRole("button", { name: "Show password" }));

    expect(password).toHaveAttribute("type", "text");
  });

  it("greets a user who just registered with where the confirmation email went", () => {
    renderPage(<Login />, { route: { pathname: "/login", state: { registered: true, email: "ana@example.com" } }, path: "/login" });

    expect(screen.getByRole("status")).toHaveTextContent("We sent a confirmation link to ana@example.com");
  });
});

describe("the demo on the login page", () => {
  const open = () => renderPage(<Login />, { route: "/login", path: "/login" });

  it("logs in as the chosen account without a password and says which routes have rides", async () => {
    let sent;
    server.use(DEMO_ON, http.post(`${API}/demo/login`, async ({ request }) => {
      sent = await request.json();
      return HttpResponse.json({ token: "jwt-demo", refreshToken: "refresh-demo", role: "User" });
    }));
    const { user } = open();

    await user.click(await screen.findByRole("button", { name: "Continue as Marko" }));

    expect(await screen.findByTestId("location")).toHaveTextContent(/^\/$/);
    expect(sent).toEqual({ account: "marko" });
    expect(localStorage.getItem("token")).toBe("jwt-demo");
    expect(localStorage.getItem("refreshToken")).toBe("refresh-demo");
  });

  it("names the cities with rides", async () => {
    server.use(DEMO_ON);
    open();

    expect(await screen.findByText(/rides every day between Skopje and Ohrid or Bitola/)).toBeInTheDocument();
  });

  it("shows why a demo login failed and lets the visitor try again", async () => {
    server.use(DEMO_ON, http.post(`${API}/demo/login`, () => apiError(429, "Too many requests. Please wait a minute and try again.")));
    const { user } = open();

    await user.click(await screen.findByRole("button", { name: "Continue as Ana" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Too many requests.");
    expect(screen.getByRole("button", { name: "Continue as Ana" })).toBeEnabled();
  });

  it("explains the wait while the server wakes up", { timeout: 10000 }, async () => {
    let answer;
    const serverAwake = new Promise(resolve => { answer = resolve; });
    server.use(http.get(`${API}/demo`, async () => {
      await serverAwake;
      return HttpResponse.json({ enabled: false, accounts: [], routes: [] });
    }));
    open();

    expect(await screen.findByText(/The server is waking up/, {}, { timeout: 4000 })).toBeInTheDocument();
    answer();
    await waitFor(() => expect(screen.queryByText(/The server is waking up/)).not.toBeInTheDocument());
    expect(screen.queryByRole("button", { name: /continue as/i })).not.toBeInTheDocument();   // the demo is off
  });

  it("keeps telling the visitor to refresh when the server doesn't answer", async () => {
    server.use(http.get(`${API}/demo`, () => apiError(503, "Unavailable")));
    open();

    expect(await screen.findByText(/refresh the page after 30 seconds/)).toBeInTheDocument();
  });
});

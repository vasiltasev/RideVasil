import { http, HttpResponse } from "msw/http";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { API, apiError, server } from "../test/server";
import { fakeToken } from "../test/utils";
import api, { getFreshAccessToken } from "./axios";

// api/axios.js is the single HTTP client every page uses. It:
//  - adds the login token to every request
//  - on a 401 quietly gets a new token with the refresh token and repeats the request once
//  - lets requests failing at the same moment share ONE refresh call
//  - sends the user to /login only when the session really can't be renewed

// jsdom can't navigate, so window.location is replaced with a plain object we can read
let location;
beforeEach(() => {
  location = { href: "http://localhost/" };
  vi.stubGlobal("location", location);
  Object.defineProperty(window, "location", { value: location, configurable: true, writable: true });
});
afterEach(() => vi.restoreAllMocks());

// a protected endpoint that only accepts one specific token
function protectedEndpoint(validToken) {
  const seen = [];
  server.use(http.get(`${API}/rides/my`, ({ request }) => {
    const auth = request.headers.get("Authorization");
    seen.push(auth);
    return auth === `Bearer ${validToken}` ? HttpResponse.json([{ id: "r1" }]) : apiError(401, "Unauthorized");
  }));
  return seen;
}

describe("the login token", () => {
  it("is sent with every request", async () => {
    localStorage.setItem("token", "abc");
    const seen = protectedEndpoint("abc");

    const res = await api.get("/rides/my");

    expect(res.data).toEqual([{ id: "r1" }]);
    expect(seen).toEqual(["Bearer abc"]);
  });

  it("is left out when the user isn't logged in", async () => {
    const seen = protectedEndpoint("abc");

    await expect(api.get("/rides/my")).rejects.toMatchObject({ response: { status: 401 } });
    expect(seen[0]).toBeNull();
  });
});

describe("an expired login", () => {
  it("is renewed quietly and the request repeated", async () => {
    localStorage.setItem("token", "old");
    localStorage.setItem("refreshToken", "refresh-1");
    const seen = protectedEndpoint("new");
    server.use(http.post(`${API}/users/refresh`, async ({ request }) => {
      const body = await request.json();
      return body.refreshToken === "refresh-1"
        ? HttpResponse.json({ token: "new", refreshToken: "refresh-2" })
        : apiError(401, "Invalid refresh token");
    }));

    const res = await api.get("/rides/my");

    expect(res.data).toEqual([{ id: "r1" }]);
    expect(seen).toEqual(["Bearer old", "Bearer new"]);
    expect(localStorage.getItem("token")).toBe("new");
    expect(localStorage.getItem("refreshToken")).toBe("refresh-2");
    expect(location.href).toBe("http://localhost/");     // no redirect
  });

  it("shares one refresh between requests that fail at the same moment", async () => {
    localStorage.setItem("token", "old");
    localStorage.setItem("refreshToken", "refresh-1");
    protectedEndpoint("new");
    let refreshCalls = 0;
    server.use(http.post(`${API}/users/refresh`, () => {
      refreshCalls++;
      return HttpResponse.json({ token: "new", refreshToken: "refresh-2" });
    }));

    const results = await Promise.all([api.get("/rides/my"), api.get("/rides/my"), api.get("/rides/my")]);

    expect(results.every(r => r.status === 200)).toBe(true);
    // a refresh token works only once on the server, so three refreshes would log the user out
    expect(refreshCalls).toBe(1);
  });

  it("sends the user to the login page when the refresh token is no longer valid", async () => {
    localStorage.setItem("token", "old");
    localStorage.setItem("refreshToken", "used-up");
    protectedEndpoint("new");
    server.use(http.post(`${API}/users/refresh`, () => apiError(401, "Invalid refresh token")));

    await expect(api.get("/rides/my")).rejects.toMatchObject({ response: { status: 401 } });

    expect(localStorage.getItem("token")).toBeNull();
    expect(localStorage.getItem("refreshToken")).toBeNull();
    expect(location.href).toBe("/login");
  });

  it("keeps the session when the backend is just unreachable", async () => {
    localStorage.setItem("token", "old");
    localStorage.setItem("refreshToken", "refresh-1");
    protectedEndpoint("new");
    server.use(http.post(`${API}/users/refresh`, () => HttpResponse.error()));

    await expect(api.get("/rides/my")).rejects.toBeTruthy();

    // a short outage must not log the user out
    expect(localStorage.getItem("token")).toBe("old");
    expect(localStorage.getItem("refreshToken")).toBe("refresh-1");
    expect(location.href).toBe("http://localhost/");
  });

  it("uses the tokens another tab just got when both tabs refresh at once", async () => {
    localStorage.setItem("token", "old");
    localStorage.setItem("refreshToken", "refresh-1");
    protectedEndpoint("from-other-tab");
    server.use(http.post(`${API}/users/refresh`, () => {
      // the other tab used refresh-1 a moment earlier and saved its new tokens
      localStorage.setItem("token", "from-other-tab");
      localStorage.setItem("refreshToken", "refresh-2");
      return apiError(401, "Invalid refresh token");
    }));

    const res = await api.get("/rides/my");

    expect(res.status).toBe(200);
    expect(localStorage.getItem("token")).toBe("from-other-tab");
  });
});

describe("login errors", () => {
  it("are shown on the login page instead of reloading it", async () => {
    let refreshCalls = 0;
    server.use(
      http.post(`${API}/users/login`, () => apiError(401, "Invalid credentials")),
      http.post(`${API}/users/refresh`, () => { refreshCalls++; return HttpResponse.json({}); })
    );

    await expect(api.post("/users/login", { email: "a@b.c", password: "x" })).rejects.toMatchObject({ response: { status: 401 } });

    expect(refreshCalls).toBe(0);
    expect(location.href).toBe("http://localhost/");
  });

  it("other errors pass straight through to the page", async () => {
    localStorage.setItem("token", "abc");
    server.use(http.post(`${API}/riderequests/request`, () => apiError(400, "Ride already requested")));

    await expect(api.post("/riderequests/request", { rideId: "r1" }))
      .rejects.toMatchObject({ response: { status: 400, data: { message: "Ride already requested" } } });
  });
});

describe("getFreshAccessToken (used by the live connection)", () => {
  it("returns the current token while it is still valid", async () => {
    const token = fakeToken({ minutes: 30 });
    localStorage.setItem("token", token);

    expect(await getFreshAccessToken()).toBe(token);
  });

  it("refreshes a token that expires within 30 seconds", async () => {
    localStorage.setItem("token", fakeToken({ minutes: 0 }));
    localStorage.setItem("refreshToken", "refresh-1");
    server.use(http.post(`${API}/users/refresh`, () => HttpResponse.json({ token: "fresh", refreshToken: "refresh-2" })));

    expect(await getFreshAccessToken()).toBe("fresh");
  });
});

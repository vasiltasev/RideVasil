import { http, HttpResponse } from "msw/http";
import { describe, expect, it, vi } from "vitest";
import { API, server } from "../test/server";
import { fakeToken } from "../test/utils";
import { getRole, isAdmin, isAuthenticated, logout } from "./auth";

// the live connection is replaced: logout should stop it, without a real SignalR connection
vi.mock("../realtime/rideHub", () => ({ stopRideHub: vi.fn(), onRideHub: vi.fn(() => () => {}) }));
vi.mock("../realtime/unreadChats", () => ({ resetUnreadChats: vi.fn() }));
const { stopRideHub } = await import("../realtime/rideHub");
const { resetUnreadChats } = await import("../realtime/unreadChats");

describe("who is logged in", () => {
  it("is nobody without a token", () => {
    expect(isAuthenticated()).toBe(false);
    expect(getRole()).toBeNull();
    expect(isAdmin()).toBe(false);
  });

  it("reads the role .NET writes into the token", () => {
    localStorage.setItem("token", fakeToken({ role: "Admin" }));
    expect(isAuthenticated()).toBe(true);
    expect(getRole()).toBe("Admin");
    expect(isAdmin()).toBe(true);

    localStorage.setItem("token", fakeToken({ role: "User" }));
    expect(isAdmin()).toBe(false);
  });

  it("treats an unreadable token as no role", () => {
    localStorage.setItem("token", "not-a-jwt");
    expect(getRole()).toBeNull();
  });
});

describe("logout", () => {
  it("forgets the tokens, closes the live connection and revokes the refresh token", async () => {
    localStorage.setItem("token", fakeToken());
    localStorage.setItem("refreshToken", "refresh-1");
    const revoked = new Promise(resolve =>
      server.use(http.post(`${API}/users/logout`, async ({ request }) => {
        resolve((await request.json()).refreshToken);
        return new HttpResponse(null, { status: 204 });
      })));

    logout();

    expect(localStorage.getItem("token")).toBeNull();
    expect(localStorage.getItem("refreshToken")).toBeNull();
    expect(stopRideHub).toHaveBeenCalled();
    expect(resetUnreadChats).toHaveBeenCalled();
    expect(await revoked).toBe("refresh-1");
  });
});

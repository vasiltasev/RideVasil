import api, { clearTokens } from "./axios";
import { stopRideHub } from "../realtime/rideHub";
import { resetUnreadChats } from "../realtime/unreadChats";

export function isAuthenticated() {
  return !!localStorage.getItem("token");
}

// .NET writes the role under this long claim name
const ROLE_CLAIM = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

// "User", "Admin", or null when signed out. Read from the login token; the backend checks
// the real role on every request, so this only decides which part of the app to show.
export function getRole() {
  const token = localStorage.getItem("token");
  if (!token) return null;

  try {
    const payload = JSON.parse(atob(token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/")));
    return payload[ROLE_CLAIM] || payload.role || "User";
  } catch {
    return null;
  }
}

export function isAdmin() {
  return getRole() === "Admin";
}

// Log out on this device: close the live connection, forget local state, and revoke the
// refresh token on the server so it can't be used again. The caller navigates to /login.
export function logout() {
  const refreshToken = localStorage.getItem("refreshToken");

  stopRideHub();
  resetUnreadChats();
  clearTokens();

  if (refreshToken) {
    api.post("/users/logout", { refreshToken }).catch(err => console.error("LOGOUT ERROR", err));
  }
}

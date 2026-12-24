import axios from "axios";
import { API_URL } from "../config";
import i18n from "../i18n";


const api = axios.create({
  baseURL: API_URL
});

// separate client for the refresh call itself, so a failed refresh can't trigger another refresh
const authClient = axios.create({
  baseURL: API_URL
});

// the backend answers with errors and notifications in the chosen language
const sendLanguage = (config) => {
  config.headers["Accept-Language"] = i18n.language;
  return config;
};

api.interceptors.request.use(sendLanguage);
authClient.interceptors.request.use(sendLanguage);

// Attach JWT automatically
api.interceptors.request.use((config) => {
  const token = localStorage.getItem("token");

  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
});

// login / refresh / logout never try to refresh the token themselves
const isAuthRequest = (url = "") => /\/users\/(login|refresh|logout)/i.test(url);

export function clearTokens() {
  localStorage.removeItem("token");
  localStorage.removeItem("refreshToken");
}

let refreshPromise = null;

// Gets a new login token using the refresh token and returns it (null if the refresh token is
// invalid or expired). Requests failing at the same time share one refresh call.
// Throws on network errors, so a short backend outage doesn't log the user out.
export function refreshAccessToken() {
  if (!refreshPromise) {
    refreshPromise = doRefresh().finally(() => {
      refreshPromise = null;
    });
  }

  return refreshPromise;
}

async function doRefresh() {
  const refreshToken = localStorage.getItem("refreshToken");
  if (!refreshToken) return null;

  try {
    const res = await authClient.post("/users/refresh", { refreshToken });

    localStorage.setItem("token", res.data.token);
    localStorage.setItem("refreshToken", res.data.refreshToken);

    return res.data.token;
  } catch (err) {
    if (err.response?.status !== 401) throw err;

    // another tab may have used the same refresh token a moment earlier: use its new tokens
    const latest = localStorage.getItem("refreshToken");
    if (latest && latest !== refreshToken) return localStorage.getItem("token");

    return null;
  }
}

// true if the JWT is missing, unreadable or expires within the next 30 seconds
function expiresSoon(token) {
  try {
    const payload = JSON.parse(atob(token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/")));
    return payload.exp * 1000 < Date.now() + 30000;
  } catch {
    return true;
  }
}

// A login token that is still valid, refreshing it first if needed (used by the SignalR connection).
export async function getFreshAccessToken() {
  const token = localStorage.getItem("token");
  if (token && !expiresSoon(token)) return token;

  try {
    return (await refreshAccessToken()) || token || "";
  } catch {
    return token || "";
  }
}

// Expired login: refresh it quietly and repeat the request once; if that's not possible, go to login
api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const original = error.config;

    // A failed login is also a 401; let the login page show the error instead of reloading
    if (error.response?.status !== 401 || !original || isAuthRequest(original.url)) {
      return Promise.reject(error);
    }

    if (!original._retried) {
      original._retried = true;

      let newToken;
      try {
        newToken = await refreshAccessToken();
      } catch {
        // backend unreachable: keep the session, just fail this request
        return Promise.reject(error);
      }

      if (newToken) {
        original.headers.Authorization = `Bearer ${newToken}`;
        return api(original);
      }
    }

    clearTokens();
    window.location.href = "/login";

    return Promise.reject(error);
  }
);

export default api;

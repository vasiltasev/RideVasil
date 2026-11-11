import { render } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";

const ROLE_CLAIM = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

// A JWT shaped like the backend's (only the middle part matters to the frontend; the signature
// is never checked in the browser). minutes = how long until it expires.
export function fakeToken({ role = "User", minutes = 60 } = {}) {
  const encode = (obj) => btoa(JSON.stringify(obj)).replace(/=+$/, "").replace(/\+/g, "-").replace(/\//g, "_");
  const payload = { [ROLE_CLAIM]: role, exp: Math.floor(Date.now() / 1000) + minutes * 60 };
  return `${encode({ alg: "HS256", typ: "JWT" })}.${encode(payload)}.signature`;
}

export function logIn(role = "User") {
  localStorage.setItem("token", fakeToken({ role }));
  localStorage.setItem("refreshToken", "refresh-1");
}

// shows where the app navigated to, so tests can check it (e.g. "/login")
function LocationProbe() {
  const location = useLocation();
  return (
    <div data-testid="location" data-state={JSON.stringify(location.state ?? null)}>
      {location.pathname}{location.search}
    </div>
  );
}

// Renders a page inside a router, at a starting address. Other addresses render nothing,
// and the probe shows the current address.
export function renderPage(element, { route = "/", path = "/" } = {}) {
  const user = userEvent.setup();
  const result = render(
    <MemoryRouter initialEntries={[route]}>
      <Routes>
        <Route path={path} element={element} />
        <Route path="*" element={null} />
      </Routes>
      <LocationProbe />
    </MemoryRouter>
  );
  return { user, ...result };
}

import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterAll, afterEach, beforeAll, vi } from "vitest";
import i18n from "../i18n";
import { server } from "./server";

// No real live (SignalR) connection in tests. onRideHub records which events a component
// listens to, so a test can fire one by hand (see NotificationBell.test.jsx).
vi.mock("../realtime/rideHub", () => ({
  onRideHub: vi.fn(() => () => {}),
  useRideHubConnected: () => false,
  isRideHubConnected: () => false,
  startRideHub: vi.fn(),
  stopRideHub: vi.fn()
}));

// Runs before every test file.
// - jest-dom adds readable checks like expect(button).toBeDisabled()
// - the fake backend starts once; any request a test didn't plan for fails loudly ("error")

beforeAll(() => server.listen({ onUnhandledRequest: "error" }));

afterEach(async () => {
  cleanup();                 // remove what the test rendered
  server.resetHandlers();    // forget the answers a test added with server.use(...)
  localStorage.clear();      // the login token lives here
  await i18n.changeLanguage("en");
});

afterAll(() => server.close());

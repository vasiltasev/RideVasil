import { screen } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { describe, expect, it, vi } from "vitest";
import { API, apiError, server } from "../test/server";
import { logIn, renderPage } from "../test/utils";
import MyRideRequests from "./MyRideRequests";

// "My requests": which requests show where depends on two NUMBER enums from the backend:
//   status (RideRequestStatus):  0 Pending, 1 Accepted, 2 Rejected
//   rideStatus (RideStatus):     0 Created, 1 Active, 2 Completed, 3 Cancelled
// If the backend ever reordered an enum, these tests would catch the page showing the wrong list.

const request = (id, status, rideStatus, toCityName) => ({
  id, rideId: `ride-${id}`, status, rideStatus, fromCityName: "Skopje", toCityName,
  driverId: "d1", driverName: "Marko", driverLastName: "Stojanov",
  departureTime: "2026-12-01T08:00:00", passengers: [], externalPassengers: []
});

function myRequestsAre(list) {
  server.use(http.get(`${API}/RideRequests/my`, () => HttpResponse.json(list)));
}

describe("My requests", () => {
  it("lists pending requests, and declined ones only while the ride is still open", async () => {
    logIn();
    myRequestsAre([
      request("a", 0, 1, "Ohrid"),        // pending              -> shown as Pending
      request("b", 1, 1, "Bitola"),       // accepted             -> not here (it's in upcoming rides)
      request("c", 2, 1, "Strumica"),     // declined, ride open  -> shown as Declined
      request("d", 2, 2, "Tetovo")        // declined, ride over  -> hidden
    ]);

    renderPage(<MyRideRequests />, { route: "/my-requests", path: "/my-requests" });

    // (a city name appears on the card and on its route map, so count matches)
    expect((await screen.findAllByText("Ohrid")).length).toBeGreaterThan(0);
    expect(screen.getAllByText("Strumica").length).toBeGreaterThan(0);
    expect(screen.queryAllByText("Bitola")).toHaveLength(0);
    expect(screen.queryAllByText("Tetovo")).toHaveLength(0);
    expect(screen.getByText("1 pending")).toBeInTheDocument();
    expect(screen.getAllByText("Declined").length).toBeGreaterThan(0);
  });

  it("cancels a pending request after confirming", async () => {
    logIn();
    myRequestsAre([request("a", 0, 1, "Ohrid")]);
    let cancelled = null;
    server.use(http.post(`${API}/RideRequests/:id/cancel`, ({ params }) => {
      cancelled = params.id;
      return new HttpResponse(null, { status: 200 });
    }));
    const { user } = renderPage(<MyRideRequests />, { route: "/my-requests", path: "/my-requests" });

    await user.click(await screen.findByRole("button", { name: "Cancel request" }));
    const dialog = screen.getByRole("dialog");
    expect(dialog).toHaveTextContent("Cancel this request?");
    await user.click(screen.getAllByRole("button", { name: "Cancel request" }).at(-1));

    await vi.waitFor(() => expect(screen.queryAllByText("Ohrid")).toHaveLength(0));
    expect(cancelled).toBe("a");
  });

  it("keeps the request and shows why when cancelling fails", async () => {
    logIn();
    myRequestsAre([request("a", 0, 2, "Ohrid")]);
    server.use(http.post(`${API}/RideRequests/:id/cancel`, () => apiError(400, "Cannot cancel request for completed ride")));
    const { user } = renderPage(<MyRideRequests />, { route: "/my-requests", path: "/my-requests" });

    await user.click(await screen.findByRole("button", { name: "Cancel request" }));
    await user.click(screen.getAllByRole("button", { name: "Cancel request" }).at(-1));

    expect(await screen.findByText("Cannot cancel request for completed ride")).toBeInTheDocument();
    expect(screen.getAllByText("Ohrid").length).toBeGreaterThan(0);
  });

  it("shows a message when the list can't be loaded", async () => {
    logIn();
    server.use(http.get(`${API}/RideRequests/my`, () => apiError(500, "Unexpected error")));

    renderPage(<MyRideRequests />, { route: "/my-requests", path: "/my-requests" });

    expect(await screen.findByText("Failed to load ride requests.")).toBeInTheDocument();
  });
});

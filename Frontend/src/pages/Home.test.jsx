import { screen } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { describe, expect, it } from "vitest";
import { API, apiError, DEMO_ON, server } from "../test/server";
import { logIn, renderPage } from "../test/utils";
import Home from "./Home";

// The search page. Rides come from the fake backend; the tests check what the user sees,
// especially which button each request status shows (the backend sends statuses as NUMBERS:
// RideRequestStatus 0 Pending, 1 Accepted, 2 Rejected, 3 Cancelled).

const ride = (overrides = {}) => ({
  id: "ride-1", driverId: "d1", driverName: "Marko", driverLastName: "Stojanov", driverRating: 4.5,
  fromCityId: 1, toCityId: 3, fromCityName: "Skopje", toCityName: "Ohrid",
  departureTime: "2026-12-01T08:00:00", pricePerSeat: 450, availableSeats: 2, status: 1,
  carMake: "Volkswagen", carModel: "Golf", carYear: 2019, carColor: "Gray", licensePlate: "SK 1234 AB",
  passengers: [], externalPassengers: [], myRequestStatus: null, waitlistPosition: null, ...overrides
});

// a search link like the one in a ride-alert notification: the page searches right away
const LINK = "/?from=1&fromName=Skopje&to=3&toName=Ohrid";

function searchReturns(rides) {
  const queries = [];
  server.use(http.get(`${API}/rides/search`, ({ request }) => {
    queries.push(Object.fromEntries(new URL(request.url).searchParams));
    return HttpResponse.json(rides);
  }));
  return queries;
}

async function openSearch(rides) {
  logIn();
  const queries = searchReturns(rides);
  const utils = renderPage(<Home />, { route: LINK });
  await screen.findByText(/Marko Stojanov|No rides match your search/);
  return { ...utils, queries };
}

describe("ride search", () => {
  it("searches the linked route and shows the ride", async () => {
    const { queries } = await openSearch([ride()]);

    expect(queries[0]).toMatchObject({ FromCityId: "1", ToCityId: "3", Page: "1", PageSize: "10" });
    expect(screen.getByText("Marko Stojanov")).toBeInTheDocument();
    expect(screen.getByText(/Volkswagen Golf · 2019 · Gray/)).toBeInTheDocument();
  });

  it("says so when nothing matches", async () => {
    await openSearch([]);

    expect(screen.getByRole("heading", { name: "No rides match your search" })).toBeInTheDocument();
  });

  it("finds cities while typing and searches with their ids", async () => {
    logIn();
    const queries = searchReturns([]);
    server.use(http.get(`${API}/cities/search`, ({ request }) => {
      const q = new URL(request.url).searchParams.get("query").toLowerCase();
      const cities = [{ id: 1, name: "Skopje" }, { id: 3, name: "Ohrid" }];
      return HttpResponse.json(cities.filter(c => c.name.toLowerCase().startsWith(q)));
    }));
    const { user } = renderPage(<Home />);

    await user.type(screen.getByLabelText("Leaving from"), "Sk");
    await user.click(await screen.findByText("Skopje"));
    await user.type(screen.getByLabelText("Going to"), "Oh");
    await user.click(await screen.findByText("Ohrid"));
    await user.click(screen.getByRole("button", { name: /search rides/i }));

    await screen.findByRole("heading", { name: "No rides match your search" });
    expect(queries[0]).toMatchObject({ FromCityId: "1", ToCityId: "3" });
  });

  it("asks to pick cities from the list instead of free text", async () => {
    logIn();
    server.use(http.get(`${API}/cities/search`, () => HttpResponse.json([])));
    const { user } = renderPage(<Home />);

    await user.type(screen.getByLabelText("Leaving from"), "Atlantis");
    await user.click(screen.getByRole("button", { name: /search rides/i }));

    expect(await screen.findByText("Please select both cities from the suggestions list.")).toBeInTheDocument();
  });
});

describe("what each request status shows", () => {
  it("no request yet: a Request seat button", async () => {
    await openSearch([ride({ myRequestStatus: null })]);

    expect(screen.getByRole("button", { name: /request seat/i })).toBeInTheDocument();
  });

  it.each([
    [0, "Request pending", false],
    [1, "Seat confirmed", true],      // only an accepted seat can be left
    [2, "Request declined", false],
    [3, "Request cancelled", false]
  ])("status %i shows \"%s\"", async (status, label, canLeave) => {
    await openSearch([ride({ myRequestStatus: status })]);

    expect(screen.getByText(label)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /request seat/i })).not.toBeInTheDocument();
    expect(!!screen.queryByRole("button", { name: /leave ride/i })).toBe(canLeave);
  });

  it("a full ride offers the waiting list", async () => {
    await openSearch([ride({ availableSeats: 0 })]);

    expect(screen.getByRole("button", { name: /join waiting list/i })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /request seat/i })).not.toBeInTheDocument();
  });

  it("on the waiting list: shows the place in line", async () => {
    await openSearch([ride({ availableSeats: 0, waitlistPosition: 2 })]);

    expect(screen.getByText("On the waiting list · #2 in line")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /leave waiting list/i })).toBeInTheDocument();
  });
});

describe("requesting a seat", () => {
  it("sends the request and refreshes the results", async () => {
    logIn();
    let requested;
    let call = 0;
    server.use(
      http.get(`${API}/rides/search`, () => HttpResponse.json([ride({ myRequestStatus: call++ === 0 ? null : 0 })])),
      http.post(`${API}/RideRequests/request`, async ({ request }) => {
        requested = await request.json();
        return new HttpResponse(null, { status: 200 });
      })
    );
    const { user } = renderPage(<Home />, { route: LINK });

    await user.click(await screen.findByRole("button", { name: /request seat/i }));

    expect(await screen.findByText("Request pending")).toBeInTheDocument();
    expect(requested).toEqual({ rideId: "ride-1" });
  });

  it("shows the server's reason when a request is refused", async () => {
    const { user } = await openSearch([ride()]);
    server.use(http.post(`${API}/RideRequests/request`, () => apiError(400, "This ride is full. Join the waiting list instead.")));

    await user.click(screen.getByRole("button", { name: /request seat/i }));

    expect(await screen.findByText("This ride is full. Join the waiting list instead.")).toBeInTheDocument();
  });
});

describe("the demo routes", () => {
  it("clicking a route searches it, and the routes stay on the page", async () => {
    logIn();
    server.use(DEMO_ON);
    const queries = searchReturns([ride()]);
    const { user } = renderPage(<Home />);

    await user.click(await screen.findByRole("button", { name: "Skopje to Ohrid" }));

    expect(await screen.findByText("Marko Stojanov")).toBeInTheDocument();
    expect(queries[0]).toMatchObject({ FromCityId: "1", ToCityId: "3" });
    expect(screen.getByRole("button", { name: "Ohrid to Skopje" })).toBeInTheDocument();
  });

  it("are not shown when the demo is off", async () => {
    await openSearch([ride()]);

    expect(screen.queryByText("Routes with rides this week")).not.toBeInTheDocument();
  });
});

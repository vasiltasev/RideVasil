import { act, screen } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { describe, expect, it, vi } from "vitest";
import { onRideHub } from "../realtime/rideHub";
import { API, server } from "../test/server";
import { logIn, renderPage } from "../test/utils";
import NotificationBell from "./NotificationBell";

// The bell in the top bar: unread badge, the dropdown list, marking read, and the live update.
// (The live connection is replaced in test/setup.js; onRideHub records the bell's listener.)

const note = (id, message, isRead = false, link = "/my-rides") =>
  ({ id, type: "RequestReceived", message, link, isRead, createdAt: new Date().toISOString() });

function unreadCountIs(count) {
  server.use(http.get(`${API}/notifications/unread-count`, () => HttpResponse.json({ count })));
}

describe("NotificationBell", () => {
  it("shows the unread count, and 9+ for more than nine", async () => {
    logIn();
    unreadCountIs(3);
    const { unmount } = renderPage(<NotificationBell />);
    expect(await screen.findByRole("button", { name: "Notifications, 3 unread" })).toHaveTextContent("3");
    unmount();

    unreadCountIs(12);
    renderPage(<NotificationBell />);
    expect(await screen.findByRole("button", { name: "Notifications, 12 unread" })).toHaveTextContent("9+");
  });

  it("opens the latest notifications and goes to the clicked one, marking it read", async () => {
    logIn();
    unreadCountIs(1);
    let markedRead = null;
    server.use(
      http.get(`${API}/notifications`, () => HttpResponse.json([note("n1", "Ana asked for a seat"), note("n2", "Old news", true)])),
      http.post(`${API}/notifications/:id/read`, ({ params }) => { markedRead = params.id; return new HttpResponse(null, { status: 204 }); })
    );
    const { user } = renderPage(<NotificationBell />);

    await user.click(await screen.findByRole("button", { name: "Notifications, 1 unread" }));
    const items = await screen.findAllByRole("menuitem");
    expect(items).toHaveLength(2);
    await user.click(screen.getByRole("menuitem", { name: /Ana asked for a seat/ }));

    expect(screen.getByTestId("location")).toHaveTextContent("/my-rides");
    await vi.waitFor(() => expect(markedRead).toBe("n1"));
  });

  it("marks everything read at once", async () => {
    logIn();
    unreadCountIs(2);
    let allRead = false;
    server.use(
      http.get(`${API}/notifications`, () => HttpResponse.json([note("n1", "One"), note("n2", "Two")])),
      http.post(`${API}/notifications/read-all`, () => { allRead = true; return new HttpResponse(null, { status: 204 }); })
    );
    const { user } = renderPage(<NotificationBell />);

    await user.click(await screen.findByRole("button", { name: "Notifications, 2 unread" }));
    await user.click(await screen.findByRole("button", { name: "Mark all as read" }));

    await vi.waitFor(() => expect(allRead).toBe(true));
    expect(screen.getByRole("button", { name: "Notifications" })).toBeInTheDocument();
  });

  it("updates the badge as soon as the server says something changed", async () => {
    logIn();
    unreadCountIs(0);
    renderPage(<NotificationBell />);
    await screen.findByRole("button", { name: "Notifications" });

    // the server pushes "NotificationsChanged" over the live connection
    unreadCountIs(1);
    const listener = vi.mocked(onRideHub).mock.calls.findLast(([event]) => event === "NotificationsChanged")[1];
    await act(async () => listener());

    expect(await screen.findByRole("button", { name: "Notifications, 1 unread" })).toBeInTheDocument();
  });
});

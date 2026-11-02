import { useSyncExternalStore } from "react";
import api from "../api/axios";
import { onRideHub } from "./rideHub";

// Unread group-chat messages, shared by the Navbar badges and the chat cards.
// The server decides what is unread (GET /rides/messages/unread); it's reloaded when a new
// message is pushed over SignalR, and every 60 s as a fallback.

const FALLBACK_REFRESH_MS = 60000;

const EMPTY = { byRide: {}, passenger: 0, driver: 0 };

let items = [];          // [{ rideId, asDriver, count }]
let snapshot = EMPTY;
let stopListening = null;
let fallbackTimer = null;
let refreshTimer = null;

const listeners = new Set();

function setItems(next) {
  items = next;

  const byRide = {};
  let passenger = 0;
  let driver = 0;

  items.forEach(c => {
    byRide[c.rideId] = c.count;
    if (c.asDriver) driver += c.count;
    else passenger += c.count;
  });

  snapshot = { byRide, passenger, driver };
  listeners.forEach(listener => listener());
}

export async function refreshUnreadChats() {
  if (!localStorage.getItem("token")) return;

  try {
    const res = await api.get("/rides/messages/unread");
    setItems(res.data || []);
  } catch (err) {
    console.error("UNREAD CHATS ERROR", err);
  }
}

// a few messages can arrive together; reload the counts once for all of them
function scheduleRefresh() {
  clearTimeout(refreshTimer);
  refreshTimer = setTimeout(refreshUnreadChats, 300);
}

// The user has seen this ride's chat: clear its count here right away, then tell the server.
export async function markChatRead(rideId) {
  if (!snapshot.byRide[rideId]) return;

  setItems(items.filter(c => c.rideId !== rideId));

  try {
    await api.post(`/rides/${rideId}/messages/read`);
  } catch (err) {
    console.error("MARK CHAT READ ERROR", err);
  }
}

function subscribe(listener) {
  listeners.add(listener);

  // first subscriber: load the counts and start listening
  if (listeners.size === 1) {
    refreshUnreadChats();
    const stopCreated = onRideHub("MessageCreated", scheduleRefresh);
    // a deleted message may have been one of the unread ones
    const stopDeleted = onRideHub("MessageDeleted", scheduleRefresh);
    stopListening = () => { stopCreated(); stopDeleted(); };
    fallbackTimer = setInterval(refreshUnreadChats, FALLBACK_REFRESH_MS);
  }

  return () => {
    listeners.delete(listener);

    if (listeners.size === 0) {
      stopListening?.();
      clearInterval(fallbackTimer);
      clearTimeout(refreshTimer);
    }
  };
}

// { byRide: { [rideId]: count }, passenger: total on Upcoming rides, driver: total on My rides }
export function useUnreadChats() {
  return useSyncExternalStore(subscribe, () => snapshot);
}

// forget the previous user's counts on logout
export function resetUnreadChats() {
  setItems([]);
}

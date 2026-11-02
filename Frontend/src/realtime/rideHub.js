import { HubConnectionBuilder, HubConnectionState, LogLevel } from "@microsoft/signalr";
import { useSyncExternalStore } from "react";
import api, { getFreshAccessToken } from "../api/axios";

// One shared SignalR connection to the backend's /hubs/ride.
// The server pushes:
//   "MessageCreated"       (message) - a new chat message in one of your rides
//   "MessageDeleted"       ({ rideId, messageId }) - the admin deleted a chat message
//   "NotificationsChanged" ()        - your notifications changed, reload the bell
// Pages keep their old polling as a fallback and only pause it while this is connected.

const HUB_URL = `${api.defaults.baseURL.replace(/\/api\/?$/, "")}/hubs/ride`;

// how long to wait before trying again when the hub can't be reached
const RETRY_MS = 30000;

let connection = null;
let startPromise = null;
let retryTimer = null;
let stopped = false;
let warned = false;

const stateListeners = new Set();

const notifyState = () => stateListeners.forEach(listener => listener());

function getConnection() {
  if (connection) return connection;

  connection = new HubConnectionBuilder()
    .withUrl(HUB_URL, {
      // read on every (re)connect, so a new login uses the new token; renews an expired one first
      accessTokenFactory: () => getFreshAccessToken()
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.None)
    .build();

  connection.onreconnecting(notifyState);
  connection.onreconnected(notifyState);
  connection.onclose(() => {
    notifyState();
    scheduleRetry(); // automatic reconnect gave up (e.g. the backend was restarted)
  });

  return connection;
}

function scheduleRetry() {
  if (stopped || retryTimer || !localStorage.getItem("token")) return;

  retryTimer = setTimeout(() => {
    retryTimer = null;
    startRideHub();
  }, RETRY_MS);
}

export function isRideHubConnected() {
  return connection?.state === HubConnectionState.Connected;
}

// Connects if signed in and not connected yet. Safe to call many times.
export function startRideHub() {
  stopped = false;

  if (!localStorage.getItem("token")) return Promise.resolve();

  const conn = getConnection();
  if (conn.state !== HubConnectionState.Disconnected) return startPromise ?? Promise.resolve();

  startPromise = conn
    .start()
    .then(() => {
      warned = false;
    })
    .catch(err => {
      // the app keeps working through polling; just mention it once
      if (!warned) console.warn("Live updates unavailable, using polling instead.", err?.message ?? err);
      warned = true;
      scheduleRetry();
    })
    .finally(() => {
      startPromise = null;
      notifyState();
    });

  return startPromise;
}

// Called on logout.
export function stopRideHub() {
  stopped = true;
  clearTimeout(retryTimer);
  retryTimer = null;

  if (connection && connection.state !== HubConnectionState.Disconnected) {
    connection.stop().catch(() => {});
  }
}

// Listen for a server event; returns the unsubscribe function (use it as an effect cleanup).
export function onRideHub(eventName, handler) {
  const conn = getConnection();
  conn.on(eventName, handler);
  startRideHub();

  return () => conn.off(eventName, handler);
}

function subscribeState(listener) {
  stateListeners.add(listener);
  startRideHub();

  return () => stateListeners.delete(listener);
}

// true while the live connection is up (re-renders the component when that changes)
export function useRideHubConnected() {
  return useSyncExternalStore(subscribeState, isRideHubConnected);
}

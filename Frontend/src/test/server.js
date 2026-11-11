import { http, HttpResponse } from "msw/http";
import { setupServer } from "msw/node";

// The fake backend. MSW (Mock Service Worker) catches the requests axios sends and answers them
// here, so the app's real code runs (axios, interceptors, error handling) without a real server.
// Each test adds the answers it is about with server.use(...).

export const API = "http://localhost:3000/api";

// the calls almost every page makes in the background (Navbar, bell, unread chats)
export const defaultHandlers = [
  http.get(`${API}/users/me`, () =>
    HttpResponse.json({ id: "u-ana", name: "Ana", lastName: "Petrova", email: "ana@example.com", emailConfirmed: true })),
  http.get(`${API}/notifications/unread-count`, () => HttpResponse.json({ count: 0 })),
  http.get(`${API}/notifications`, () => HttpResponse.json([])),
  http.get(`${API}/rides/messages/unread`, () => HttpResponse.json([]))
];

export const server = setupServer(...defaultHandlers);

// a JSON error in the backend's format: { statusCode, message }
export const apiError = (status, message) =>
  HttpResponse.json({ statusCode: status, message }, { status });

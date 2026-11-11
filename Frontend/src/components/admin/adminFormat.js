import { API_HOST } from "../../config";
// Shared helpers for the admin pages


export const photo = (url) => (url ? `${API_HOST}${url}` : null);

// the backend sends UTC times; show them in the browser's time zone
function toDate(value) {
  if (!value) return null;
  return new Date(typeof value === "string" && !/[zZ]|[+-]\d\d:\d\d$/.test(value) ? `${value}Z` : value);
}

export function formatDateTime(value) {
  const d = toDate(value);
  if (!d) return "—";
  return `${d.toLocaleDateString()} ${d.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}`;
}

export function formatDate(value) {
  const d = toDate(value);
  return d ? d.toLocaleDateString() : "—";
}

export function age(dateOfBirth) {
  const d = toDate(dateOfBirth);
  if (!d) return null;
  const years = Math.floor((Date.now() - d.getTime()) / (365.25 * 24 * 3600 * 1000));
  return years >= 0 && years < 130 ? years : null;
}

// must match RideVasil.Domain/Enums
export const RIDE_STATUS = {
  0: { label: "Not published", tone: "neutral" },
  1: { label: "Active", tone: "success" },
  2: { label: "Completed", tone: "accent" },
  3: { label: "Cancelled", tone: "danger" }
};

export const REQUEST_STATUS = {
  0: { label: "Pending", tone: "accent" },
  1: { label: "Accepted", tone: "success" },
  2: { label: "Rejected / left", tone: "neutral" }
};

export const GENDER = { 0: "Male", 1: "Female" };

export const ACTION_LABELS = {
  SuspendUser: "Suspended user",
  UnsuspendUser: "Unsuspended user",
  ResetPassword: "Reset password",
  DeleteUser: "Deleted account",
  CancelRide: "Cancelled ride",
  DeleteRide: "Deleted ride",
  RemovePassenger: "Removed passenger",
  DeleteMessage: "Deleted chat message",
  DeleteRating: "Deleted review",
  Announcement: "Sent announcement",
  ResolveReport: "Resolved report",
  DismissReport: "Dismissed report",
  CreateAdmin: "Added admin",
  RemoveAdmin: "Removed admin",
  SuspensionEnded: "Suspension ended",
  MessageUser: "Sent message",
  EditUser: "Edited user details"
};

export const errorMessage = (err, fallback) => err?.response?.data?.message || err?.response?.data || fallback;

import { isMacedonian } from "../i18n";

// Dates and times in the chosen language. In English the browser's own format is used, as before.
// Chrome and Edge don't know Macedonian dates (they would show American ones), so those are written here.
const WEEKDAYS = ["недела", "понеделник", "вторник", "среда", "четврток", "петок", "сабота"];
const WEEKDAYS_SHORT = ["нед", "пон", "вто", "сре", "чет", "пет", "саб"];
const MONTHS = ["јануари", "февруари", "март", "април", "мај", "јуни", "јули", "август", "септември", "октомври", "ноември", "декември"];
const MONTHS_SHORT = ["јан", "фев", "мар", "апр", "мај", "јун", "јул", "авг", "сеп", "окт", "ное", "дек"];

const pad = (n) => String(n).padStart(2, "0");

// "26.12.2026"
export const formatDate = (date) => (isMacedonian()
  ? `${pad(date.getDate())}.${pad(date.getMonth() + 1)}.${date.getFullYear()}`
  : date.toLocaleDateString());

// "Sat, Dec 26" / "саб, 26 дек"
export const formatDayShort = (date) => (isMacedonian()
  ? `${WEEKDAYS_SHORT[date.getDay()]}, ${date.getDate()} ${MONTHS_SHORT[date.getMonth()]}`
  : date.toLocaleDateString([], { weekday: "short", day: "numeric", month: "short" }));

// "Saturday, December 26, 2026" / "сабота, 26 декември 2026"
export const formatDayLong = (date) => (isMacedonian()
  ? `${WEEKDAYS[date.getDay()]}, ${date.getDate()} ${MONTHS[date.getMonth()]} ${date.getFullYear()}`
  : date.toLocaleDateString([], { weekday: "long", day: "numeric", month: "long", year: "numeric" }));

// "15:30"
export const formatTime = (date) => (isMacedonian()
  ? `${pad(date.getHours())}:${pad(date.getMinutes())}`
  : date.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" }));

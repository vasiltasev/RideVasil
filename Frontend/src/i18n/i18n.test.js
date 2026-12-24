import { describe, expect, it } from "vitest";
import i18n, { switchLanguage } from ".";
import en from "./en.json";
import mk from "./mk.json";
import { INFO_PAGES } from "../content/infoPages";
import { INFO_PAGES_MK } from "../content/infoPages.mk";
import { cityLabel } from "../utils/cities";
import { formatDate, formatDayLong, formatDayShort, formatTime } from "../utils/dates";
import { nameError } from "../utils/validation";

// { a: { b: "x" } } -> { "a.b": "x" }
const flat = (obj, prefix = "") => Object.entries(obj).reduce((all, [key, value]) => (
  typeof value === "string" ? { ...all, [prefix + key]: value } : { ...all, ...flat(value, `${prefix}${key}.`) }
), {});

const english = flat(en);
const macedonian = flat(mk);

// {{name}} and <b> parts, which must be the same in both languages
const parts = (text) => (text.match(/\{\{\w+\}\}|<\/?\w+>/g) || []).sort();

// every component's and helper's source code (the admin panel is English only)
const sources = import.meta.glob(["../**/*.{js,jsx}", "!../**/*.test.*", "!../test/**"], { query: "?raw", import: "default", eager: true });
const usedKeys = Object.values(sources).flatMap(code => [...code.matchAll(/(?:\bt\(|\bi18nKey=|\blabelKey: )"([\w.]+)"/g)].map(m => m[1]));

describe("translations", () => {
  it("has every text in both languages", () => {
    expect(Object.keys(macedonian).sort()).toEqual(Object.keys(english).sort());
    expect(Object.entries(macedonian).filter(([, text]) => !text.trim())).toEqual([]);
  });

  it("fills in the same values in both languages", () => {
    const different = Object.keys(english).filter(key => parts(english[key]).join() !== parts(macedonian[key]).join());
    expect(different).toEqual([]);
  });

  it("has a text for every key the code uses", () => {
    expect(usedKeys.length).toBeGreaterThan(500);
    expect(usedKeys.filter(key => !(key in english) && !(`${key}_other` in english))).toEqual([]);
  });

  it("has the same info pages and sections in both languages", () => {
    const shape = (pages) => Object.entries(pages).map(([key, page]) => [
      key, page.path, !!page.note, page.sections.map(s => [s.text?.length, s.items?.length])
    ]);
    expect(shape(INFO_PAGES_MK)).toEqual(shape(INFO_PAGES));
  });
});

describe("switching the language", () => {
  it("remembers the choice and marks the page", async () => {
    await switchLanguage();
    expect(localStorage.getItem("language")).toBe("mk");
    expect(document.documentElement.lang).toBe("mk");

    await switchLanguage();
    expect(localStorage.getItem("language")).toBe("en");
    expect(document.documentElement.lang).toBe("en");
  });

  it("changes plurals, cities, dates and form errors", async () => {
    expect(cityLabel("Kriva Palanka")).toBe("Kriva Palanka");

    await i18n.changeLanguage("mk");
    expect([1, 2, 11, 21].map(count => i18n.t("home.available", { count })))
      .toEqual(["1 достапно возење", "2 достапни возења", "11 достапни возења", "21 достапно возење"]);
    expect(cityLabel("Kriva Palanka")).toBe("Крива Паланка");
    expect(cityLabel("Paris")).toBe("Paris");
    const date = new Date(2026, 11, 26, 9, 5);
    expect([formatDate, formatDayShort, formatDayLong, formatTime].map(format => format(date)))
      .toEqual(["26.12.2026", "саб, 26 дек", "сабота, 26 декември 2026", "09:05"]);
    expect(nameError("", i18n.t("common.firstName"))).toBe("Полето „Име“ е задолжително");
  });
});

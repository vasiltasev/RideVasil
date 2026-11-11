import { afterEach, describe, expect, it, vi } from "vitest";

// config.js reads VITE_API_URL once, when it is first imported. So each test sets the value,
// forgets the already-loaded module (resetModules) and imports it again.
describe("config", () => {
  afterEach(() => vi.resetModules());

  it("builds the API address and drops a trailing slash", async () => {
    vi.stubEnv("VITE_API_URL", "https://api.ridefixer.mk/");

    const { API_HOST, API_URL } = await import("./config");

    expect(API_HOST).toBe("https://api.ridefixer.mk");
    expect(API_URL).toBe("https://api.ridefixer.mk/api");
  });

  it("stops with a clear message when VITE_API_URL is missing", async () => {
    vi.stubEnv("VITE_API_URL", "");

    await expect(import("./config")).rejects.toThrow("VITE_API_URL is not set");
  });
});

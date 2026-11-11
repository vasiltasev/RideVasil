import { defineConfig, mergeConfig } from "vitest/config";
import viteConfig from "./vite.config.js";

// Test settings on top of the normal Vite config (vite.config.js stays as it is).
export default mergeConfig(viteConfig, defineConfig({
  test: {
    // a simulated browser (window, document, localStorage) inside Node
    environment: "jsdom",
    // runs before every test file: jest-dom matchers + the fake backend (MSW)
    setupFiles: ["./src/test/setup.js"],
    // the simulated page runs at this address...
    environmentOptions: { jsdom: { url: "http://localhost:3000" } },
    // ...and the fake backend at the same one: jsdom applies browser CORS rules, so a different
    // address would need preflight (OPTIONS) answers for every request
    env: { VITE_API_URL: "http://localhost:3000" },
    // undo vi.spyOn / vi.stubGlobal / vi.stubEnv after each test
    restoreMocks: true,
    unstubGlobals: true,
    unstubEnvs: true
  }
}));

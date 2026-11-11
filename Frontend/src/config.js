// Where the backend runs. Set VITE_API_URL in a .env file:
//   .env.development -> used by `npm run dev`
//   .env.production  -> used by `npm run build` (or set it as an environment variable on the host)
// Vite copies VITE_* values into the app when it starts or builds, so restart `npm run dev` after changing it.
const fromEnv = import.meta.env.VITE_API_URL;

if (!fromEnv) {
  throw new Error("VITE_API_URL is not set. Add it to Frontend/.env.development (or .env.production for a build).");
}

// backend address without a trailing slash, e.g. "https://localhost:7261"
export const API_HOST = fromEnv.replace(/\/+$/, "");

// base address for API calls, e.g. "https://localhost:7261/api"
export const API_URL = `${API_HOST}/api`;

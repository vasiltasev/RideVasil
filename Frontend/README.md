# Ride Fixer: frontend

The React 19 + Vite frontend of Ride Fixer. See the [main README](../README.md) for the whole project,
setup and tests.

```bash
npm install
npm run dev      # development server on http://localhost:5173
npm run lint     # ESLint
npm test         # the frontend tests (Vitest + React Testing Library + MSW)
npm run build    # production build into dist/
```

The backend address is read from `VITE_API_URL` (set in `.env.development` for `npm run dev`;
set it as an environment variable when building for production).

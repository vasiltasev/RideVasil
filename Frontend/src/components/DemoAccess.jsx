import { useEffect, useState } from "react";
import { LoaderCircle, Play } from "lucide-react";
import api from "../api/axios";
import { cityLabel } from "../utils/cities";
import Button from "./ui/Button";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";

// after this long without an answer the server was probably asleep
const WAKE_MESSAGE_AFTER = 2000;

// for "between Skopje and Ohrid, Bitola or Strumica": the first city, then the cities it has rides to
function describeRoutes(routes) {
  const first = routes[0]?.fromCityName;
  const others = [...new Set(routes.filter(r => r.fromCityName === first).map(r => cityLabel(r.toCityName)))];
  const cities = others.join(", ").replace(/, ([^,]*)$/, `${i18n.t("common.or")}$1`);
  return { hub: cityLabel(first), cities };
}

// On the login page: try the app as one of two ready-made accounts, without registering.
// Shows nothing when the demo is switched off on the backend. onLogin gets the login response.
export default function DemoAccess({ onLogin }) {
  const { t } = useTranslation();
  const [demo, setDemo] = useState(null);
  const [waking, setWaking] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  // This request also wakes the server (it sleeps when nobody visits) while the visitor reads the page
  useEffect(() => {
    let active = true;
    const timer = setTimeout(() => setWaking(true), WAKE_MESSAGE_AFTER);

    api.get("/demo")
      .then(res => {
        if (!active) return;
        setDemo(res.data);
        setWaking(false);
      })
      .catch(err => {
        console.error("DEMO INFO ERROR", err);
        // keep the message: it tells the visitor to refresh the page
        if (active) setWaking(true);
      })
      .finally(() => clearTimeout(timer));

    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, []);

  const enter = async (account) => {
    setBusy(true);
    setError("");
    try {
      const res = await api.post("/demo/login", { account });
      onLogin(res.data);
    } catch (err) {
      setError(err.response?.data?.message || "The demo could not be opened. Please try again.");
      setBusy(false);
    }
  };

  if (waking) {
    return (
      <div role="status" style={{ ...box, flexDirection: "row", alignItems: "center" }}>
        <LoaderCircle size={18} strokeWidth={1.75} color="var(--rf-coral)" style={{ flexShrink: 0 }} />
        <span style={text}>{t("demoAccess.wakingUpTheServerThe")}</span>
      </div>
    );
  }

  if (!demo?.enabled) return null;

  return (
    <section aria-label={t("demoAccess.demo")} style={box}>
      <div>
        <h2 style={title}>{t("demoAccess.justLookingAroundTryThe")}</h2>
        <p style={text}>
          {t("demoAccess.intro", describeRoutes(demo.routes))}
        </p>
      </div>

      <div style={buttons}>
        {demo.accounts.map(a => (
          <Button key={a.key} variant="secondary" icon={Play} disabled={busy} onClick={() => enter(a.key)} style={{ flex: "1 1 170px" }}>
            {t("demoAccess.continueAs", { name: a.name })}
          </Button>
        ))}
      </div>

      <p style={text}>
        {t("demoAccess.anaAndMarkoShareA")}
      </p>

      {error && <div role="alert" style={errorText}>{error}</div>}
    </section>
  );
}

const box = {
  marginBottom: "32px",
  display: "flex",
  flexDirection: "column",
  gap: "14px",
  padding: "18px 20px",
  border: "1px solid var(--rf-border)",
  borderRadius: "14px",
  background: "var(--rf-surface)",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const title = {
  margin: "0 0 4px",
  fontSize: "16px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const text = {
  margin: 0,
  fontSize: "13px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const buttons = {
  display: "flex",
  flexWrap: "wrap",
  gap: "10px"
};

const errorText = {
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text-danger)"
};

import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Bell, BellRing } from "lucide-react";
import api from "../api/axios";
import Button from "./ui/Button";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";
import { cityLabel } from "../utils/cities";
import { formatDayShort } from "../utils/dates";

// "Notify me about new rides" under the search results. search = the route that was searched:
// { fromCityId, toCityId, fromName, toName, date ("2026-11-14" or "") }.
// The parent gives it a key per search, so it starts fresh for every new search.
export default function RideAlertPrompt({ search }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [state, setState] = useState("idle"); // idle | saving | saved
  const [error, setError] = useState("");

  const dateLabel = search.date
    ? formatDayShort(new Date(`${search.date}T12:00:00`))
    : null;
  const details = { from: cityLabel(search.fromName), to: cityLabel(search.toName), date: dateLabel };

  const save = async () => {
    setState("saving");
    setError("");
    try {
      await api.post("/ride-alerts", {
        fromCityId: search.fromCityId,
        toCityId: search.toCityId,
        date: search.date || null
      });
      setState("saved");
    } catch (err) {
      setError(err.response?.data?.message || i18n.t("rideAlertPrompt.theAlertCouldNotBe"));
      setState("idle");
    }
  };

  return (
    <div style={box}>
      <div style={icon}>
        {state === "saved"
          ? <BellRing size={20} strokeWidth={1.75} color="var(--rf-text-success)" />
          : <Bell size={20} strokeWidth={1.75} color="var(--rf-coral)" />}
      </div>

      <div style={{ flex: "1 1 240px", minWidth: 0 }}>
        {state === "saved" ? (
          <>
            <div style={strong}>{t("rideAlertPrompt.alertSaved")}</div>
            <div style={muted}>
              {dateLabel ? t("rideAlertPrompt.savedOnDate", details) : t("rideAlertPrompt.saved", details)}{" "}
              <button type="button" className="rf-link" style={link} onClick={() => navigate("/ride-alerts")}>
                {t("rideAlertPrompt.manageYourAlerts")}
              </button>
            </div>
          </>
        ) : (
          <>
            <div style={strong}>{t("rideAlertPrompt.dontSeeTheRightRide")}</div>
            <div style={muted}>
              {dateLabel ? t("rideAlertPrompt.offerOnDate", details) : t("rideAlertPrompt.offer", details)}
            </div>
          </>
        )}
        {error && <div role="alert" style={errorText}>{error}</div>}
      </div>

      {state !== "saved" && (
        <Button variant="secondary" icon={Bell} onClick={save} disabled={state === "saving"} style={{ flexShrink: 0 }}>
          {state === "saving" ? t("common.saving") : t("rideAlertPrompt.notifyMeAboutNewRides")}
        </Button>
      )}
    </div>
  );
}

const box = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "16px",
  padding: "18px 20px",
  border: "1px solid var(--rf-border)",
  borderRadius: "14px",
  background: "var(--rf-surface)",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const icon = {
  width: "40px",
  height: "40px",
  flexShrink: 0,
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "10px",
  background: "var(--rf-accent-soft)"
};

const strong = {
  fontSize: "15px",
  fontWeight: 700
};

const muted = {
  marginTop: "2px",
  fontSize: "13px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const link = {
  padding: 0,
  border: "none",
  background: "none",
  color: "var(--rf-text-accent)",
  fontFamily: "inherit",
  fontSize: "inherit",
  fontWeight: 700,
  cursor: "pointer"
};

const errorText = {
  marginTop: "6px",
  fontSize: "13px",
  color: "var(--rf-text-danger)"
};

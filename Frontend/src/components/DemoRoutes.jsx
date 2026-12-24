import { useNavigate } from "react-router-dom";
import { ArrowRight } from "lucide-react";
import Card from "./ui/Card";
import Button from "./ui/Button";

// On the search page while the demo is on: the routes that have rides every day.
// Clicking one opens the search link the page already understands (see Home.jsx).
export default function DemoRoutes({ routes }) {
  const navigate = useNavigate();

  const search = (r) => {
    const params = new URLSearchParams({
      from: r.fromCityId, fromName: r.fromCityName, to: r.toCityId, toName: r.toCityName
    });
    navigate(`/?${params}`);
  };

  return (
    <Card style={card}>
      <div>
        <h2 style={title}>Routes with rides this week</h2>
        <p style={text}>
          This is a demo with made-up rides, new ones every day. Pick a route to see them. Most drivers accept a seat request within seconds.
        </p>
      </div>

      <div style={list}>
        {routes.map(r => (
          <Button key={`${r.fromCityId}-${r.toCityId}`} variant="secondary" onClick={() => search(r)} style={chip}
            aria-label={`${r.fromCityName} to ${r.toCityName}`}>
            {r.fromCityName}
            <ArrowRight size={14} strokeWidth={1.75} color="var(--rf-coral)" />
            {r.toCityName}
          </Button>
        ))}
      </div>
    </Card>
  );
}

const card = {
  padding: "20px 24px",
  gap: "14px"
};

const title = {
  margin: 0,
  fontSize: "16px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const text = {
  margin: "2px 0 0",
  fontSize: "13px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const list = {
  display: "flex",
  flexWrap: "wrap",
  gap: "8px"
};

const chip = {
  height: "38px",
  padding: "0 14px",
  fontSize: "13px"
};

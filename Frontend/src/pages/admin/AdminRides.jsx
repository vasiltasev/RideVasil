import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Search } from "lucide-react";
import Button from "../../components/ui/Button";
import StatusBadge from "../../components/ui/StatusBadge";
import TextField from "../../components/ui/TextField";
import Pagination from "../../components/admin/Pagination";
import { RIDE_STATUS, formatDateTime } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";

const PAGE_SIZE = 20;

export default function AdminRides() {
  const navigate = useNavigate();
  const [input, setInput] = useState("");
  const [query, setQuery] = useState({ search: "", status: "", page: 1 });

  const { data, error, loading } = useAdminFetch("/admin/rides", { ...query, pageSize: PAGE_SIZE });

  return (
    <div className="rf-page" style={s.page}>
      <div>
        <div style={s.eyebrow}>Admin</div>
        <h1 style={s.pageTitle}>Rides & chats</h1>
        <p style={s.subtitle}>All rides, newest departure first. Open a ride to see its passengers and group chat.</p>
      </div>

      <form
        style={s.toolbar}
        onSubmit={(e) => {
          e.preventDefault();
          setQuery(q => ({ ...q, search: input.trim(), page: 1 }));
        }}
      >
        <TextField
          label="Search"
          placeholder="City, driver name or email"
          icon={Search}
          value={input}
          onChange={(e) => setInput(e.target.value)}
          style={{ flex: "1 1 280px" }}
        />
        <TextField
          as="select"
          label="Status"
          value={query.status}
          onChange={(e) => setQuery(q => ({ ...q, status: e.target.value, page: 1 }))}
          style={{ flex: "0 1 200px" }}
        >
          <option value="">All</option>
          {Object.entries(RIDE_STATUS).map(([value, st]) => (
            <option key={value} value={value}>{st.label}</option>
          ))}
        </TextField>
        <Button type="submit" icon={Search}>Search</Button>
      </form>

      {error && <div role="alert" style={s.errorBox}>{error}</div>}

      <div style={{ ...s.tableWrap, opacity: loading && data ? 0.6 : 1 }}>
        <table className="rf-admin-table" style={s.table}>
          <thead>
            <tr>
              <th style={s.th}>Route</th>
              <th style={s.th}>Departure</th>
              <th style={s.th}>Driver</th>
              <th style={s.th}>Status</th>
              <th style={s.th}>Passengers</th>
              <th style={s.th}>Seats left</th>
              <th style={s.th}>Messages</th>
              <th style={s.th}>Price</th>
            </tr>
          </thead>
          <tbody>
            {data?.items.map(r => (
              <tr key={r.id} className="rf-admin-row" style={{ cursor: "pointer" }} onClick={() => navigate(`/admin/rides/${r.id}`)}>
                <td data-label="Route" style={{ ...s.td, ...s.strong }}>{r.fromCityName} → {r.toCityName}</td>
                <td data-label="Departure" style={{ ...s.td, whiteSpace: "nowrap" }}>{formatDateTime(r.departureTime)}</td>
                <td data-label="Driver" style={s.td}>{r.driverName}</td>
                <td data-label="Status" style={s.td}><StatusBadge tone={RIDE_STATUS[r.status]?.tone}>{RIDE_STATUS[r.status]?.label}</StatusBadge></td>
                <td data-label="Passengers" style={s.td}>{r.acceptedCount}{r.pendingCount ? <span style={s.muted}> (+{r.pendingCount} pending)</span> : ""}</td>
                <td data-label="Seats left" style={s.td}>{r.availableSeats}</td>
                <td data-label="Messages" style={s.td}>{r.messageCount}</td>
                <td data-label="Price" style={{ ...s.td, whiteSpace: "nowrap" }}>{r.pricePerSeat} MKD</td>
              </tr>
            ))}
          </tbody>
        </table>
        {!loading && data?.items.length === 0 && <p style={s.emptyText}>No rides match.</p>}
        {!data && loading && <p style={s.emptyText}>Loading…</p>}
      </div>

      {data && (
        <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onPage={(p) => setQuery(q => ({ ...q, page: p }))} />
      )}
    </div>
  );
}

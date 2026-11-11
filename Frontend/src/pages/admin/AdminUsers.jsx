import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Search } from "lucide-react";
import Avatar from "../../components/ui/Avatar";
import Button from "../../components/ui/Button";
import TextField from "../../components/ui/TextField";
import Pagination from "../../components/admin/Pagination";
import UserStatusBadge from "../../components/admin/UserStatusBadge";
import { formatDate, photo } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";

const PAGE_SIZE = 20;

export default function AdminUsers() {
  const navigate = useNavigate();
  const [input, setInput] = useState("");
  const [query, setQuery] = useState({ search: "", status: "all", page: 1 });

  const { data, error, loading } = useAdminFetch("/admin/users", { ...query, pageSize: PAGE_SIZE });

  return (
    <div className="rf-page" style={s.page}>
      <div>
        <div style={s.eyebrow}>Admin</div>
        <h1 style={s.pageTitle}>Users</h1>
        <p style={s.subtitle}>Every Ride Fixer account. Open one to see its rides and reviews, suspend it or delete it.</p>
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
          placeholder="Name, email or phone"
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
          <option value="all">All</option>
          <option value="active">Active</option>
          <option value="suspended">Suspended</option>
          <option value="deleted">Deleted</option>
        </TextField>
        <Button type="submit" icon={Search}>Search</Button>
      </form>

      {error && <div role="alert" style={s.errorBox}>{error}</div>}

      <div style={{ ...s.tableWrap, opacity: loading && data ? 0.6 : 1 }}>
        <table className="rf-admin-table" style={s.table}>
          <thead>
            <tr>
              <th style={s.th}>User</th>
              <th style={s.th}>Phone</th>
              <th style={s.th}>Joined</th>
              <th style={s.th}>Rides (driver / passenger)</th>
              <th style={s.th}>Rating</th>
              <th style={s.th}>Status</th>
            </tr>
          </thead>
          <tbody>
            {data?.items.map(u => (
              <tr
                key={u.id}
                className="rf-admin-row"
                style={{ cursor: "pointer" }}
                onClick={() => navigate(`/admin/users/${u.id}`)}
              >
                <td data-label="User" style={s.td}>
                  <div style={userCell}>
                    <Avatar size={36} name={`${u.name} ${u.lastName}`} src={photo(u.profilePictureUrl)} />
                    <div>
                      <div style={s.strong}>{u.name} {u.lastName}</div>
                      <div style={s.muted}>{u.email}</div>
                    </div>
                  </div>
                </td>
                <td data-label="Phone" style={{ ...s.td, whiteSpace: "nowrap" }}>{u.phone || "—"}</td>
                <td data-label="Joined" style={s.td}>{formatDate(u.createdAt)}</td>
                <td data-label="Rides (driver / passenger)" style={s.td}>{u.ridesAsDriver} / {u.ridesAsPassenger}</td>
                <td data-label="Rating" style={s.td}>{u.ratingCount ? `${u.averageRating} ★ (${u.ratingCount})` : "—"}</td>
                <td data-label="Status" style={s.td}><UserStatusBadge user={u} /></td>
              </tr>
            ))}
          </tbody>
        </table>
        {!loading && data?.items.length === 0 && <p style={s.emptyText}>No users match.</p>}
        {!data && loading && <p style={s.emptyText}>Loading…</p>}
      </div>

      {data && (
        <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onPage={(p) => setQuery(q => ({ ...q, page: p }))} />
      )}
    </div>
  );
}

const userCell = {
  display: "flex",
  alignItems: "center",
  gap: "12px"
};

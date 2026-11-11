import { useState } from "react";
import { useNavigate } from "react-router-dom";
import StatusBadge from "../../components/ui/StatusBadge";
import Pagination from "../../components/admin/Pagination";
import { ACTION_LABELS, formatDateTime } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";

const PAGE_SIZE = 30;

// where a log entry's target can be opened
const TARGET_LINK = {
  User: (id) => `/admin/users/${id}`,
  Ride: (id) => `/admin/rides/${id}`
};

const DESTRUCTIVE = new Set(["DeleteUser", "DeleteRide", "SuspendUser", "DeleteMessage", "DeleteRating", "CancelRide", "RemovePassenger", "RemoveAdmin"]);

export default function AdminAuditLog() {
  const navigate = useNavigate();
  const [page, setPage] = useState(1);
  const { data, error, loading } = useAdminFetch("/admin/audit-log", { page, pageSize: PAGE_SIZE });

  return (
    <div className="rf-page" style={s.page}>
      <div>
        <div style={s.eyebrow}>Admin</div>
        <h1 style={s.pageTitle}>Audit log</h1>
        <p style={s.subtitle}>Every action taken in the admin area: who did it, when and to what.</p>
      </div>

      {error && <div role="alert" style={s.errorBox}>{error}</div>}

      <div style={{ ...s.tableWrap, opacity: loading && data ? 0.6 : 1 }}>
        <table className="rf-admin-table" style={s.table}>
          <thead>
            <tr>
              <th style={s.th}>When</th>
              <th style={s.th}>Admin</th>
              <th style={s.th}>Action</th>
              <th style={s.th}>Details</th>
            </tr>
          </thead>
          <tbody>
            {data?.items.map(entry => {
              const link = entry.targetId && TARGET_LINK[entry.targetType];
              return (
                <tr key={entry.id}>
                  <td data-label="When" style={{ ...s.td, whiteSpace: "nowrap" }}>{formatDateTime(entry.createdAt)}</td>
                  <td data-label="Admin" style={s.td}>{entry.adminName}</td>
                  <td data-label="Action" style={s.td}>
                    <StatusBadge tone={DESTRUCTIVE.has(entry.action) ? "danger" : "neutral"}>
                      {ACTION_LABELS[entry.action] ?? entry.action}
                    </StatusBadge>
                  </td>
                  <td data-label="Details" style={{ ...s.td, overflowWrap: "anywhere" }}>
                    {entry.details}
                    {link && entry.action !== "DeleteRide" && (
                      <>
                        {" "}
                        <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(link(entry.targetId))}>Open</button>
                      </>
                    )}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
        {!loading && data?.items.length === 0 && <p style={s.emptyText}>No admin actions yet.</p>}
        {!data && loading && <p style={s.emptyText}>Loading…</p>}
      </div>

      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onPage={setPage} />}
    </div>
  );
}

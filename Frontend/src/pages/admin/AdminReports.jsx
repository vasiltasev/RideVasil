import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { CircleCheck, CircleX, Search } from "lucide-react";
import api from "../../api/axios";
import Button from "../../components/ui/Button";
import Card from "../../components/ui/Card";
import StatusBadge from "../../components/ui/StatusBadge";
import TextField from "../../components/ui/TextField";
import ActionDialog from "../../components/admin/ActionDialog";
import Pagination from "../../components/admin/Pagination";
import { errorMessage, formatDateTime } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";
import { reasonLabel } from "../../content/reportReasons";

const PAGE_SIZE = 20;

// must match RideVasil.Domain/Enums/ReportStatus
const STATUS = {
  0: { label: "Open", tone: "accent" },
  1: { label: "Resolved", tone: "success" },
  2: { label: "Dismissed", tone: "neutral" }
};

const FILTERS = [
  { value: "0", label: "Open" },
  { value: "1", label: "Resolved" },
  { value: "2", label: "Dismissed" },
  { value: "", label: "All" }
];

export default function AdminReports() {
  const navigate = useNavigate();
  const [input, setInput] = useState("");
  const [query, setQuery] = useState({ status: "0", search: "", page: 1 });
  const { data, error, loading, reload } = useAdminFetch("/admin/reports", { ...query, pageSize: PAGE_SIZE });

  const [dialog, setDialog] = useState(null); // { report, status }
  const [busy, setBusy] = useState(false);
  const [dialogError, setDialogError] = useState("");
  const [notice, setNotice] = useState("");

  const close = async (note) => {
    setBusy(true);
    setDialogError("");
    try {
      await api.post(`/admin/reports/${dialog.report.id}/close`, { status: dialog.status, note: note || null });
      setNotice(dialog.status === 1 ? "Report resolved. The reporter was thanked." : "Report dismissed. The reporter was thanked.");
      setDialog(null);
      reload();
      window.dispatchEvent(new Event("rf-reports-changed"));
    } catch (err) {
      setDialogError(errorMessage(err, "Could not close the report."));
    } finally {
      setBusy(false);
    }
  };

  const userLink = (id, name) => (
    <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(`/admin/users/${id}`)}>{name}</button>
  );

  return (
    <div className="rf-page" style={s.page}>
      <div>
        <div style={s.eyebrow}>Admin</div>
        <h1 style={s.pageTitle}>Reports</h1>
        <p style={s.subtitle}>
          Users reporting other users. Open the reported user to suspend or delete them, then resolve the report;
          dismiss it if no action is needed. The reporter gets a neutral thank-you either way.
        </p>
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
          placeholder="Name, email or words in the report"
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
          {FILTERS.map(f => <option key={f.label} value={f.value}>{f.label}</option>)}
        </TextField>
        <Button type="submit" icon={Search}>Search</Button>
      </form>

      {error && <div role="alert" style={s.errorBox}>{error}</div>}
      {notice && <div role="status" style={s.successBox}>{notice}</div>}
      {!data && !error && <p style={s.muted}>Loading…</p>}

      {data && data.items.length === 0 && (
        <Card><p style={{ ...s.emptyText, padding: 0 }}>{query.status === "0" ? "No open reports. All caught up." : "No reports match."}</p></Card>
      )}

      <div style={{ display: "flex", flexDirection: "column", gap: "16px", opacity: loading && data ? 0.6 : 1 }}>
        {data?.items.map(r => (
          <Card key={r.id} style={{ gap: "14px" }}>
            <div style={topRow}>
              <div style={reasonRow}>
                <StatusBadge tone={STATUS[r.status]?.tone}>{STATUS[r.status]?.label}</StatusBadge>
                <span style={reasonText}>{reasonLabel(r.reason)}</span>
              </div>
              <span style={s.muted}>{formatDateTime(r.createdAt)}</span>
            </div>

            <div style={people}>
              <div>
                <div style={s.infoLabel}>Reported user</div>
                <div style={s.infoValue}>
                  {userLink(r.reportedUserId, r.reportedUserName)}
                  {r.reportedUserIsSuspended && <StatusBadge tone="danger" style={{ marginLeft: "8px" }}>Suspended</StatusBadge>}
                  {r.reportedUserIsDeleted && <StatusBadge tone="neutral" style={{ marginLeft: "8px" }}>Deleted</StatusBadge>}
                </div>
                <div style={s.muted}>{r.reportedUserEmail}</div>
              </div>
              <div>
                <div style={s.infoLabel}>Reported by</div>
                <div style={s.infoValue}>{userLink(r.reporterId, r.reporterName)}</div>
                <div style={s.muted}>{r.reporterEmail}</div>
              </div>
              <div>
                <div style={s.infoLabel}>Shared rides</div>
                <div style={s.infoValue}>{r.sharedRides === 0 ? "None" : r.sharedRides}</div>
              </div>
              <div>
                <div style={s.infoLabel}>Reports about this user</div>
                <div style={{ ...s.infoValue, ...(r.reportsAboutUser > 1 ? warning : null) }}>{r.reportsAboutUser}</div>
              </div>
            </div>

            <div style={commentBox}>{r.comment || <span style={s.muted}>No details given.</span>}</div>

            {r.status === 0 ? (
              <div style={s.actionsRow}>
                <Button icon={CircleCheck} onClick={() => { setDialogError(""); setNotice(""); setDialog({ report: r, status: 1 }); }}>
                  Resolve
                </Button>
                <Button variant="secondary" icon={CircleX} onClick={() => { setDialogError(""); setNotice(""); setDialog({ report: r, status: 2 }); }}>
                  Dismiss
                </Button>
              </div>
            ) : (
              <div style={s.muted}>
                {STATUS[r.status]?.label} by {r.reviewedByName ?? "an admin"} on {formatDateTime(r.reviewedAt)}
                {r.adminNote && <> · Note: {r.adminNote}</>}
              </div>
            )}
          </Card>
        ))}
      </div>

      {data && (
        <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onPage={(p) => setQuery(q => ({ ...q, page: p }))} />
      )}

      {dialog && (
        <ActionDialog
          title={dialog.status === 1 ? "Resolve this report?" : "Dismiss this report?"}
          description={dialog.status === 1
            ? "Use this after you've dealt with it (e.g. suspended or warned the user). The reporter gets a neutral thank-you."
            : "Use this when no action is needed. The reporter still gets a neutral thank-you."}
          confirmLabel={dialog.status === 1 ? "Resolve" : "Dismiss"}
          confirmVariant={dialog.status === 1 ? "primary" : "dark"}
          withReason
          reasonLabel="Note for the team"
          reasonPlaceholder="Optional – only admins see this"
          busy={busy}
          error={dialogError}
          onConfirm={close}
          onCancel={() => setDialog(null)}
        />
      )}
    </div>
  );
}

const topRow = {
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  flexWrap: "wrap",
  gap: "10px"
};

const reasonRow = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "10px"
};

const reasonText = {
  fontSize: "17px",
  fontWeight: 700
};

const people = {
  display: "grid",
  gridTemplateColumns: "repeat(auto-fit, minmax(180px, 1fr))",
  gap: "16px 24px"
};

const warning = {
  color: "var(--rf-text-danger)",
  fontWeight: 700
};

const commentBox = {
  padding: "12px 16px",
  borderRadius: "10px",
  background: "var(--rf-muted)",
  fontSize: "14px",
  lineHeight: 1.5,
  whiteSpace: "pre-line",
  overflowWrap: "anywhere"
};

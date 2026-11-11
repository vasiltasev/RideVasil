import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Ban, Copy, KeyRound, ShieldCheck, UserX } from "lucide-react";
import api from "../../api/axios";
import Avatar from "../../components/ui/Avatar";
import Button from "../../components/ui/Button";
import Card from "../../components/ui/Card";
import StatusBadge from "../../components/ui/StatusBadge";
import ActionDialog from "../../components/admin/ActionDialog";
import RatingTable from "../../components/admin/RatingTable";
import UserStatusBadge from "../../components/admin/UserStatusBadge";
import { GENDER, REQUEST_STATUS, RIDE_STATUS, age, errorMessage, formatDate, formatDateTime, photo } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";

export default function AdminUserDetail() {
  const { userId } = useParams();
  const navigate = useNavigate();
  const { data: user, error, reload } = useAdminFetch(`/admin/users/${userId}`);

  const [dialog, setDialog] = useState(null); // { kind, rating? }
  const [busy, setBusy] = useState(false);
  const [dialogError, setDialogError] = useState("");
  const [notice, setNotice] = useState(null); // { text, password? }
  const [copied, setCopied] = useState(false);

  const open = (kind, extra = {}) => {
    setDialogError("");
    setDialog({ kind, ...extra });
  };

  // runs the dialog's action, then closes it and reloads the user
  const run = async (action, reason) => {
    setBusy(true);
    setDialogError("");
    try {
      const result = await action(reason);
      setDialog(null);
      setNotice(result);
      reload();
    } catch (err) {
      setDialogError(errorMessage(err, "The action failed."));
    } finally {
      setBusy(false);
    }
  };

  const actions = {
    suspend: {
      title: "Suspend this user?",
      description: "They are logged out right away, can't log in, and their rides disappear from search. You can unsuspend them later.",
      confirmLabel: "Suspend",
      withReason: true,
      run: async (reason) => {
        await api.post(`/admin/users/${userId}/suspend`, { reason });
        return { text: "User suspended." };
      }
    },
    unsuspend: {
      title: "Unsuspend this user?",
      description: "They can log in and use Ride Fixer again.",
      confirmLabel: "Unsuspend",
      confirmVariant: "primary",
      run: async () => {
        await api.post(`/admin/users/${userId}/unsuspend`);
        return { text: "User unsuspended." };
      }
    },
    reset: {
      title: "Reset this user's password?",
      description: "A temporary password is created and shown to you once. The user is logged out everywhere; give them the new password so they can log in and change it.",
      confirmLabel: "Reset password",
      confirmVariant: "dark",
      run: async () => {
        const res = await api.post(`/admin/users/${userId}/reset-password`);
        setCopied(false);
        return { text: "Temporary password (shown only now):", password: res.data.temporaryPassword };
      }
    },
    delete: {
      title: "Delete this account?",
      description: "Their upcoming rides are cancelled (passengers are told), they leave rides they joined, and their name, email, phone and photo are removed. Past rides, messages and reviews stay under “Deleted user”. This can't be undone.",
      confirmLabel: "Delete account",
      withReason: true,
      run: async (reason) => {
        await api.delete(`/admin/users/${userId}`, { params: { reason } });
        return { text: "Account deleted." };
      }
    },
    deleteRating: {
      title: "Delete this review?",
      description: "It is removed for good and no longer counts towards the user's rating.",
      confirmLabel: "Delete review",
      run: async () => {
        await api.delete(`/admin/ratings/${dialog.rating.id}`);
        return { text: "Review deleted." };
      }
    }
  };

  const current = dialog && actions[dialog.kind];

  if (error) {
    return (
      <div className="rf-page" style={s.page}>
        <BackLink onClick={() => navigate("/admin/users")} />
        <div role="alert" style={s.errorBox}>{error}</div>
      </div>
    );
  }

  if (!user) return <div className="rf-page" style={s.page}><p style={s.muted}>Loading…</p></div>;

  const fullName = `${user.name} ${user.lastName}`.trim();
  const years = age(user.dateOfBirth);

  return (
    <div className="rf-page" style={s.page}>
      <BackLink onClick={() => navigate("/admin/users")} />

      <Card style={{ gap: "20px" }}>
        <div style={headerRow}>
          <Avatar size={72} name={fullName} src={photo(user.profilePictureUrl)} />
          <div style={{ flex: 1, minWidth: "220px" }}>
            <div style={nameRow}>
              <h1 style={{ ...s.pageTitle, margin: 0, fontSize: "28px" }}>{fullName}</h1>
              <UserStatusBadge user={user} />
            </div>
            <div style={s.subtitle}>
              {user.isDeleted ? `Account deleted on ${formatDateTime(user.deletedAt)}` : user.email}
              {user.isSuspended && ` · suspended since ${formatDateTime(user.suspendedAt)}`}
            </div>
          </div>
        </div>

        <div style={s.infoGrid}>
          <Info label="Phone" value={user.phone || "—"} />
          <Info label="Gender" value={GENDER[user.gender] ?? "—"} />
          <Info label="Born" value={`${formatDate(user.dateOfBirth)}${years != null ? ` (${years})` : ""}`} />
          <Info label="Joined" value={formatDate(user.createdAt)} />
          <Info label="Rides as driver" value={user.ridesAsDriver} />
          <Info label="Rides as passenger" value={user.ridesAsPassenger} />
          <Info label="Rating" value={user.ratingCount ? `${user.averageRating} ★ from ${user.ratingCount} reviews` : "No reviews yet"} />
        </div>

        {!user.isDeleted && (
          <div style={s.actionsRow}>
            {user.isSuspended
              ? <Button icon={ShieldCheck} onClick={() => open("unsuspend")}>Unsuspend</Button>
              : <Button variant="danger" icon={Ban} onClick={() => open("suspend")}>Suspend</Button>}
            <Button variant="secondary" icon={KeyRound} onClick={() => open("reset")}>Reset password</Button>
            <Button variant="danger" icon={UserX} onClick={() => open("delete")}>Delete account</Button>
          </div>
        )}

        {notice && (
          <div role="status" style={s.successBox}>
            {notice.text}
            {notice.password && (
              <div style={passwordRow}>
                <code style={passwordCode}>{notice.password}</code>
                <Button
                  variant="secondary"
                  icon={Copy}
                  style={s.smallButton}
                  onClick={() => navigator.clipboard?.writeText(notice.password).then(() => setCopied(true))}
                >
                  {copied ? "Copied" : "Copy"}
                </Button>
              </div>
            )}
          </div>
        )}
      </Card>

      <section style={section}>
        <h2 style={s.sectionTitle}>Rides as driver ({user.drivenRides.length})</h2>
        {user.drivenRides.length === 0 ? <p style={s.emptyText}>No rides posted.</p> : (
          <div style={s.tableWrap}>
            <table className="rf-admin-table" style={s.table}>
              <thead>
                <tr>
                  <th style={s.th}>Route</th>
                  <th style={s.th}>Departure</th>
                  <th style={s.th}>Status</th>
                  <th style={s.th}>Passengers</th>
                  <th style={s.th}>Seats left</th>
                </tr>
              </thead>
              <tbody>
                {user.drivenRides.map(r => (
                  <tr key={r.id} className="rf-admin-row" style={{ cursor: "pointer" }} onClick={() => navigate(`/admin/rides/${r.id}`)}>
                    <td data-label="Route" style={{ ...s.td, ...s.strong }}>{r.fromCityName} → {r.toCityName}</td>
                    <td data-label="Departure" style={s.td}>{formatDateTime(r.departureTime)}</td>
                    <td data-label="Status" style={s.td}><StatusBadge tone={RIDE_STATUS[r.status]?.tone}>{RIDE_STATUS[r.status]?.label}</StatusBadge></td>
                    <td data-label="Passengers" style={s.td}>{r.acceptedCount} accepted{r.pendingCount ? `, ${r.pendingCount} pending` : ""}</td>
                    <td data-label="Seats left" style={s.td}>{r.availableSeats}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section style={section}>
        <h2 style={s.sectionTitle}>Rides as passenger ({user.passengerRides.length})</h2>
        {user.passengerRides.length === 0 ? <p style={s.emptyText}>No seat requests.</p> : (
          <div style={s.tableWrap}>
            <table className="rf-admin-table" style={s.table}>
              <thead>
                <tr>
                  <th style={s.th}>Route</th>
                  <th style={s.th}>Departure</th>
                  <th style={s.th}>Driver</th>
                  <th style={s.th}>Request</th>
                  <th style={s.th}>Ride</th>
                </tr>
              </thead>
              <tbody>
                {user.passengerRides.map(r => (
                  <tr key={r.requestId} className="rf-admin-row" style={{ cursor: "pointer" }} onClick={() => navigate(`/admin/rides/${r.rideId}`)}>
                    <td data-label="Route" style={{ ...s.td, ...s.strong }}>{r.fromCityName} → {r.toCityName}</td>
                    <td data-label="Departure" style={s.td}>{formatDateTime(r.departureTime)}</td>
                    <td data-label="Driver" style={s.td}>{r.driverName}</td>
                    <td data-label="Request" style={s.td}><StatusBadge tone={REQUEST_STATUS[r.requestStatus]?.tone}>{REQUEST_STATUS[r.requestStatus]?.label}</StatusBadge></td>
                    <td data-label="Ride" style={s.td}><StatusBadge tone={RIDE_STATUS[r.rideStatus]?.tone}>{RIDE_STATUS[r.rideStatus]?.label}</StatusBadge></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section style={section}>
        <h2 style={s.sectionTitle}>Reviews received ({user.ratingsReceived.length})</h2>
        <RatingTable ratings={user.ratingsReceived} onDelete={(rating) => open("deleteRating", { rating })} emptyText="No reviews received." />
      </section>

      <section style={section}>
        <h2 style={s.sectionTitle}>Reviews written ({user.ratingsGiven.length})</h2>
        <RatingTable ratings={user.ratingsGiven} onDelete={(rating) => open("deleteRating", { rating })} emptyText="No reviews written." />
      </section>

      {current && (
        <ActionDialog
          title={current.title}
          description={current.description}
          confirmLabel={current.confirmLabel}
          confirmVariant={current.confirmVariant}
          withReason={current.withReason}
          busy={busy}
          error={dialogError}
          onConfirm={(reason) => run(current.run, reason)}
          onCancel={() => setDialog(null)}
        />
      )}
    </div>
  );
}

function BackLink({ onClick }) {
  return (
    <button type="button" className="rf-link" style={{ ...s.linkButton, display: "inline-flex", alignItems: "center", gap: "6px" }} onClick={onClick}>
      <ArrowLeft size={16} strokeWidth={1.75} /> All users
    </button>
  );
}

function Info({ label, value }) {
  return (
    <div>
      <div style={s.infoLabel}>{label}</div>
      <div style={s.infoValue}>{value}</div>
    </div>
  );
}

const headerRow = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "20px"
};

const nameRow = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px"
};

const section = {
  display: "flex",
  flexDirection: "column",
  gap: "12px"
};

const passwordRow = {
  display: "flex",
  alignItems: "center",
  gap: "12px",
  marginTop: "10px"
};

const passwordCode = {
  padding: "8px 12px",
  borderRadius: "8px",
  background: "var(--rf-surface)",
  color: "var(--rf-text)",
  fontSize: "16px",
  letterSpacing: "1px"
};

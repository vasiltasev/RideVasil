import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Ban, Trash2, UserMinus } from "lucide-react";
import api from "../../api/axios";
import Avatar from "../../components/ui/Avatar";
import Button from "../../components/ui/Button";
import Card from "../../components/ui/Card";
import StatusBadge from "../../components/ui/StatusBadge";
import ActionDialog from "../../components/admin/ActionDialog";
import RatingTable from "../../components/admin/RatingTable";
import { REQUEST_STATUS, RIDE_STATUS, errorMessage, formatDateTime, photo } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";

export default function AdminRideDetail() {
  const { rideId } = useParams();
  const navigate = useNavigate();
  const { data: ride, error, reload } = useAdminFetch(`/admin/rides/${rideId}`);

  const [dialog, setDialog] = useState(null); // { kind, request?, message?, rating? }
  const [busy, setBusy] = useState(false);
  const [dialogError, setDialogError] = useState("");
  const [notice, setNotice] = useState("");

  const open = (kind, extra = {}) => {
    setDialogError("");
    setDialog({ kind, ...extra });
  };

  const run = async (action, reason) => {
    setBusy(true);
    setDialogError("");
    try {
      const text = await action(reason);
      setDialog(null);
      if (dialog.kind === "delete") {
        navigate("/admin/rides");
        return;
      }
      setNotice(text);
      reload();
    } catch (err) {
      setDialogError(errorMessage(err, "The action failed."));
    } finally {
      setBusy(false);
    }
  };

  const route = ride ? `${ride.fromCityName} → ${ride.toCityName}` : "";

  const actions = {
    cancel: {
      title: "Cancel this ride?",
      description: `${route} is marked as cancelled. The driver and all passengers (also pending requests) are notified.`,
      confirmLabel: "Cancel ride",
      withReason: true,
      run: async (reason) => {
        await api.post(`/admin/rides/${rideId}/cancel`, { reason });
        return "Ride cancelled.";
      }
    },
    delete: {
      title: "Delete this ride?",
      description: `${route} is removed for good, with its requests, chat and reviews. If it hasn't happened yet, everyone on it is notified. This can't be undone.`,
      confirmLabel: "Delete ride",
      withReason: true,
      run: async (reason) => {
        await api.delete(`/admin/rides/${rideId}`, { params: { reason } });
        return "Ride deleted.";
      }
    },
    remove: {
      title: `Remove ${dialog?.request?.passengerName ?? "this passenger"}?`,
      description: "They are taken off the ride (their seat is freed) and notified. The driver is told too.",
      confirmLabel: "Remove passenger",
      withReason: true,
      run: async (reason) => {
        await api.post(`/admin/rides/${rideId}/requests/${dialog.request.id}/remove`, { reason });
        return "Passenger removed.";
      }
    },
    deleteMessage: {
      title: "Delete this message?",
      description: dialog?.message ? `“${dialog.message.text}” by ${dialog.message.senderName}` : "",
      confirmLabel: "Delete message",
      run: async () => {
        await api.delete(`/admin/messages/${dialog.message.id}`);
        return "Message deleted.";
      }
    },
    deleteRating: {
      title: "Delete this review?",
      description: "It is removed for good and no longer counts towards the user's rating.",
      confirmLabel: "Delete review",
      run: async () => {
        await api.delete(`/admin/ratings/${dialog.rating.id}`);
        return "Review deleted.";
      }
    }
  };

  const current = dialog && actions[dialog.kind];

  if (error) {
    return (
      <div className="rf-page" style={s.page}>
        <BackLink onClick={() => navigate("/admin/rides")} />
        <div role="alert" style={s.errorBox}>{error}</div>
      </div>
    );
  }

  if (!ride) return <div className="rf-page" style={s.page}><p style={s.muted}>Loading…</p></div>;

  const open_ = ride.status === 0 || ride.status === 1;
  const car = [ride.carMake, ride.carModel, ride.carYear || null].filter(Boolean).join(" ");

  return (
    <div className="rf-page" style={s.page}>
      <BackLink onClick={() => navigate("/admin/rides")} />

      <Card style={{ gap: "20px" }}>
        <div style={titleRow}>
          <h1 style={{ ...s.pageTitle, margin: 0, fontSize: "28px" }}>{route}</h1>
          <StatusBadge tone={RIDE_STATUS[ride.status]?.tone}>{RIDE_STATUS[ride.status]?.label}</StatusBadge>
        </div>

        <div style={s.infoGrid}>
          <Info label="Departure" value={formatDateTime(ride.departureTime)} />
          <Info
            label="Driver"
            value={
              <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(`/admin/users/${ride.driverId}`)}>
                {ride.driverName}
              </button>
            }
          />
          <Info label="Driver email" value={ride.driverEmail || "—"} />
          <Info label="Price per seat" value={`${ride.pricePerSeat} MKD`} />
          <Info label="Seats left" value={ride.availableSeats} />
          <Info label="Car" value={`${car || "—"}${ride.carColor ? `, ${ride.carColor}` : ""}${ride.licensePlate ? ` · ${ride.licensePlate}` : ""}`} />
          <Info label="Posted" value={formatDateTime(ride.createdAt)} />
          <Info label="Notes" value={ride.notes || "—"} />
        </div>

        <div style={s.actionsRow}>
          {open_ && <Button variant="danger" icon={Ban} onClick={() => open("cancel")}>Cancel ride</Button>}
          <Button variant="danger" icon={Trash2} onClick={() => open("delete")}>Delete ride</Button>
        </div>

        {notice && <div role="status" style={s.successBox}>{notice}</div>}
      </Card>

      <section style={section}>
        <h2 style={s.sectionTitle}>Passengers & requests ({ride.requests.length})</h2>
        {ride.requests.length === 0 ? <p style={s.emptyText}>Nobody has requested a seat.</p> : (
          <div style={s.tableWrap}>
            <table className="rf-admin-table" style={s.table}>
              <thead>
                <tr>
                  <th style={s.th}>Passenger</th>
                  <th style={s.th}>Status</th>
                  <th style={s.th}>Requested</th>
                  <th style={s.th} aria-label="Actions" />
                </tr>
              </thead>
              <tbody>
                {ride.requests.map(r => (
                  <tr key={r.id}>
                    <td data-label="Passenger" style={s.td}>
                      <div style={personCell}>
                        <Avatar size={32} name={r.passengerName} src={photo(r.passengerProfilePictureUrl)} />
                        <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(`/admin/users/${r.passengerId}`)}>
                          {r.passengerName}
                        </button>
                      </div>
                    </td>
                    <td data-label="Status" style={s.td}><StatusBadge tone={REQUEST_STATUS[r.status]?.tone}>{REQUEST_STATUS[r.status]?.label}</StatusBadge></td>
                    <td data-label="Requested" style={s.td}>{formatDateTime(r.createdAt)}</td>
                    <td style={s.td}>
                      {open_ && r.status !== 2 && (
                        <Button variant="danger" icon={UserMinus} style={s.smallButton} onClick={() => open("remove", { request: r })}>
                          Remove
                        </Button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {ride.externalPassengers.length > 0 && (
          <p style={{ ...s.muted, margin: 0 }}>Offline passengers added by the driver: {ride.externalPassengers.join(", ")}</p>
        )}
      </section>

      <section style={section}>
        <h2 style={s.sectionTitle}>Group chat ({ride.messages.length})</h2>
        <Card style={{ gap: "0", padding: "8px 20px" }}>
          {ride.messages.length === 0 && <p style={s.emptyText}>No messages.</p>}
          {ride.messages.map(m => (
            <div key={m.id} style={messageRow}>
              <div style={{ flex: 1, minWidth: 0 }}>
                <div style={messageMeta}>
                  <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(`/admin/users/${m.senderId}`)}>
                    {m.senderName}
                  </button>
                  <span style={s.muted}>{formatDateTime(m.createdAt)}</span>
                </div>
                <div style={messageText}>{m.text}</div>
              </div>
              <Button variant="danger" icon={Trash2} style={s.smallButton} onClick={() => open("deleteMessage", { message: m })} aria-label="Delete message">
                Delete
              </Button>
            </div>
          ))}
        </Card>
      </section>

      <section style={section}>
        <h2 style={s.sectionTitle}>Reviews for this ride ({ride.ratings.length})</h2>
        <RatingTable ratings={ride.ratings} onDelete={(rating) => open("deleteRating", { rating })} emptyText="No reviews for this ride." />
      </section>

      {current && (
        <ActionDialog
          title={current.title}
          description={current.description}
          confirmLabel={current.confirmLabel}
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
      <ArrowLeft size={16} strokeWidth={1.75} /> All rides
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

const titleRow = {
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

const personCell = {
  display: "flex",
  alignItems: "center",
  gap: "10px"
};

const messageRow = {
  display: "flex",
  alignItems: "flex-start",
  gap: "16px",
  padding: "14px 0",
  borderBottom: "1px solid var(--rf-border)"
};

const messageMeta = {
  display: "flex",
  alignItems: "baseline",
  flexWrap: "wrap",
  gap: "10px"
};

const messageText = {
  marginTop: "4px",
  fontSize: "14px",
  lineHeight: 1.45,
  whiteSpace: "pre-line",
  overflowWrap: "anywhere"
};

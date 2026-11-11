import { useNavigate } from "react-router-dom";
import { Trash2 } from "lucide-react";
import Button from "../ui/Button";
import StarRating from "../ui/StarRating";
import { formatDate } from "./adminFormat";
import * as s from "./adminStyles";

// Reviews table used on the Reviews page and on user / ride details. onDelete(rating) adds a delete button.
export default function RatingTable({ ratings, onDelete, emptyText = "No reviews." }) {
  const navigate = useNavigate();

  if (!ratings.length) return <p style={s.emptyText}>{emptyText}</p>;

  return (
    <div style={s.tableWrap}>
      <table className="rf-admin-table" style={s.table}>
        <thead>
          <tr>
            <th style={s.th}>Rating</th>
            <th style={s.th}>Comment</th>
            <th style={s.th}>From → to</th>
            <th style={s.th}>Ride</th>
            <th style={s.th}>Date</th>
            {onDelete && <th style={s.th} aria-label="Actions" />}
          </tr>
        </thead>
        <tbody>
          {ratings.map(r => (
            <tr key={r.id}>
              <td data-label="Rating" style={s.td}><StarRating value={r.score} size={14} label={`${r.score} out of 5`} /></td>
              <td data-label="Comment" style={{ ...s.td, maxWidth: "320px", overflowWrap: "anywhere" }}>{r.comment || <span style={s.muted}>No comment</span>}</td>
              <td data-label="From → to" style={s.td}>
                <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(`/admin/users/${r.fromUserId}`)}>{r.fromUserName}</button>
                {" → "}
                <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(`/admin/users/${r.toUserId}`)}>{r.toUserName}</button>
              </td>
              <td data-label="Ride" style={s.td}>
                <button type="button" className="rf-link" style={s.linkButton} onClick={() => navigate(`/admin/rides/${r.rideId}`)}>
                  {r.fromCityName} → {r.toCityName}
                </button>
              </td>
              <td data-label="Date" style={{ ...s.td, whiteSpace: "nowrap" }}>{formatDate(r.createdAt)}</td>
              {onDelete && (
                <td style={s.td}>
                  <Button variant="danger" icon={Trash2} style={s.smallButton} onClick={() => onDelete(r)}>Delete</Button>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

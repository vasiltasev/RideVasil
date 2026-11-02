import { useState } from "react";
import { Search } from "lucide-react";
import api from "../../api/axios";
import Button from "../../components/ui/Button";
import TextField from "../../components/ui/TextField";
import ActionDialog from "../../components/admin/ActionDialog";
import Pagination from "../../components/admin/Pagination";
import RatingTable from "../../components/admin/RatingTable";
import { errorMessage } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";

const PAGE_SIZE = 20;

export default function AdminReviews() {
  const [input, setInput] = useState("");
  const [query, setQuery] = useState({ search: "", page: 1 });
  const { data, error, loading, reload } = useAdminFetch("/admin/ratings", { ...query, pageSize: PAGE_SIZE });

  const [target, setTarget] = useState(null);
  const [busy, setBusy] = useState(false);
  const [dialogError, setDialogError] = useState("");
  const [notice, setNotice] = useState("");

  const deleteRating = async () => {
    setBusy(true);
    setDialogError("");
    try {
      await api.delete(`/admin/ratings/${target.id}`);
      setTarget(null);
      setNotice("Review deleted.");
      reload();
    } catch (err) {
      setDialogError(errorMessage(err, "Could not delete the review."));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="rf-page" style={s.page}>
      <div>
        <div style={s.eyebrow}>Admin</div>
        <h1 style={s.pageTitle}>Reviews</h1>
        <p style={s.subtitle}>All ratings and comments, newest first. Delete reviews that break the community guidelines.</p>
      </div>

      <form
        style={s.toolbar}
        onSubmit={(e) => {
          e.preventDefault();
          setQuery({ search: input.trim(), page: 1 });
        }}
      >
        <TextField
          label="Search"
          placeholder="Name or words in the comment"
          icon={Search}
          value={input}
          onChange={(e) => setInput(e.target.value)}
          style={{ flex: "1 1 320px" }}
        />
        <Button type="submit" icon={Search}>Search</Button>
      </form>

      {error && <div role="alert" style={s.errorBox}>{error}</div>}
      {notice && <div role="status" style={s.successBox}>{notice}</div>}

      {data ? (
        <div style={{ opacity: loading ? 0.6 : 1 }}>
          <RatingTable
            ratings={data.items}
            onDelete={(rating) => { setDialogError(""); setNotice(""); setTarget(rating); }}
            emptyText="No reviews match."
          />
        </div>
      ) : (!error && <p style={s.muted}>Loading…</p>)}

      {data && (
        <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onPage={(p) => setQuery(q => ({ ...q, page: p }))} />
      )}

      {target && (
        <ActionDialog
          title="Delete this review?"
          description={<>{target.score}★ from {target.fromUserName} to {target.toUserName}{target.comment ? <>: “{target.comment}”</> : null}</>}
          confirmLabel="Delete review"
          busy={busy}
          error={dialogError}
          onConfirm={deleteRating}
          onCancel={() => setTarget(null)}
        />
      )}
    </div>
  );
}

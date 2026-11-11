import { useState } from "react";
import { Check, Copy, KeyRound, ShieldPlus, Trash2 } from "lucide-react";
import api from "../../api/axios";
import Button from "../../components/ui/Button";
import Card from "../../components/ui/Card";
import StatusBadge from "../../components/ui/StatusBadge";
import TextField from "../../components/ui/TextField";
import ActionDialog from "../../components/admin/ActionDialog";
import { errorMessage, formatDate } from "../../components/admin/adminFormat";
import * as s from "../../components/admin/adminStyles";
import { useAdminFetch } from "../../components/admin/useAdminFetch";
import { emailError, firstError, nameError, passwordError } from "../../utils/validation";

const EMPTY_ADMIN = { name: "", lastName: "", email: "" };
const EMPTY_PASSWORD = { currentPassword: "", newPassword: "", repeat: "" };

// Admin -> Admins: list the admin accounts, add a new one (temporary password), remove one,
// and change your own password (admins can't open the normal profile page).
export default function AdminAdmins() {
  const { data: admins, error, loading, reload } = useAdminFetch("/admin/admins");

  // add an admin
  const [form, setForm] = useState(EMPTY_ADMIN);
  const [formErrors, setFormErrors] = useState({});
  const [creating, setCreating] = useState(false);
  const [createError, setCreateError] = useState("");
  const [created, setCreated] = useState(null); // { admin, temporaryPassword }
  const [copied, setCopied] = useState(false);

  // remove an admin
  const [toRemove, setToRemove] = useState(null);
  const [removing, setRemoving] = useState(false);
  const [removeError, setRemoveError] = useState("");
  const [notice, setNotice] = useState("");

  // your password
  const [pw, setPw] = useState(EMPTY_PASSWORD);
  const [pwErrors, setPwErrors] = useState({});
  const [pwBusy, setPwBusy] = useState(false);
  const [pwMessage, setPwMessage] = useState(null); // { type, text }

  const setField = (name, value) => {
    setForm(prev => ({ ...prev, [name]: value }));
    setFormErrors(prev => ({ ...prev, [name]: "" }));
  };

  const createAdmin = async (e) => {
    e.preventDefault();
    setCreateError("");
    setNotice("");

    const errors = {
      name: nameError(form.name, "First name"),
      lastName: nameError(form.lastName, "Last name"),
      email: emailError(form.email)
    };
    setFormErrors(errors);
    if (firstError(errors)) return;

    setCreating(true);
    try {
      const res = await api.post("/admin/admins", form);
      setCreated(res.data);
      setCopied(false);
      setForm(EMPTY_ADMIN);
      reload();
    } catch (err) {
      setCreateError(errorMessage(err, "The admin account could not be created."));
    } finally {
      setCreating(false);
    }
  };

  const copyPassword = async () => {
    try {
      await navigator.clipboard.writeText(created.temporaryPassword);
      setCopied(true);
    } catch {
      setCopied(false);
    }
  };

  const removeAdmin = async () => {
    setRemoving(true);
    setRemoveError("");
    try {
      await api.delete(`/admin/admins/${toRemove.id}`);
      setNotice(`${toRemove.name} ${toRemove.lastName} is no longer an admin.`);
      setToRemove(null);
      reload();
    } catch (err) {
      setRemoveError(errorMessage(err, "The admin account could not be removed."));
    } finally {
      setRemoving(false);
    }
  };

  const changePassword = async (e) => {
    e.preventDefault();
    setPwMessage(null);

    const errors = {
      currentPassword: pw.currentPassword ? "" : "Please enter your current password",
      newPassword: passwordError(pw.newPassword, "New password") ||
        (pw.newPassword && pw.newPassword === pw.currentPassword ? "The new password must be different from the current one" : ""),
      repeat: pw.repeat !== pw.newPassword ? "The two passwords don't match" : ""
    };
    setPwErrors(errors);
    if (firstError(errors)) return;

    setPwBusy(true);
    try {
      await api.put("/users/change-password", { currentPassword: pw.currentPassword, newPassword: pw.newPassword });
      setPw(EMPTY_PASSWORD);
      setPwMessage({ type: "success", text: "Your password was changed. Other devices are logged out." });
    } catch (err) {
      setPwMessage({ type: "error", text: errorMessage(err, "The password could not be changed.") });
    } finally {
      setPwBusy(false);
    }
  };

  const setPwField = (name, value) => {
    setPw(prev => ({ ...prev, [name]: value }));
    setPwErrors(prev => ({ ...prev, [name]: "" }));
  };

  return (
    <div className="rf-page" style={s.page}>
      <div>
        <div style={s.eyebrow}>Admin</div>
        <h1 style={s.pageTitle}>Admins</h1>
        <p style={s.subtitle}>The people who can manage Ride Fixer. Admin accounts are separate from normal user accounts. The main admin (the first account) can't be removed.</p>
      </div>

      {error && <div role="alert" style={s.errorBox}>{error}</div>}
      {notice && <div role="status" style={s.successBox}>{notice}</div>}

      {/* LIST */}
      <div style={{ ...s.tableWrap, opacity: loading && admins ? 0.6 : 1 }}>
        <table className="rf-admin-table" style={s.table}>
          <thead>
            <tr>
              <th style={s.th}>Admin</th>
              <th style={s.th}>Email</th>
              <th style={s.th}>Added</th>
              <th style={s.th} aria-label="Actions" />
            </tr>
          </thead>
          <tbody>
            {admins?.map(a => (
              <tr key={a.id}>
                <td style={s.td}>
                  <span style={s.strong}>{a.name} {a.lastName}</span>
                  {a.isMain && <StatusBadge tone="neutral" dot={false} style={{ marginLeft: "8px" }}>Main admin</StatusBadge>}
                  {a.isYou && <StatusBadge tone="accent" dot={false} style={{ marginLeft: "8px" }}>You</StatusBadge>}
                </td>
                <td data-label="Email" style={{ ...s.td, overflowWrap: "anywhere" }}>{a.email}</td>
                <td data-label="Added" style={{ ...s.td, whiteSpace: "nowrap" }}>{formatDate(a.createdAt)}</td>
                <td style={{ ...s.td, textAlign: "right" }}>
                  {/* not yourself, and never the main (first) admin */}
                  {!a.isYou && !a.isMain && (
                    <Button variant="danger" icon={Trash2} style={s.smallButton} onClick={() => { setRemoveError(""); setToRemove(a); }}>
                      Remove
                    </Button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {admins?.length === 1 && (
          <p style={{ ...s.muted, padding: "12px 16px", margin: 0 }}>You are the only admin. Add another one so the app is never left without an admin.</p>
        )}
      </div>

      <div style={s.cardGrid}>
        {/* ADD AN ADMIN */}
        <Card style={{ gap: "16px" }}>
          <div>
            <h2 style={cardTitle}>Add an admin</h2>
            <p style={s.muted}>They get a temporary password to log in with, and should change it right away on this page.</p>
          </div>

          <form onSubmit={createAdmin} noValidate style={formStyle}>
            <div className="rf-field-row" style={{ display: "flex", gap: "16px" }}>
              <TextField label="First name" maxLength={50} value={form.name} onChange={(e) => setField("name", e.target.value)} error={formErrors.name} />
              <TextField label="Last name" maxLength={50} value={form.lastName} onChange={(e) => setField("lastName", e.target.value)} error={formErrors.lastName} />
            </div>
            <TextField label="Email" type="email" placeholder="name@example.com" maxLength={100} value={form.email}
              onChange={(e) => setField("email", e.target.value)} error={formErrors.email} />
            <div>
              <Button type="submit" icon={ShieldPlus} disabled={creating}>{creating ? "Creating…" : "Create admin account"}</Button>
            </div>
          </form>

          {createError && <div role="alert" style={s.errorBox}>{createError}</div>}

          {created && (
            <div role="status" style={passwordBox}>
              <div style={{ fontWeight: 700 }}>
                {created.admin.name} {created.admin.lastName} ({created.admin.email}) can now log in.
              </div>
              <div style={s.muted}>Temporary password, shown only this once:</div>
              <div style={{ display: "flex", alignItems: "center", gap: "10px", flexWrap: "wrap" }}>
                <code style={code}>{created.temporaryPassword}</code>
                <Button variant="secondary" icon={copied ? Check : Copy} style={s.smallButton} onClick={copyPassword}>
                  {copied ? "Copied" : "Copy"}
                </Button>
              </div>
              <div style={s.muted}>Give it to them in person or another safe way, not in a public chat.</div>
            </div>
          )}
        </Card>

        {/* YOUR PASSWORD */}
        <Card style={{ gap: "16px" }}>
          <div>
            <h2 style={cardTitle}>Change your password</h2>
            <p style={s.muted}>At least 8 characters with a letter and a number. Do this first if you got a temporary password.</p>
          </div>

          <form onSubmit={changePassword} noValidate style={formStyle}>
            <TextField label="Current password" type="password" maxLength={100} value={pw.currentPassword}
              onChange={(e) => setPwField("currentPassword", e.target.value)} error={pwErrors.currentPassword} />
            <TextField label="New password" type="password" maxLength={100} value={pw.newPassword}
              onChange={(e) => setPwField("newPassword", e.target.value)} error={pwErrors.newPassword} />
            <TextField label="Repeat new password" type="password" maxLength={100} value={pw.repeat}
              onChange={(e) => setPwField("repeat", e.target.value)} error={pwErrors.repeat} />
            <div>
              <Button type="submit" variant="dark" icon={KeyRound} disabled={pwBusy}>{pwBusy ? "Saving…" : "Change password"}</Button>
            </div>
          </form>

          {pwMessage && <div role={pwMessage.type === "error" ? "alert" : "status"} style={pwMessage.type === "error" ? s.errorBox : s.successBox}>{pwMessage.text}</div>}
        </Card>
      </div>

      {toRemove && (
        <ActionDialog
          title={`Remove ${toRemove.name} ${toRemove.lastName}?`}
          description="They are logged out and can't log in to the admin area anymore. What they did stays in the audit log. This can't be undone."
          confirmLabel="Remove admin"
          busy={removing}
          error={removeError}
          onConfirm={removeAdmin}
          onCancel={() => setToRemove(null)}
        />
      )}
    </div>
  );
}

const cardTitle = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45
};

const formStyle = {
  display: "flex",
  flexDirection: "column",
  gap: "16px"
};

const passwordBox = {
  display: "flex",
  flexDirection: "column",
  gap: "8px",
  padding: "14px 16px",
  borderRadius: "12px",
  background: "var(--rf-success-soft)",
  color: "var(--rf-text)",
  fontSize: "14px"
};

const code = {
  padding: "6px 10px",
  borderRadius: "8px",
  background: "var(--rf-surface)",
  border: "1px solid var(--rf-border)",
  fontFamily: "ui-monospace, Consolas, monospace",
  fontSize: "16px",
  fontWeight: 700,
  letterSpacing: "1px"
};

import { useEffect, useState } from "react";
import { CarFront, Pencil, Plus, Star, Trash2 } from "lucide-react";
import api from "../api/axios";
import Button from "./ui/Button";
import Card from "./ui/Card";
import ConfirmDialog from "./ui/ConfirmDialog";
import StatusBadge from "./ui/StatusBadge";
import TextField from "./ui/TextField";
import { LIMITS, MAX_SAVED_CARS, carErrors, firstError } from "../utils/validation";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";

const EMPTY = { carMake: "", carModel: "", carYear: "", carColor: "", licensePlate: "", isDefault: false };

// Profile -> My cars: saved cars to pick when creating or editing a ride (only you can see them)
export default function MyCarsCard() {
  const { t } = useTranslation();
  const [cars, setCars] = useState(null);
  const [editing, setEditing] = useState(null); // null | { id: null (new) or car id, form }
  const [fieldErrors, setFieldErrors] = useState({});
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState(null); // { type, text }
  const [toDelete, setToDelete] = useState(null);

  const load = () =>
    api.get("/cars")
      .then(res => setCars(res.data || []))
      .catch(() => setCars([]));

  useEffect(() => {
    load();
  }, []);

  const startAdd = () => {
    setMessage(null);
    setFieldErrors({});
    setEditing({ id: null, form: { ...EMPTY, isDefault: (cars?.length ?? 0) === 0 } });
  };

  const startEdit = (car) => {
    setMessage(null);
    setFieldErrors({});
    setEditing({
      id: car.id,
      form: { carMake: car.make, carModel: car.model, carYear: String(car.year), carColor: car.color, licensePlate: car.licensePlate, isDefault: car.isDefault }
    });
  };

  const setField = (field, value) => {
    setEditing(prev => ({ ...prev, form: { ...prev.form, [field]: value } }));
    setFieldErrors(prev => ({ ...prev, [field]: "" }));
  };

  const save = async (e) => {
    e.preventDefault();
    const f = editing.form;
    const errors = carErrors(f);
    setFieldErrors(errors);
    if (firstError(errors)) return;

    setBusy(true);
    setMessage(null);
    try {
      const body = { make: f.carMake, model: f.carModel, year: Number(f.carYear), color: f.carColor, licensePlate: f.licensePlate, isDefault: f.isDefault };
      if (editing.id) await api.put(`/cars/${editing.id}`, body);
      else await api.post("/cars", body);
      setEditing(null);
      setMessage({ type: "success", text: editing.id ? i18n.t("myCars.carUpdated") : i18n.t("myCars.carSaved") });
      load();
    } catch (err) {
      setMessage({ type: "error", text: err.response?.data?.message || i18n.t("myCars.theCarCouldNotBe") });
    } finally {
      setBusy(false);
    }
  };

  const makeDefault = async (car) => {
    setMessage(null);
    try {
      await api.post(`/cars/${car.id}/default`);
      load();
    } catch {
      setMessage({ type: "error", text: i18n.t("myCars.couldNotChangeTheDefault") });
    }
  };

  const remove = async () => {
    setBusy(true);
    try {
      await api.delete(`/cars/${toDelete.id}`);
      setToDelete(null);
      setMessage({ type: "success", text: i18n.t("myCars.carDeleted") });
      load();
    } catch {
      setMessage({ type: "error", text: i18n.t("myCars.theCarCouldNotBeDeleted") });
    } finally {
      setBusy(false);
    }
  };

  const full = (cars?.length ?? 0) >= MAX_SAVED_CARS;

  return (
    <Card style={{ gap: "18px" }}>
      <div style={top}>
        <div>
          <h2 style={title}>{t("myCars.myCars")}</h2>
          <p style={text}>{t("myCars.pickOneWhenYouCreate")}</p>
        </div>
        {!editing && (
          <Button variant="secondary" icon={Plus} onClick={startAdd} disabled={full || cars === null}>
            {t("myCars.addCar")}
          </Button>
        )}
      </div>

      {cars === null && <p style={text}>{t("common.loading")}</p>}
      {cars?.length === 0 && !editing && <p style={text}>{t("myCars.noSavedCarsYet")}</p>}

      {cars?.map(car => (
        <div key={car.id} style={carRow}>
          <div style={carIcon}><CarFront size={20} strokeWidth={1.75} color="var(--rf-coral)" /></div>
          <div style={{ flex: "1 1 200px", minWidth: 0 }}>
            <div style={carName}>
              {car.make} {car.model}
              {car.isDefault && <StatusBadge tone="accent" style={{ marginLeft: "10px" }}>{t("myCars.default")}</StatusBadge>}
            </div>
            <div style={text}>{car.year} · {car.color} · {car.licensePlate}</div>
          </div>
          <div style={actions}>
            {!car.isDefault && (
              <Button variant="secondary" icon={Star} style={small} onClick={() => makeDefault(car)}>{t("myCars.makeDefault")}</Button>
            )}
            <Button variant="secondary" icon={Pencil} style={small} onClick={() => startEdit(car)}>{t("myCars.edit")}</Button>
            <Button variant="danger" icon={Trash2} style={small} onClick={() => setToDelete(car)}>{t("common.delete")}</Button>
          </div>
        </div>
      ))}

      {full && !editing && <p style={text}>{t("myCars.limit", { max: MAX_SAVED_CARS })}</p>}

      {editing && (
        <form onSubmit={save} style={form} noValidate>
          <h3 style={formTitle}>{editing.id ? t("myCars.editCar") : t("myCars.addACar")}</h3>
          <div className="rf-field-row" style={row}>
            <TextField label={t("common.carMake")} placeholder={t("common.eGVolkswagen")} maxLength={LIMITS.carTextMax} value={editing.form.carMake} onChange={(e) => setField("carMake", e.target.value)} error={fieldErrors.carMake} />
            <TextField label={t("common.carModel")} placeholder={t("common.eGGolf")} maxLength={LIMITS.carTextMax} value={editing.form.carModel} onChange={(e) => setField("carModel", e.target.value)} error={fieldErrors.carModel} />
          </div>
          <div className="rf-field-row" style={row}>
            <TextField label={t("common.carYear")} type="number" placeholder={t("common.yyyyLabel")} min={LIMITS.carYearMin} max={new Date().getFullYear() + 1} value={editing.form.carYear} onChange={(e) => setField("carYear", e.target.value)} error={fieldErrors.carYear} />
            <TextField label={t("common.carColor")} placeholder={t("myCars.eGGray")} maxLength={LIMITS.carColorMax} value={editing.form.carColor} onChange={(e) => setField("carColor", e.target.value)} error={fieldErrors.carColor} />
          </div>
          <TextField label={t("common.licensePlate")} placeholder={t("common.eGSk1234Ab")} maxLength={LIMITS.plateMax} value={editing.form.licensePlate} onChange={(e) => setField("licensePlate", e.target.value)} error={fieldErrors.licensePlate} />
          <label style={checkRow}>
            <input type="checkbox" checked={editing.form.isDefault} onChange={(e) => setField("isDefault", e.target.checked)} style={checkbox} />
            {t("myCars.useAsMyDefaultCar")}
          </label>
          <div style={actions}>
            <Button type="submit" disabled={busy}>{busy ? t("common.saving") : editing.id ? t("myCars.saveChanges") : t("myCars.saveCar")}</Button>
            <Button variant="secondary" onClick={() => setEditing(null)} disabled={busy}>{t("common.cancel")}</Button>
          </div>
        </form>
      )}

      {message && <div role={message.type === "error" ? "alert" : "status"} style={message.type === "error" ? errorBox : successBox}>{message.text}</div>}

      <ConfirmDialog
        open={!!toDelete}
        title={t("myCars.deleteThisCar")}
        description={toDelete ? t("myCars.deleteText", { car: `${toDelete.make} ${toDelete.model} (${toDelete.licensePlate})` }) : ""}
        confirmLabel={t("myCars.deleteCar")}
        confirmVariant="danger"
        busy={busy}
        onConfirm={remove}
        onCancel={() => setToDelete(null)}
      />
    </Card>
  );
}

const top = {
  display: "flex",
  alignItems: "flex-start",
  justifyContent: "space-between",
  flexWrap: "wrap",
  gap: "12px"
};

const title = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const text = {
  margin: "2px 0 0",
  fontSize: "14px",
  lineHeight: 1.5,
  color: "var(--rf-text-secondary)"
};

const carRow = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "14px",
  padding: "14px 16px",
  border: "1px solid var(--rf-border)",
  borderRadius: "12px"
};

const carIcon = {
  width: "40px",
  height: "40px",
  flexShrink: 0,
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "10px",
  background: "var(--rf-accent-soft)"
};

const carName = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  fontSize: "16px",
  fontWeight: 700
};

const actions = {
  display: "flex",
  flexWrap: "wrap",
  gap: "8px"
};

const small = {
  height: "36px",
  padding: "0 12px",
  fontSize: "13px"
};

const form = {
  display: "flex",
  flexDirection: "column",
  gap: "16px",
  padding: "20px",
  borderRadius: "14px",
  background: "var(--rf-muted)"
};

const formTitle = {
  margin: 0,
  fontSize: "16px",
  fontWeight: 700
};

const row = {
  display: "flex",
  gap: "16px"
};

const checkRow = {
  display: "flex",
  alignItems: "center",
  gap: "10px",
  fontSize: "14px",
  fontWeight: 700,
  cursor: "pointer"
};

const checkbox = {
  width: "17px",
  height: "17px",
  margin: 0,
  accentColor: "var(--rf-coral)",
  cursor: "pointer"
};

const successBox = {
  padding: "10px 14px",
  borderRadius: "10px",
  background: "var(--rf-success-soft)",
  color: "var(--rf-text-success)",
  fontSize: "13px",
  fontWeight: 700
};

const errorBox = {
  padding: "10px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "13px",
  fontWeight: 700
};

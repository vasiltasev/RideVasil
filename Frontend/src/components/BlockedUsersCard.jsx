import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import api from "../api/axios";
import Avatar from "./ui/Avatar";
import Button from "./ui/Button";
import Card from "./ui/Card";
import { API_HOST } from "../config";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

// "Blocked users" card on Profile: who you blocked, with Unblock
export default function BlockedUsersCard() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [blocks, setBlocks] = useState(null);
  const [busyId, setBusyId] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    api.get("/blocks")
      .then(res => setBlocks(res.data || []))
      .catch(() => setBlocks([]));
  }, []);

  const unblock = async (userId) => {
    setBusyId(userId);
    setError("");
    try {
      await api.delete(`/blocks/${userId}`);
      setBlocks(prev => prev.filter(b => b.userId !== userId));
    } catch {
      setError(i18n.t("common.couldNotUnblockPleaseTry"));
    } finally {
      setBusyId(null);
    }
  };

  return (
    <Card style={{ gap: "16px" }}>
      <div>
        <h2 style={title}>{t("blockedUsers.blockedUsers")}</h2>
        <p style={text}>{t("blockedUsers.youDontSeeEachOthers")}</p>
      </div>

      {blocks === null && <p style={text}>{t("common.loading")}</p>}
      {blocks?.length === 0 && <p style={text}>{t("blockedUsers.youHaventBlockedAnyone")}</p>}

      {blocks?.map(b => {
        const name = `${b.name} ${b.lastName}`.trim();
        return (
          <div key={b.userId} style={row}>
            <button type="button" className="rf-link" style={person} onClick={() => navigate(`/users/${b.userId}/reviews`)}>
              <Avatar size={36} name={name} src={photo(b.profilePictureUrl)} />
              <span style={personName}>{name}</span>
            </button>
            <Button variant="secondary" disabled={busyId === b.userId} onClick={() => unblock(b.userId)} style={small}>
              {busyId === b.userId ? "…" : t("blockedUsers.unblock")}
            </Button>
          </div>
        );
      })}

      {error && <div role="alert" style={errorBox}>{error}</div>}
    </Card>
  );
}

const title = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const text = {
  margin: "4px 0 0",
  fontSize: "14px",
  lineHeight: 1.5,
  color: "var(--rf-text-secondary)"
};

const row = {
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  gap: "12px"
};

const person = {
  display: "flex",
  alignItems: "center",
  gap: "12px",
  minWidth: 0,
  padding: 0,
  border: "none",
  background: "none",
  fontFamily: "inherit",
  cursor: "pointer",
  textAlign: "left"
};

const personName = {
  fontSize: "15px",
  fontWeight: 700,
  color: "var(--rf-text)",
  overflow: "hidden",
  textOverflow: "ellipsis",
  whiteSpace: "nowrap"
};

const small = {
  height: "36px",
  fontSize: "13px",
  flexShrink: 0
};

const errorBox = {
  padding: "10px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "13px"
};

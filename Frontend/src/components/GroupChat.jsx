import { useEffect, useRef, useState } from "react";
import { Send } from "lucide-react";
import Avatar from "./ui/Avatar";
import Button from "./ui/Button";
import Card from "./ui/Card";
import TextField from "./ui/TextField";
import { LIMITS } from "../utils/validation";
import { API_HOST } from "../config";
import { useTranslation } from "react-i18next";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

// how long the chat must be on screen before its new messages count as read
const READ_DELAY_MS = 1200;

// Ride group chat card (Upcoming rides + My posted rides).
// members: [{ id, name, url }]; your own messages (myId) are shown on the right.
// unreadCount shows an "N new" label; onRead is called once the chat has been on screen for a moment.
export default function GroupChat({ members = [], messages = [], myId, text, onTextChange, onSend, unreadCount = 0, onRead }) {
  const { t } = useTranslation();
  const cardRef = useRef(null);
  const inView = useInView(cardRef);
  const pageVisible = usePageVisible();

  // keep the latest callback without restarting the timer on every render (e.g. while typing)
  const onReadRef = useRef(onRead);
  useEffect(() => {
    onReadRef.current = onRead;
  });

  useEffect(() => {
    if (!unreadCount || !inView || !pageVisible) return;

    const timer = setTimeout(() => onReadRef.current?.(), READ_DELAY_MS);
    return () => clearTimeout(timer);
  }, [unreadCount, inView, pageVisible]);

  return (
    <Card ref={cardRef} style={chatCard}>
      <div style={cardTop}>
        <div style={titleRow}>
          <h2 style={cardTitle}>{t("groupChat.groupChat")}</h2>
          {unreadCount > 0 && <span style={newBadge}>{t("groupChat.newCount", { count: unreadCount })}</span>}
        </div>
        <span style={mutedSmall}>{t("groupChat.rideMembersOnly")}</span>
      </div>

      <div style={memberAvatars}>
        {members.map((m, i) => (
          <Avatar key={m.id} size={32} name={m.name} src={photo(m.url)} style={{ marginLeft: i ? "-6px" : 0 }} />
        ))}
      </div>

      <div style={divider} />

      <div style={eyebrowMuted}>{t("groupChat.tripConversationLabel")}</div>

      <ChatMessages messages={messages} myId={myId} />

      <form
        style={composer}
        onSubmit={(e) => {
          e.preventDefault();
          onSend();
        }}
      >
        <TextField
          label={t("groupChat.message")}
          placeholder={t("groupChat.writeToTheGroup")}
          maxLength={LIMITS.messageMax}
          value={text || ""}
          onChange={(e) => onTextChange(e.target.value)}
        />
        <Button type="submit" icon={Send}>{t("groupChat.send")}</Button>
      </form>
    </Card>
  );
}

// true while at least a third of the element is on screen
function useInView(ref) {
  // without IntersectionObserver (very old browsers) treat it as always visible
  const [inView, setInView] = useState(() => typeof IntersectionObserver === "undefined");

  useEffect(() => {
    if (!ref.current || typeof IntersectionObserver === "undefined") return;

    const observer = new IntersectionObserver(([entry]) => setInView(entry.isIntersecting), { threshold: 0.33 });
    observer.observe(ref.current);
    return () => observer.disconnect();
  }, [ref]);

  return inView;
}

// false while the browser tab is in the background
function usePageVisible() {
  const [visible, setVisible] = useState(() => !document.hidden);

  useEffect(() => {
    const update = () => setVisible(!document.hidden);
    document.addEventListener("visibilitychange", update);
    return () => document.removeEventListener("visibilitychange", update);
  }, []);

  return visible;
}

// scrollable message list that keeps the newest message in view
function ChatMessages({ messages, myId }) {
  const { t } = useTranslation();
  const listRef = useRef(null);

  useEffect(() => {
    if (listRef.current) listRef.current.scrollTop = listRef.current.scrollHeight;
  }, [messages.length]);

  return (
    <div ref={listRef} style={messageList}>
      {messages.length === 0 && (
        <p style={mutedText}>{t("groupChat.noMessagesYetSayHi")}</p>
      )}

      {messages.map(m => {
        const mine = myId && m.senderId === myId;
        return (
          <div key={m.id} style={{ ...messageItem, alignItems: mine ? "flex-end" : "flex-start" }}>
            <span style={senderName}>{mine ? t("common.you") : m.senderName}</span>
            <div style={{ ...bubble, background: mine ? "var(--rf-accent-soft)" : "var(--rf-muted)" }}>
              {m.text}
            </div>
          </div>
        );
      })}
    </div>
  );
}

const chatCard = {
  gap: "18px"
};

const cardTop = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  gap: "12px"
};

const titleRow = {
  display: "flex",
  alignItems: "center",
  gap: "10px"
};

const newBadge = {
  padding: "3px 10px",
  borderRadius: "100px",
  background: "var(--rf-coral)",
  color: "#FFFFFF",
  fontSize: "12px",
  fontWeight: 700,
  lineHeight: 1.4,
  whiteSpace: "nowrap"
};

const cardTitle = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const mutedSmall = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const mutedText = {
  margin: 0,
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const memberAvatars = {
  display: "flex"
};

const divider = {
  height: "1px",
  background: "var(--rf-border)"
};

const eyebrowMuted = {
  fontSize: "11px",
  letterSpacing: "1px",
  color: "var(--rf-text-secondary)"
};

const messageList = {
  maxHeight: "320px",
  minHeight: "120px",
  overflowY: "auto",
  display: "flex",
  flexDirection: "column",
  gap: "14px",
  paddingRight: "4px"
};

const messageItem = {
  display: "flex",
  flexDirection: "column",
  gap: "6px"
};

const senderName = {
  fontSize: "12px",
  fontWeight: 700,
  color: "var(--rf-text-accent)"
};

const bubble = {
  maxWidth: "85%",
  boxSizing: "border-box",
  padding: "12px 16px",
  borderRadius: "12px",
  fontSize: "14px",
  lineHeight: 1.45,
  overflowWrap: "anywhere",
  whiteSpace: "pre-line"
};

const composer = {
  display: "flex",
  alignItems: "flex-end",
  gap: "12px"
};

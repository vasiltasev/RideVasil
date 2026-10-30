import { useEffect, useRef } from "react";
import { Send } from "lucide-react";
import Avatar from "./ui/Avatar";
import Button from "./ui/Button";
import Card from "./ui/Card";
import TextField from "./ui/TextField";

const API_HOST = "https://localhost:7261";
const photo = (url) => (url ? `${API_HOST}${url}` : null);

// Ride group chat card (Upcoming rides + My posted rides).
// members: [{ id, name, url }]; your own messages (myId) are shown on the right.
export default function GroupChat({ members = [], messages = [], myId, text, onTextChange, onSend }) {
  return (
    <Card style={chatCard}>
      <div style={cardTop}>
        <h2 style={cardTitle}>Group chat</h2>
        <span style={mutedSmall}>Ride members only</span>
      </div>

      <div style={memberAvatars}>
        {members.map((m, i) => (
          <Avatar key={m.id} size={32} name={m.name} src={photo(m.url)} style={{ marginLeft: i ? "-6px" : 0 }} />
        ))}
      </div>

      <div style={divider} />

      <div style={eyebrowMuted}>TRIP CONVERSATION</div>

      <ChatMessages messages={messages} myId={myId} />

      <form
        style={composer}
        onSubmit={(e) => {
          e.preventDefault();
          onSend();
        }}
      >
        <TextField
          label="Message"
          placeholder="Write to the group…"
          value={text || ""}
          onChange={(e) => onTextChange(e.target.value)}
        />
        <Button type="submit" icon={Send}>Send</Button>
      </form>
    </Card>
  );
}

// scrollable message list that keeps the newest message in view
function ChatMessages({ messages, myId }) {
  const listRef = useRef(null);

  useEffect(() => {
    if (listRef.current) listRef.current.scrollTop = listRef.current.scrollHeight;
  }, [messages.length]);

  return (
    <div ref={listRef} style={messageList}>
      {messages.length === 0 && (
        <p style={mutedText}>No messages yet. Say hi to your fellow travelers!</p>
      )}

      {messages.map(m => {
        const mine = myId && m.senderId === myId;
        return (
          <div key={m.id} style={{ ...messageItem, alignItems: mine ? "flex-end" : "flex-start" }}>
            <span style={senderName}>{mine ? "You" : m.senderName}</span>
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

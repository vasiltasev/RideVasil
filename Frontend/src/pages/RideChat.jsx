import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import api from "../api/axios";
import Navbar from "../components/Navbar";

export default function RideChat() {
  const { rideId } = useParams();

  const [messages, setMessages] = useState([]);
  const [text, setText] = useState("");

  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const fetchMessages = async () => {
      try {
        const res = await api.get(`/rides/${rideId}/messages`);
        setMessages(res.data || []);
      } catch (err) {
        console.error("CHAT LOAD ERROR", err);
      }
    };

    fetchMessages();

    const interval = setInterval(fetchMessages, 4000);
    return () => clearInterval(interval);
  }, [rideId, refreshKey]);

  const sendMessage = async () => {
    if (!text.trim()) return;

    try {
      await api.post(`/rides/${rideId}/messages`, {
        text: text
      });

      setText("");
      setRefreshKey(k => k + 1);
    } catch (err) {
      console.error("SEND MESSAGE ERROR", err);
    }
  };

  return (
    <>
      <Navbar />

      <div style={{ padding: "30px", maxWidth: "600px" }}>
        <h2>Ride Chat</h2>

        <div
          style={{
            border: "1px solid #444",
            padding: "15px",
            height: "400px",
            overflowY: "auto",
            marginBottom: "10px"
          }}
        >
          {messages.map(m => (
            <div key={m.id} style={{ marginBottom: "12px" }}>
              <strong>{m.senderName}</strong>
              <div>{m.text}</div>
            </div>
          ))}
        </div>

        <div style={{ display: "flex", gap: "10px" }}>
          <input
            type="text"
            value={text}
            onChange={e => setText(e.target.value)}
            style={{ flex: 1 }}
          />

          <button onClick={sendMessage}>
            Send
          </button>
        </div>
      </div>
    </>
  );
}
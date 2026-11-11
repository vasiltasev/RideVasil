import { useEffect, useState } from "react";
import api from "../api/axios";
import Navbar from "../components/Navbar";
import { useNavigate } from "react-router-dom";
import { ArrowRight, Check, Flag, Megaphone, Plus, Users } from "lucide-react";
import GroupChat from "../components/GroupChat";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import ConfirmDialog from "../components/ui/ConfirmDialog";
import RouteMap from "../components/ui/RouteMap";
import StatusBadge from "../components/ui/StatusBadge";
import TextField from "../components/ui/TextField";
import { onRideHub, useRideHubConnected } from "../realtime/rideHub";
import { LIMITS, carLabel, externalPassengersErrors, firstError, freeSeatsError, rideDetailsErrors } from "../utils/validation";
import { markChatRead, useUnreadChats } from "../realtime/unreadChats";
import { API_HOST } from "../config";

const photo = (url) => (url ? `${API_HOST}${url}` : null);

export default function DriverRides() {

  const [rides, setRides] = useState([]);
  const [rideRequests, setRideRequests] = useState({});
  const [messages, setMessages] = useState({});
  const [texts, setTexts] = useState({});
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [editingSeats, setEditingSeats] = useState({});
  const [editingRideData, setEditingRideData] = useState({});
  // per ride: { carMake: "message", ... } from the last "Save ride info"
  const [rideFieldErrors, setRideFieldErrors] = useState({});

  const [me, setMe] = useState(null);
  const [notices, setNotices] = useState({});
  const [confirm, setConfirm] = useState(null);
  const [busy, setBusy] = useState(false);

  const navigate = useNavigate();
  const hubConnected = useRideHubConnected();
  const unreadChats = useUnreadChats();

  // Profile -> My cars, for "Use a saved car"
  const [cars, setCars] = useState([]);

  useEffect(() => {
    api.get("/cars").then(res => setCars(res.data || [])).catch(() => setCars([]));
  }, []);

  useEffect(() => {
    fetchRides();
    fetchMe();
    // eslint-disable-next-line react-hooks/exhaustive-deps -- load once when the page opens
  }, []);

  // new chat messages arrive live over SignalR
  useEffect(() => onRideHub("MessageCreated", addMessage), []);

  // a message deleted by the admin disappears right away
  useEffect(() => onRideHub("MessageDeleted", ({ rideId, messageId }) => {
    setMessages(prev => (prev[rideId]
      ? { ...prev, [rideId]: prev[rideId].filter(m => m.id !== messageId) }
      : prev));
  }), []);

  // while the live connection is down, refresh the active rides' chats every 4 seconds instead;
  // when it (re)connects, reload once to catch anything sent while it was down
  useEffect(() => {
    const refreshChats = () => {
      rides.forEach(r => {
        if (r.status === 1) fetchMessages(r.id);
      });
    };

    if (hubConnected) {
      refreshChats();
      return;
    }

    const interval = setInterval(refreshChats, 4000);

    return () => clearInterval(interval);
  }, [rides, hubConnected]);

  const fetchRides = async () => {

    try {

      setLoading(true);

      const res = await api.get("/Rides/my");
      const data = res.data || [];

      setRides(data);

      data.forEach(r => {
        fetchRideRequests(r.id);
        if (r.status === 1) fetchMessages(r.id);
      });

    } catch (err) {

      console.error(err);

      if (err.response?.status === 401)
        setError("Session expired.");
      else
        setError("Failed to load rides.");

    } finally {
      setLoading(false);
    }

  };

  // used only to show your own chat messages on the right
  const fetchMe = async () => {
    try {
      const res = await api.get("/users/me");
      setMe(res.data);
    } catch (err) {
      console.error(err);
    }
  };

  const fetchRideRequests = async (rideId) => {
    try {
      const res = await api.get(`/RideRequests/ride/${rideId}`);

      setRideRequests(prev => ({
        ...prev,
        [rideId]: res.data || []
      }));

    } catch (err) {
      console.error("Failed to load requests", err);
    }
  };

  const fetchMessages = async (rideId) => {
    try {
      const res = await api.get(`/rides/${rideId}/messages`);

      setMessages(prev => ({
        ...prev,
        [rideId]: res.data || []
      }));

    } catch (err) {
      console.error("Failed to load messages", err);
    }
  };

  // add one message to its ride's chat (only for chats shown here, and only once)
  function addMessage(message) {
    setMessages(prev => {
      const list = prev[message.rideId];
      if (!list || list.some(m => m.id === message.id)) return prev;

      return { ...prev, [message.rideId]: [...list, message] };
    });
  }

  const sendMessage = async (rideId) => {

    const text = texts[rideId];
    if (!text || !text.trim()) return;

    try {

      const res = await api.post(`/rides/${rideId}/messages`, { text });

      setTexts(prev => ({
        ...prev,
        [rideId]: ""
      }));

      // the backend returns the saved message; older backends return nothing, so reload then
      if (res.data?.id) addMessage(res.data);
      else fetchMessages(rideId);

    } catch (err) {
      console.error("Send message failed", err);
    }

  };

  // success / error message shown on a ride's card instead of alert()
  const notify = (rideId, type, text) => {
    setNotices(prev => ({ ...prev, [rideId]: { type, text } }));
  };

  const handleRideFieldChange = (rideId, field, value) => {

    setEditingRideData(prev => ({
      ...prev,
      [rideId]: {
        ...prev[rideId],
        [field]: value
      }
    }));

  };

  const addExternalPassenger = (rideId) => {

    setEditingRideData(prev => {

      const existingRide = rides.find(r => r.id === rideId);

      const ride = prev[rideId] || {};
      const passengers =
        ride.externalPassengers ??
        existingRide?.externalPassengers ??
        [];

      return {
        ...prev,
        [rideId]: {
          ...ride,
          externalPassengers: [
            ...passengers,
            {
              id: crypto.randomUUID(),
              name: "",
              lastName: ""
            }
          ]
        }
      };

    });

  };

  const updateExternalPassenger = (rideId, passengerId, field, value) => {

    setEditingRideData(prev => {

      const existingRide = rides.find(r => r.id === rideId);

      const ride = prev[rideId] || {};
      const passengers = ride.externalPassengers ?? existingRide?.externalPassengers ?? [];

      const updated = passengers.map(p =>
        p.id === passengerId ? { ...p, [field]: value } : p
      );

      return {
        ...prev,
        [rideId]: {
          ...ride,
          externalPassengers: updated
        }
      };

    });

  };

  // removed passengers are left out of the list; the backend deletes them on save
  const removeExternalPassenger = (rideId, passengerId) => {

    setEditingRideData(prev => {

      const existingRide = rides.find(r => r.id === rideId);

      const ride = prev[rideId] || {};
      const passengers = ride.externalPassengers ?? existingRide?.externalPassengers ?? [];

      return {
        ...prev,
        [rideId]: {
          ...ride,
          externalPassengers: passengers.filter(p => p.id !== passengerId)
        }
      };

    });

  };

  // fills the vehicle fields from a saved car (still saved with "Save ride info")
  const applySavedCar = (rideId, carId) => {
    const car = cars.find(c => c.id === carId);
    if (!car) return;
    handleRideFieldChange(rideId, "carMake", car.make);
    handleRideFieldChange(rideId, "carModel", car.model);
    handleRideFieldChange(rideId, "carYear", String(car.year));
    handleRideFieldChange(rideId, "carColor", car.color);
    handleRideFieldChange(rideId, "licensePlate", car.licensePlate);
  };

  const saveDriverUpdate = async (ride) => {

    const edit = editingRideData[ride.id] || {};

    const values = {
      carMake: edit.carMake ?? ride.carMake,
      carModel: edit.carModel ?? ride.carModel,
      carYear: edit.carYear ?? ride.carYear,
      licensePlate: edit.licensePlate ?? ride.licensePlate,
      carColor: edit.carColor ?? ride.carColor,
      pricePerSeat: edit.pricePerSeat ?? ride.pricePerSeat,
      notes: edit.notes ?? ride.notes ?? ""
    };
    const errors = {
      ...rideDetailsErrors(values),
      ...externalPassengersErrors(edit.externalPassengers ?? ride.externalPassengers ?? [])
    };
    setRideFieldErrors(prev => ({ ...prev, [ride.id]: errors }));

    if (firstError(errors)) {
      notify(ride.id, "error", firstError(errors));
      return;
    }

    try {

      await api.put(`/Rides/${ride.id}/driver-update`, {
        carMake: edit.carMake ?? ride.carMake,
        carModel: edit.carModel ?? ride.carModel,
        carYear: Number(edit.carYear ?? ride.carYear),
        licensePlate: edit.licensePlate ?? ride.licensePlate,
        carColor: edit.carColor ?? ride.carColor,
        pricePerSeat: Number(edit.pricePerSeat ?? ride.pricePerSeat),
        notes: edit.notes ?? ride.notes ?? null,
        externalPassengers: edit.externalPassengers ?? ride.externalPassengers ?? []
      });

      setEditingRideData(prev => ({ ...prev, [ride.id]: undefined }));
      notify(ride.id, "success", "Ride info saved.");
      fetchRides();

    } catch (err) {
      notify(ride.id, "error", err.response?.data?.message || "Failed to update ride");
    }

  };

  const handleAccept = async (rideRequestId, rideId) => {
    try {
      await api.post("/RideRequests/accept", { rideRequestId });
      fetchRides();
    } catch (err) {
      notify(rideId, "error", err.response?.data?.message || "Failed to accept request");
    }
  };

  const handleReject = async (rideRequestId, rideId) => {
    try {
      await api.post("/RideRequests/reject", { rideRequestId });
      fetchRideRequests(rideId);
    } catch (err) {
      notify(rideId, "error", err.response?.data?.message || "Failed to reject request");
    }
  };

  const handleKick = async (rideRequestId, rideId) => {
    try {
      await api.post(`/RideRequests/${rideRequestId}/driver-cancel`);
      fetchRides();
    } catch {
      notify(rideId, "error", "Failed to remove passenger");
    }
  };

  const handleActivate = async (rideId) => {

    try {

      await api.post(`/Rides/${rideId}/activate`);

      notify(rideId, "success", "Your ride is now visible in search.");
      fetchRides();

    } catch (err) {

      notify(rideId, "error", err.response?.data?.message || "Failed to activate ride");

    }
  };

  const handleComplete = async (rideId) => {

    try {

      await api.post(`/Rides/${rideId}/complete`);

      fetchRides();

    } catch (err) {

      notify(rideId, "error", err.response?.data?.message || "Failed to complete ride");

    }
  };

  const handleCancel = async (rideId) => {

    try {

      await api.post(`/Rides/${rideId}/cancel`);

      fetchRides();

    } catch (err) {

      notify(rideId, "error", err.response?.data?.message || "Failed to cancel ride");

    }
  };

  const handleSeatChange = (rideId, value) => {
    setEditingSeats(prev => ({
      ...prev,
      [rideId]: value
    }));
  };

  const handleSeatSave = async (rideId) => {

    const newSeats = Number(editingSeats[rideId]);

    // seats still free for new passengers; 0 = full
    const seatsProblem = editingSeats[rideId] === undefined ? "Enter the number of free seats." : freeSeatsError(editingSeats[rideId]);
    if (seatsProblem) {
      notify(rideId, "error", seatsProblem);
      return;
    }

    try {

      await api.patch(`/Rides/${rideId}/seats`, {
        availableSeats: newSeats
      });

      notify(rideId, "success", "Seat count saved.");
      fetchRides();

    } catch (err) {

      notify(rideId, "error", err.response?.data?.message || "Failed to save seat count");

    }

  };

  // confirmation dialog for the actions that can't be undone
  const DIALOGS = {
    complete: { title: "Complete this ride?", description: "Mark the trip as finished so everyone can rate each other.", cancelLabel: "Not yet", confirmLabel: "Complete ride", variant: "dark", run: (c) => handleComplete(c.ride.id) },
    cancel: { title: "Cancel this ride?", description: "The ride will be cancelled for everyone on it. This can't be undone.", cancelLabel: "Keep ride", confirmLabel: "Cancel ride", variant: "dark", run: (c) => handleCancel(c.ride.id) },
    kick: { title: "Remove passenger?", description: "", cancelLabel: "Keep", confirmLabel: "Remove passenger", variant: "dark", run: (c) => handleKick(c.request.id, c.ride.id) }
  };

  const runConfirmed = async () => {
    setBusy(true);
    await DIALOGS[confirm.type].run(confirm);
    setBusy(false);
    setConfirm(null);
  };

  const visibleRides = rides.filter(r => r.status === 0 || r.status === 1);
  const dialog = confirm ? DIALOGS[confirm.type] : null;

  return (
    <div style={background}>
      <Navbar />

      <div className="rf-page" style={page}>

        {/* PAGE INTRODUCTION */}

        <div style={intro}>
          <div>
            <div style={eyebrow}>DRIVER HUB / MY POSTED RIDES</div>
            <h1 style={pageTitle}>You’re in the driver’s seat.</h1>
            <p style={pageSubtitle}>Manage the details, make room for your passengers, and keep everyone connected.</p>
          </div>
          {!loading && visibleRides.length > 0 && (
            <StatusBadge tone="accent">
              Managing {visibleRides.length} {visibleRides.length === 1 ? "ride" : "rides"}
            </StatusBadge>
          )}
        </div>

        {error && <div role="alert" style={errorBox}>{error}</div>}

        {loading && <p style={mutedText}>Loading rides…</p>}

        {!loading && !error && visibleRides.length === 0 && (
          <Card style={emptyState}>
            <div style={emptyIcon}><Plus size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
            <h2 style={cardTitle}>You haven’t posted any rides yet</h2>
            <p style={emptyText}>Share your route and fill the empty seats in your car.</p>
            <Button icon={Plus} onClick={() => navigate("/create-ride")}>
              Create ride
            </Button>
          </Card>
        )}

        {!loading && visibleRides.map(ride => {

          const edit = editingRideData[ride.id] || {};
          const canEditSeats = ride.status === 0 || ride.status === 1;
          const requests = rideRequests[ride.id] || [];
          const departure = new Date(ride.departureTime);
          const notice = notices[ride.id];
          const externals = edit.externalPassengers ?? ride.externalPassengers ?? [];

          const members = [
            { id: me?.id ?? "me", name: me ? `${me.name} ${me.lastName}` : "You", url: me?.profilePictureUrl },
            ...requests.filter(r => r.status === 1).map(r => ({
              id: r.passengerId,
              name: `${r.passengerName} ${r.passengerLastName}`,
              url: r.passengerProfilePictureUrl
            }))
          ];

          return (
            <div key={ride.id} className="rf-search-layout" style={layout}>

              {/* LEFT — MANAGE THE RIDE */}

              <div style={mainColumn}>

                {notice && (
                  <div role={notice.type === "error" ? "alert" : "status"} style={notice.type === "error" ? errorBox : successBox}>
                    {notice.text}
                  </div>
                )}

                {/* POSTED RIDE */}
                <Card>
                  <div style={cardTop}>
                    <span style={eyebrow}>POSTED RIDE</span>
                    {ride.status === 1
                      ? <StatusBadge tone="success">Active · visible in search</StatusBadge>
                      : <StatusBadge tone="accent">Not published</StatusBadge>}
                  </div>

                  <div className="rf-route-row" style={routeRow}>
                    <div style={routeEnd}>
                      <div style={routeLabel}>FROM</div>
                      <div className="rf-city" style={cityName}>{ride.fromCityName}</div>
                    </div>
                    <div className="rf-route-line" style={routeLine}>
                      <span style={routeDot} />
                      <span style={routeConnector} />
                      <ArrowRight size={18} strokeWidth={1.5} color="var(--rf-coral)" />
                    </div>
                    <div style={routeEnd}>
                      <div style={routeLabel}>TO</div>
                      <div className="rf-city" style={cityName}>{ride.toCityName}</div>
                    </div>
                  </div>

                  <div style={fact}>
                    <div style={factLabel}>Departure</div>
                    <div style={factValue}>
                      {departure.toLocaleDateString()} · {departure.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}
                    </div>
                  </div>

                  {ride.status === 0 && (
                    <div style={publishBanner}>
                      <Megaphone size={18} strokeWidth={1.5} color="var(--rf-coral)" style={{ flexShrink: 0 }} />
                      <span style={{ flex: 1 }}>This ride isn’t visible in search yet. Publish it so passengers can request a seat.</span>
                      <Button onClick={() => handleActivate(ride.id)}>Publish ride</Button>
                    </div>
                  )}

                  {canEditSeats && (
                    <>
                      <div style={divider} />
                      <div className="rf-field-row" style={{ ...row, alignItems: "flex-end" }}>
                        <TextField
                          label="Free seats"
                          icon={Users}
                          type="number"
                          min="0"
                          max={LIMITS.seatsMax}
                          step="1"
                          value={editingSeats[ride.id] ?? ride.availableSeats}
                          onChange={(e) => handleSeatChange(ride.id, e.target.value)}
                        />
                        <Button variant="secondary" onClick={() => handleSeatSave(ride.id)}>
                          Save seat count
                        </Button>
                      </div>
                      <span style={mutedSmall}>Seats still free for new passengers (accepted passengers aren’t counted). Set 0 to stop new requests.</span>
                      {ride.waitlistCount > 0 && (
                        <span style={{ ...mutedSmall, color: "var(--rf-text-accent)", fontWeight: 700 }}>
                          {ride.waitlistCount} {ride.waitlistCount === 1 ? "person is" : "people are"} on the waiting list. Adding a seat lets them know right away.
                        </span>
                      )}
                    </>
                  )}
                </Card>

                {/* REQUESTS & PASSENGERS */}
                <Card>
                  <h2 style={cardTitle}>Requests &amp; passengers</h2>

                  {requests.length === 0 ? (
                    <p style={mutedText}>No requests yet. When passengers request a seat, you’ll see them here.</p>
                  ) : (
                    requests.map((req, i) => (
                      <div key={req.id} style={{ display: "flex", flexDirection: "column", gap: "18px" }}>
                        {i > 0 && <div style={divider} />}

                        <div style={requestRow}>
                          <div style={person} onClick={() => navigate(`/users/${req.passengerId}/reviews`)}>
                            <Avatar size={40} name={`${req.passengerName} ${req.passengerLastName}`} src={photo(req.passengerProfilePictureUrl)} />
                            <div>
                              <div style={strong}>{req.passengerName} {req.passengerLastName}</div>
                              <div style={subLine}>{req.status === 1 ? "Accepted passenger" : "Seat request"}</div>
                            </div>
                          </div>

                          <div style={requestActions}>
                            {req.status === 0 && (
                              <>
                                <Button variant="secondary" onClick={() => handleReject(req.id, ride.id)}>Reject</Button>
                                <Button icon={Check} onClick={() => handleAccept(req.id, ride.id)}>Accept</Button>
                              </>
                            )}

                            {req.status === 1 && (
                              <>
                                <StatusBadge tone="success">Accepted</StatusBadge>
                                <Button variant="danger" onClick={() => setConfirm({ type: "kick", ride, request: req })}>
                                  Remove passenger
                                </Button>
                              </>
                            )}

                            {req.status === 2 && <StatusBadge tone="danger">Rejected / removed</StatusBadge>}
                            {req.status === 3 && <StatusBadge tone="neutral">Cancelled</StatusBadge>}
                          </div>
                        </div>
                      </div>
                    ))
                  )}
                </Card>

                {/* VEHICLE & RIDE DETAILS */}
                <Card>
                  <h2 style={cardTitle}>Vehicle &amp; ride details</h2>

                  {cars.length > 0 && (
                    <TextField as="select" label="Use a saved car" value="" onChange={(e) => applySavedCar(ride.id, e.target.value)}>
                      <option value="">Choose a saved car…</option>
                      {cars.map(c => <option key={c.id} value={c.id}>{carLabel(c)}</option>)}
                    </TextField>
                  )}

                  <div className="rf-field-row" style={row}>
                    <TextField label="Car make" maxLength={LIMITS.carTextMax} error={rideFieldErrors[ride.id]?.carMake} value={edit.carMake ?? ride.carMake ?? ""} onChange={(e) => handleRideFieldChange(ride.id, "carMake", e.target.value)} />
                    <TextField label="Car model" maxLength={LIMITS.carTextMax} error={rideFieldErrors[ride.id]?.carModel} value={edit.carModel ?? ride.carModel ?? ""} onChange={(e) => handleRideFieldChange(ride.id, "carModel", e.target.value)} />
                  </div>

                  <div className="rf-field-row" style={row}>
                    <TextField label="Car year" type="number" min={LIMITS.carYearMin} max={new Date().getFullYear() + 1} step="1" error={rideFieldErrors[ride.id]?.carYear} value={edit.carYear ?? ride.carYear ?? ""} onChange={(e) => handleRideFieldChange(ride.id, "carYear", e.target.value)} />
                    <TextField label="Car color" maxLength={LIMITS.carColorMax} error={rideFieldErrors[ride.id]?.carColor} value={edit.carColor ?? ride.carColor ?? ""} onChange={(e) => handleRideFieldChange(ride.id, "carColor", e.target.value)} />
                  </div>

                  <div className="rf-field-row" style={row}>
                    <TextField label="License plate" maxLength={LIMITS.plateMax} error={rideFieldErrors[ride.id]?.licensePlate} value={edit.licensePlate ?? ride.licensePlate ?? ""} onChange={(e) => handleRideFieldChange(ride.id, "licensePlate", e.target.value)} />
                    <TextField label="Price per seat" type="number" min="1" max={LIMITS.priceMax} step="1" error={rideFieldErrors[ride.id]?.pricePerSeat} value={edit.pricePerSeat ?? ride.pricePerSeat ?? ""} onChange={(e) => handleRideFieldChange(ride.id, "pricePerSeat", e.target.value)} />
                  </div>

                  <label style={notesField}>
                    <span style={fieldLabel}>Ride notes · optional</span>
                    <textarea
                      className="rf-textarea"
                      placeholder="Update meeting point or trip information…"
                      value={edit.notes ?? ride.notes ?? ""}
                      onChange={(e) => handleRideFieldChange(ride.id, "notes", e.target.value)}
                      rows={3}
                      maxLength={LIMITS.notesMax}
                      style={textarea}
                    />
                    {rideFieldErrors[ride.id]?.notes && <span style={{ fontSize: "12px", color: "var(--rf-text-danger)" }}>{rideFieldErrors[ride.id].notes}</span>}
                  </label>
                </Card>

                {/* ADDITIONAL PASSENGERS */}
                <Card>
                  <div style={cardTop}>
                    <h2 style={cardTitle}>Additional passengers</h2>
                    <span style={stepLabel}>WITHOUT ACCOUNTS</span>
                  </div>

                  <p style={helperText}>Manage the people you’re bringing with you.</p>

                  {externals.map((p, i) => (
                    <div key={p.id} className="rf-field-row" style={{ ...row, alignItems: "flex-end" }}>
                      <TextField label="First name" maxLength={LIMITS.nameMax} error={rideFieldErrors[ride.id]?.[`${i}.name`]} value={p.name} onChange={(e) => updateExternalPassenger(ride.id, p.id, "name", e.target.value)} />
                      <TextField label="Last name" maxLength={LIMITS.nameMax} error={rideFieldErrors[ride.id]?.[`${i}.lastName`]} value={p.lastName} onChange={(e) => updateExternalPassenger(ride.id, p.id, "lastName", e.target.value)} />
                      <button type="button" className="rf-link" onClick={() => removeExternalPassenger(ride.id, p.id)} style={removeButton}>
                        Remove
                      </button>
                    </div>
                  ))}

                  <div style={actionRow}>
                    <Button variant="secondary" icon={Plus} disabled={externals.length >= LIMITS.externalPassengersMax} onClick={() => addExternalPassenger(ride.id)}>
                      Add passenger
                    </Button>
                    <Button icon={Check} onClick={() => saveDriverUpdate(ride)}>
                      Save ride info
                    </Button>
                  </div>
                  <span style={mutedSmall}>“Save ride info” saves the vehicle, price, notes and additional passengers.</span>
                </Card>

                {/* CLOSE OUT */}
                <Card>
                  <h2 style={cardTitle}>Close out this journey</h2>
                  <p style={helperText}>
                    {ride.status === 1
                      ? "Arrived safely? Complete your ride. If the trip can’t go ahead, cancel it and let your passengers know."
                      : "Plans changed before publishing? You can cancel this ride."}
                  </p>
                  <div style={{ display: "flex", flexWrap: "wrap", gap: "12px" }}>
                    {ride.status === 1 && (
                      <Button variant="dark" icon={Flag} onClick={() => setConfirm({ type: "complete", ride })}>
                        Complete ride
                      </Button>
                    )}
                    <Button variant="danger" onClick={() => setConfirm({ type: "cancel", ride })}>
                      Cancel ride
                    </Button>
                  </div>
                </Card>

              </div>

              {/* RIGHT — MAP & CHAT */}

              <div style={sideColumn}>

                <RouteMap from={ride.fromCityName} to={ride.toCityName} />

                {ride.status === 1 ? (
                  <GroupChat
                    members={members}
                    messages={messages[ride.id] || []}
                    myId={me?.id}
                    text={texts[ride.id]}
                    onTextChange={(value) => setTexts(prev => ({ ...prev, [ride.id]: value }))}
                    onSend={() => sendMessage(ride.id)}
                    unreadCount={unreadChats.byRide[ride.id] || 0}
                    onRead={() => markChatRead(ride.id)}
                  />
                ) : (
                  <div style={note}>
                    <Megaphone size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
                    <span>The group chat opens once your ride is published.</span>
                  </div>
                )}

                <div style={note}>
                  <Users size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
                  <span>Keep the group in the loop when you change your vehicle, available seats, or travel plans.</span>
                </div>

                <div style={hostCard}>
                  <h2 style={cardTitle}>A thoughtful host goes a long way.</h2>
                  <p style={helperText}>Confirm the meeting point. Introduce your passengers. Leave a little room for the unexpected.</p>
                  <span style={hostSignature}>GOOD JOURNEYS START WITH YOU.</span>
                </div>

              </div>

            </div>
          );
        })}

      </div>

      <ConfirmDialog
        open={dialog != null}
        title={dialog?.title}
        description={confirm?.type === "kick"
          ? `${confirm.request.passengerName} will lose their seat on this ride.`
          : dialog?.description}
        cancelLabel={dialog?.cancelLabel}
        confirmLabel={busy ? "Working…" : dialog?.confirmLabel}
        confirmVariant={dialog?.variant}
        busy={busy}
        onCancel={() => setConfirm(null)}
        onConfirm={runConfirmed}
      />
    </div>
  );
}


/* PAGE */

const background = {
  minHeight: "100%",
  background: "var(--rf-page)"
};

const page = {
  boxSizing: "border-box",
  maxWidth: "1440px",
  margin: "0 auto",
  padding: "40px 56px 72px",
  display: "flex",
  flexDirection: "column",
  gap: "32px",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const intro = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "flex-end",
  flexWrap: "wrap",
  gap: "16px"
};

const eyebrow = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1.8px",
  color: "var(--rf-text-accent)"
};

const pageTitle = {
  margin: "10px 0 0",
  fontFamily: "'Inter', var(--rf-font)",
  fontSize: "40px",
  fontWeight: 600,
  lineHeight: 1.1,
  color: "var(--rf-text)"
};

const pageSubtitle = {
  margin: "10px 0 0",
  fontSize: "16px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const layout = {
  display: "flex",
  alignItems: "flex-start",
  gap: "28px"
};

const mainColumn = {
  flex: 1,
  minWidth: 0,
  display: "flex",
  flexDirection: "column",
  gap: "24px"
};

const sideColumn = {
  width: "440px",
  flexShrink: 0,
  display: "flex",
  flexDirection: "column",
  gap: "20px"
};


/* CARDS */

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

const stepLabel = {
  fontSize: "11px",
  letterSpacing: "1px",
  color: "var(--rf-text-secondary)",
  whiteSpace: "nowrap"
};

const routeRow = {
  display: "flex",
  alignItems: "center",
  gap: "20px"
};

const routeEnd = {
  flex: 1,
  minWidth: 0
};

const routeLabel = {
  fontSize: "11px",
  color: "var(--rf-text-secondary)"
};

const cityName = {
  fontSize: "27px",
  fontWeight: 700,
  lineHeight: 1.45
};

const routeLine = {
  display: "flex",
  alignItems: "center",
  gap: "6px",
  width: "112px",
  flexShrink: 0
};

const routeDot = {
  width: "7px",
  height: "7px",
  flexShrink: 0,
  borderRadius: "50%",
  border: "1.5px solid var(--rf-coral)"
};

const routeConnector = {
  flex: 1,
  height: "2px",
  background: "var(--rf-coral)"
};

const fact = {
  display: "flex",
  flexDirection: "column",
  gap: "4px"
};

const factLabel = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const factValue = {
  fontSize: "15px",
  fontWeight: 700
};

const divider = {
  height: "1px",
  background: "var(--rf-border)"
};

const row = {
  display: "flex",
  gap: "16px"
};

const publishBanner = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px",
  padding: "14px 16px",
  borderRadius: "10px",
  background: "var(--rf-accent-soft)",
  fontSize: "13px",
  lineHeight: 1.45
};


/* REQUESTS */

const requestRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px"
};

const requestActions = {
  display: "flex",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "10px"
};

const person = {
  display: "flex",
  alignItems: "center",
  gap: "12px",
  cursor: "pointer"
};

const strong = {
  fontSize: "14px",
  fontWeight: 700
};

const subLine = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};


/* FORMS */

const notesField = {
  display: "flex",
  flexDirection: "column",
  gap: "8px"
};

const fieldLabel = {
  fontSize: "13px",
  fontWeight: 700,
  color: "var(--rf-text)"
};

const textarea = {
  boxSizing: "border-box",
  width: "100%",
  minHeight: "84px",
  padding: "12px 14px",
  resize: "vertical",
  background: "var(--rf-field)",
  border: "1px solid var(--rf-border)",
  borderRadius: "10px",
  outline: "none",
  fontFamily: "inherit",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const helperText = {
  margin: 0,
  fontSize: "13px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const removeButton = {
  flexShrink: 0,
  height: "48px",
  padding: "0 12px",
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "14px",
  fontWeight: 700,
  color: "var(--rf-text)",
  cursor: "pointer"
};

const actionRow = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px"
};


/* MESSAGES */

const successBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-success-soft)",
  color: "var(--rf-text-success)",
  fontSize: "13px",
  fontWeight: 700
};

const errorBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "13px",
  fontWeight: 700
};

const mutedText = {
  margin: 0,
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const mutedSmall = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};


/* EMPTY STATE */

const emptyState = {
  alignItems: "center",
  textAlign: "center",
  gap: "12px",
  padding: "40px 32px"
};

const emptyIcon = {
  width: "56px",
  height: "56px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "12px",
  background: "var(--rf-accent-soft)"
};

const emptyText = {
  margin: 0,
  maxWidth: "360px",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};


/* SIDE COLUMN */

const note = {
  display: "flex",
  gap: "12px",
  padding: "16px",
  borderRadius: "10px",
  background: "var(--rf-muted)",
  fontSize: "12px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};

const hostCard = {
  display: "flex",
  flexDirection: "column",
  gap: "14px",
  padding: "28px",
  borderRadius: "18px",
  background: "var(--rf-accent-soft)"
};

const hostSignature = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1px",
  color: "var(--rf-coral)"
};

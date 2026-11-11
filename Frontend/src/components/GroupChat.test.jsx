import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import GroupChat from "./GroupChat";

// The ride chat box. It only shows messages and reports what the user does (the page around it
// sends and loads messages), so it is tested on its own with plain props.

const messages = [
  { id: "m1", senderId: "u-marko", senderName: "Marko", text: "Leaving at 8" },
  { id: "m2", senderId: "u-ana", senderName: "Ana", text: "See you there" }
];

describe("GroupChat", () => {
  it("shows the messages and marks your own as You", () => {
    render(<GroupChat messages={messages} myId="u-ana" onTextChange={() => {}} onSend={() => {}} />);

    expect(screen.getByText("Leaving at 8")).toBeInTheDocument();
    expect(screen.getByText("Marko")).toBeInTheDocument();
    expect(screen.getByText("You")).toBeInTheDocument();
    expect(screen.queryByText("Ana")).not.toBeInTheDocument();
  });

  it("invites the group to say hi when there are no messages", () => {
    render(<GroupChat messages={[]} onTextChange={() => {}} onSend={() => {}} />);

    expect(screen.getByText("No messages yet. Say hi to your fellow travelers!")).toBeInTheDocument();
  });

  it("reports typing and sending", async () => {
    const user = userEvent.setup();
    const onTextChange = vi.fn();
    const onSend = vi.fn();
    render(<GroupChat messages={[]} text="" onTextChange={onTextChange} onSend={onSend} />);

    await user.type(screen.getByLabelText("Message"), "H");
    await user.click(screen.getByRole("button", { name: /send/i }));

    expect(onTextChange).toHaveBeenCalledWith("H");
    expect(onSend).toHaveBeenCalledTimes(1);
  });

  it("limits a message to 1000 characters like the server", () => {
    render(<GroupChat messages={[]} onTextChange={() => {}} onSend={() => {}} />);

    expect(screen.getByLabelText("Message")).toHaveAttribute("maxLength", "1000");
  });

  it("marks unread messages read after they have been on screen for a moment", () => {
    vi.useFakeTimers();
    const onRead = vi.fn();
    render(<GroupChat messages={messages} unreadCount={2} onRead={onRead} onTextChange={() => {}} onSend={() => {}} />);

    act(() => vi.advanceTimersByTime(1000));
    expect(onRead).not.toHaveBeenCalled();      // a glance doesn't count
    act(() => vi.advanceTimersByTime(300));
    expect(onRead).toHaveBeenCalledTimes(1);

    vi.useRealTimers();
  });

  it("doesn't mark anything read when nothing is unread", () => {
    vi.useFakeTimers();
    const onRead = vi.fn();
    render(<GroupChat messages={messages} unreadCount={0} onRead={onRead} onTextChange={() => {}} onSend={() => {}} />);

    act(() => vi.advanceTimersByTime(5000));
    expect(onRead).not.toHaveBeenCalled();

    vi.useRealTimers();
  });
});

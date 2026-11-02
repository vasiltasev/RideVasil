import StatusBadge from "../ui/StatusBadge";

// Active / Suspended / Deleted pill for a user
export default function UserStatusBadge({ user }) {
  if (user.isDeleted) return <StatusBadge tone="neutral">Deleted</StatusBadge>;
  if (user.isSuspended) return <StatusBadge tone="danger">Suspended</StatusBadge>;
  return <StatusBadge tone="success">Active</StatusBadge>;
}

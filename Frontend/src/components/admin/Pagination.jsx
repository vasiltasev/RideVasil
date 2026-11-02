import { ChevronLeft, ChevronRight } from "lucide-react";
import Button from "../ui/Button";

// "Showing 21–40 of 57" + previous / next
export default function Pagination({ page, pageSize, total, onPage }) {
  if (!total) return null;

  const from = (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, total);
  const lastPage = Math.max(1, Math.ceil(total / pageSize));

  return (
    <div style={bar}>
      <span style={text}>Showing {from}–{to} of {total}</span>
      <div style={buttons}>
        <Button variant="secondary" icon={ChevronLeft} disabled={page <= 1} onClick={() => onPage(page - 1)} style={small}>
          Previous
        </Button>
        <Button variant="secondary" disabled={page >= lastPage} onClick={() => onPage(page + 1)} style={small}>
          Next <ChevronRight size={16} strokeWidth={1.75} />
        </Button>
      </div>
    </div>
  );
}

const bar = {
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  flexWrap: "wrap",
  gap: "12px"
};

const text = {
  fontSize: "13px",
  color: "var(--rf-text-secondary)"
};

const buttons = {
  display: "flex",
  gap: "8px"
};

const small = {
  height: "38px",
  fontSize: "13px"
};

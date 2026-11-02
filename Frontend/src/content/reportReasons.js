// Reasons for reporting a user. The numbers must match RideVasil.Domain/Enums/ReportReason.
export const REPORT_REASONS = [
  { value: 0, label: "Unsafe driving", hint: "Speeding, phone use, drinking, or other dangerous behaviour." },
  { value: 1, label: "Harassment or inappropriate messages", hint: "Insults, threats, or unwanted messages in the chat or the car." },
  { value: 2, label: "No-show or last-minute cancellation", hint: "Didn't turn up, or cancelled right before departure." },
  { value: 3, label: "Fake profile", hint: "The photo, name or details don't seem to be real." },
  { value: 4, label: "Scam or payment problem", hint: "Asked for money outside the agreed price, or another scam." },
  { value: 5, label: "Something else", hint: "Tell us what happened below." }
];

export const OTHER_REASON = 5;

export const reasonLabel = (value) => REPORT_REASONS.find(r => r.value === value)?.label ?? "Unknown";

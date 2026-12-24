import i18n from "../i18n";

// Reasons for reporting a user, in the order of RideVasil.Domain/Enums/ReportReason (0, 1, 2...).
// The texts are in src/i18n under "reportReasons".
export const REPORT_REASONS = ["unsafeDriving", "harassment", "noShow", "fakeProfile", "scam", "other"]
  .map((key, value) => ({ value, key }));

export const OTHER_REASON = 5;

// for the admin panel, which is always in English
export const reasonLabel = (value) => {
  const reason = REPORT_REASONS.find(r => r.value === value);
  return reason ? i18n.getFixedT("en")(`reportReasons.${reason.key}.label`) : i18n.t("common.unknown");
};

import { useTranslation } from "react-i18next";

// small credit line in the top left corner of the login and search pages
export default function MadeBy({ style }) {
  const { t } = useTranslation();
  return <div className="rf-made-by" style={style}>{t("common.madeBy")}</div>;
}

import { useEffect, useState } from "react";
import api from "../../api/axios";
import { errorMessage } from "./adminFormat";

// Loads `url` (with query `params`) and reloads it whenever they change or reload() is called.
// loading is true until the data for the current url/params has arrived; the previous data
// stays visible meanwhile.
export function useAdminFetch(url, params = {}) {
  const key = JSON.stringify([url, params]);
  const [state, setState] = useState({ key: null, data: null, error: "" });
  const [reloadCount, setReloadCount] = useState(0);

  useEffect(() => {
    let cancelled = false;
    const [requestUrl, requestParams] = JSON.parse(key);

    api.get(requestUrl, { params: requestParams })
      .then(res => {
        if (!cancelled) setState({ key, data: res.data, error: "" });
      })
      .catch(err => {
        if (!cancelled) setState({ key, data: null, error: errorMessage(err, "Could not load the data.") });
      });

    return () => {
      cancelled = true;
    };
  }, [key, reloadCount]);

  return {
    data: state.data,
    error: state.error,
    loading: state.key !== key,
    reload: () => setReloadCount(c => c + 1)
  };
}

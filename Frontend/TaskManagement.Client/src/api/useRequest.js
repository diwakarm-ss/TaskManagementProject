import { useEffect, useState } from "react";
import api from "./axiosInstance";

export function errorMessage(error) {
  if (error.accessDenied) return "";
  const data = error.response?.data;
  const details = Object.values(data?.errors ?? {}).flat().join(" ");
  return details || data?.detail || data?.title ||
    (typeof data === "string" && data) || "The request could not be completed.";
}

export function useRequest(url, params, revision = 0) {
  const query = new URLSearchParams(Object.entries(params ?? {}).filter(([, value]) => value !== ""));
  const endpoint = url && (query.size ? `${url}?${query}` : url);
  const [result, setResult] = useState(null);

  useEffect(() => {
    if (!endpoint) return;
    const controller = new AbortController();
    api.get(endpoint, { signal: controller.signal }).then(
      ({ data }) => {
        if (!controller.signal.aborted) setResult({ endpoint, revision, data });
      },
      (error) => {
        if (!controller.signal.aborted) setResult({ endpoint, revision, error: errorMessage(error) });
      }
    );
    return () => controller.abort();
  }, [endpoint, revision]);

  return result?.endpoint === endpoint && result?.revision === revision
    ? result : { loading: Boolean(endpoint) };
}

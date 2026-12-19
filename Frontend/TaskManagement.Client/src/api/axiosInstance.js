import axios from "axios";

const baseURL = import.meta.env.VITE_API_BASE_URL || "http://localhost:5069/api";
const axiosInstance = axios.create({ baseURL });
const authClient = axios.create({ baseURL });
const sessionKey = "taskManagement.session";
let refreshJob;
let sessionVersion = 0;
let accessDeniedHandler;

export function registerAccessDeniedHandler(handler) {
  accessDeniedHandler = handler;
  return () => {
    if (accessDeniedHandler === handler) accessDeniedHandler = undefined;
  };
}

export function readSession() {
  try {
    return JSON.parse(localStorage.getItem(sessionKey)) ?? {
      token: localStorage.getItem("accessToken"),
      refreshToken: localStorage.getItem("refreshToken"),
    };
  } catch {
    return {};
  }
}

function storeSession(session) {
  localStorage.removeItem("accessToken");
  localStorage.removeItem("refreshToken");
  if (session) localStorage.setItem(sessionKey, JSON.stringify(session));
  else localStorage.removeItem(sessionKey);
  window.dispatchEvent(new Event("taskmanagement-session"));
}

export function startSession(token, refreshToken) {
  sessionVersion += 1;
  storeSession({ token, refreshToken });
}

export async function endSession() {
  const { refreshToken } = readSession();
  const pending = refreshJob?.version === sessionVersion ? refreshJob.promise : null;
  sessionVersion += 1;
  storeSession(null);
  const rotated = await pending?.catch(() => null);
  const token = rotated?.refreshToken ?? refreshToken;
  if (token) await authClient.post("/auth/logout", { refreshToken: token }).catch(() => {});
}

axiosInstance.interceptors.request.use((config) => {
  config.sessionVersion ??= sessionVersion;
  const { token } = readSession();
  if (token && !config.url?.startsWith("/auth/login")) config.headers.set("Authorization", `Bearer ${token}`);
  return config;
});

axiosInstance.interceptors.response.use(undefined, async (error) => {
  const request = error.config;
  if (!request || request.url?.startsWith("/auth/login") ||
      request.sessionVersion !== sessionVersion) throw error;

  const session = readSession();
  if (error.response?.status === 403 && session.token && accessDeniedHandler) {
    error.accessDenied = true;
    accessDeniedHandler();
    throw error;
  }

  if (error.response?.status !== 401) throw error;

  if (request._retry || !session.refreshToken) {
    sessionVersion += 1;
    storeSession(null);
    throw error;
  }

  request._retry = true;
  if (session.token && request.headers.get("Authorization") !== `Bearer ${session.token}`) {
    return axiosInstance(request);
  }

  const version = sessionVersion;
  if (refreshJob?.version !== version) {
    const pending = authClient.post("/auth/refresh", { refreshToken: session.refreshToken })
      .then(({ data }) => {
        if (version === sessionVersion && readSession().refreshToken === session.refreshToken) {
          storeSession({ token: data.token, refreshToken: data.refreshToken });
        }
        return data;
      })
      .finally(() => {
        if (refreshJob?.promise === pending) refreshJob = undefined;
      });
    refreshJob = { version, promise: pending };
  }

  try {
    await refreshJob.promise;
  } catch (failure) {
    if (version === sessionVersion && readSession().refreshToken === session.refreshToken) {
      sessionVersion += 1;
      storeSession(null);
    }
    throw failure;
  }
  if (version !== sessionVersion) throw error;
  return axiosInstance(request);
});

export default axiosInstance;

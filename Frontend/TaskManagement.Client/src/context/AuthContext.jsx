import { useEffect, useState } from "react";
import { endSession, readSession, startSession } from "../api/axiosInstance";
import { AuthContext } from "./useAuth";

function readClaims(token) {
  try {
    const payload = token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
    return JSON.parse(new TextDecoder().decode(Uint8Array.from(atob(payload), (value) => value.charCodeAt(0))));
  } catch {
    return {};
  }
}

export function AuthProvider({ children }) {
  const [accessToken, setAccessToken] = useState(() => readSession().token);

  useEffect(() => {
    const sync = () => setAccessToken(readSession().token);
    window.addEventListener("taskmanagement-session", sync);
    window.addEventListener("storage", sync);
    return () => {
      window.removeEventListener("taskmanagement-session", sync);
      window.removeEventListener("storage", sync);
    };
  }, []);

  const claims = readClaims(accessToken);
  const roles = [claims.role ?? claims["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] ?? []].flat();
  const isAdmin = roles.includes("Admin");
  const canManage = isAdmin || roles.includes("ProjectManager");

  return (
    <AuthContext.Provider value={{
      accessToken,
      login: startSession,
      logout: endSession,
      isAdmin,
      canManage,
      isMember: roles.includes("Member") && !canManage,
      teamMemberId: Number(claims.teamMemberId) || null,
    }}>
      {children}
    </AuthContext.Provider>
  );
}

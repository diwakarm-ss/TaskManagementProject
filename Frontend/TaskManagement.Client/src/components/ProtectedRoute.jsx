
import { Navigate } from "react-router-dom";
import { useAuth } from "../context/useAuth";

function ProtectedRoute({ children, adminOnly = false }) {
  const { accessToken, isAdmin } = useAuth();

  if (!accessToken) {
    return <Navigate to="/login" replace />;
  }

  return adminOnly && !isAdmin ? <Navigate to="/access-denied" replace /> : children;
}

export default ProtectedRoute;

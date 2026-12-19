
import { useLayoutEffect } from "react";
import { BrowserRouter, Routes, Route, Navigate, useLocation, useNavigate } from "react-router-dom";

import { registerAccessDeniedHandler } from "./api/axiosInstance";
import AccessDenied from "./pages/AccessDenied";
import Login from "./pages/Login";
import Dashboard from "./pages/Dashboard";
import Projects from "./pages/Projects";
import ProjectDetails from "./pages/ProjectDetails";
import TeamMembers from "./pages/TeamMembers";
import WorkItems from "./pages/WorkItems";
import RegisterUser from "./pages/RegisterUser";
import "bootstrap/dist/css/bootstrap.min.css";
import ProtectedRoute from "./components/ProtectedRoute";

function AccessDeniedRedirect() {
  const { pathname } = useLocation();
  const navigate = useNavigate();

  useLayoutEffect(() => {
    let redirected = pathname === "/access-denied";
    return registerAccessDeniedHandler(() => {
      if (redirected) return;
      redirected = true;
      navigate("/access-denied", { replace: true });
    });
  }, [navigate, pathname]);

  return null;
}

function App() {
  return (
    <BrowserRouter>
      <AccessDeniedRedirect />
      <Routes>
        <Route path="/" element={<Navigate to="/dashboard" replace />} />

        <Route path="/login" element={<Login />} />
        <Route path="/access-denied" element={<AccessDenied />} />

        <Route
          path="/register-user"
          element={<ProtectedRoute adminOnly><RegisterUser /></ProtectedRoute>}
        />

        <Route
          path="/dashboard"
          element={<ProtectedRoute><Dashboard /></ProtectedRoute>}
        />

        <Route
          path="/projects"
          element={<ProtectedRoute><Projects /></ProtectedRoute>}
        />

        <Route
          path="/projects/:id"
          element={<ProtectedRoute><ProjectDetails /></ProtectedRoute>}
        />

        <Route
          path="/team-members"
          element={<ProtectedRoute adminOnly><TeamMembers /></ProtectedRoute>}
        />

        <Route
          path="/work-items"
          element={<ProtectedRoute><WorkItems /></ProtectedRoute>}
        />
      </Routes>
    </BrowserRouter>
  );
}

export default App;

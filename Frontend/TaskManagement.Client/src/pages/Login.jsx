import { useState } from "react";
import axiosInstance from "../api/axiosInstance";
import { useAuth } from "../context/useAuth";
import { Navigate, useNavigate } from "react-router-dom";

function Login() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");

  const [pending, setPending] = useState(false);
  const { accessToken, login } = useAuth();
  const navigate = useNavigate();

  const handleLogin = async (e) => {
    e.preventDefault();
    setError("");
    setPending(true);

    try {
      const response = await axiosInstance.post("/auth/login", {
        email,
        password,
      });

      login(response.data.token, response.data.refreshToken);
      navigate("/dashboard");
    } catch (error) {
      setError(
        error.response?.data?.detail || "Unable to sign in. Try again."
      );
    } finally {
      setPending(false);
    }
  };

  if (accessToken) return <Navigate to="/dashboard" replace />;

  return (
    <div className="container mt-5">
      <div className="card p-4 mx-auto" style={{ maxWidth: "400px" }}>
        <h2 className="text-center mb-4">Login</h2>

        <form onSubmit={handleLogin}>
          <div className="mb-3">
            <label className="form-label" htmlFor="login-email">Email</label>
            <input
              id="login-email" autoComplete="username" type="email"
              className="form-control"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />
          </div>

          <div className="mb-3">
            <label className="form-label" htmlFor="login-password">Password</label>
            <input
              id="login-password" autoComplete="current-password" type="password"
              className="form-control"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              required
            />
          </div>

          {error && <p role="alert" className="text-danger">{error}</p>}

          <button disabled={pending} type="submit" className="btn btn-primary w-100">
            {pending ? "Signing in..." : "Login"}
          </button>
        </form>
      </div>
    </div>
  );
}

export default Login;
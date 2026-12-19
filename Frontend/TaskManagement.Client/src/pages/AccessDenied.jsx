import { Link } from "react-router-dom";

export default function AccessDenied() {
  return (
    <main className="container py-5">
      <div className="card mx-auto p-4 text-center" style={{ maxWidth: "28rem" }}>
        <h1 className="h2">Access Denied</h1>
        <p className="fw-semibold text-danger">403 – Forbidden</p>
        <p>You don't have permission to access this page.</p>
        <Link to="/dashboard" className="btn btn-primary align-self-center">
          Back to Dashboard
        </Link>
      </div>
    </main>
  );
}

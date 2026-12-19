import { useAuth } from "../context/useAuth";

function Navbar() {
  const { logout } = useAuth();
  return (
    <header className="navbar">
      <h2>Task Management System</h2>
      <div className="navbar-user">
        <button type="button" onClick={logout}>Logout</button>
      </div>
    </header>
  );
}

export default Navbar;


import { NavLink } from "react-router-dom";

import { useAuth } from '../context/useAuth';

function Sidebar() {
  const { isAdmin } = useAuth();
  return (
    <div className="sidebar">
      <h2>Task Management</h2>

      <nav>
        <NavLink to="/dashboard">Dashboard</NavLink>
        <NavLink to="/projects">Projects</NavLink>
        {isAdmin && <NavLink to="/team-members">Team Members</NavLink>}
        <NavLink to="/work-items">Work Items</NavLink>
      </nav>
    </div>
  );
}

export default Sidebar;

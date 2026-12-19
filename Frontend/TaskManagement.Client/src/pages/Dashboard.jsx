import { Link } from "react-router-dom";
import MainLayout from "../components/MainLayout";
import { RequestState } from "../components/ListControls";
import { useRequest } from "../api/useRequest";
import { useAuth } from "../context/useAuth";
import "../styles/Dashboard.css";

export default function Dashboard() {
  const { isAdmin, isMember } = useAuth();
  const projects = useRequest(isMember ? null : "/projects", { pageSize: 1 });
  const workItems = useRequest("/workitems", { pageSize: 1 });
  const teamMembers = useRequest(isAdmin ? "/teammembers" : null, { pageSize: 1 });
  const memberEndpoint = isMember ? "/workitems" : null;
  const pending = useRequest(memberEndpoint, { pageSize: 1, status: "pending" });
  const inProgress = useRequest(memberEndpoint, { pageSize: 1, status: "inprogress" });
  const completed = useRequest(memberEndpoint, { pageSize: 1, status: "completed" });
  const counts = isMember
    ? [["My Work Items", workItems], ["Pending", pending], ["In Progress", inProgress], ["Completed", completed]]
    : [["Projects", projects], ["Work Items", workItems]];
  if (isAdmin) counts.push(["Team Members", teamMembers]);

  return (
    <MainLayout>
      <div className="dashboard">
        <h1>Dashboard</h1>
        {isAdmin && <Link to="/register-user" className="btn btn-primary mb-3">Register User</Link>}
        <div className="dashboard-grid">
          {counts.map(([label, result]) => (
            <div className="dashboard-card" key={label}>
              <h2 className="h4">{label}</h2>
              <RequestState result={result}><p>{result.data?.totalCount}</p></RequestState>
            </div>
          ))}
        </div>
      </div>
    </MainLayout>
  );
}

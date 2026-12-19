import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import MainLayout from "../components/MainLayout";
import { RequestState } from "../components/ListControls";
import RecordForm, { Field } from "../components/RecordForm";
import api from "../api/axiosInstance";
import { errorMessage } from "../api/useRequest";
import { useMutation } from "../api/useMutation";

function useDirectory(endpoint) {
  const [result, setResult] = useState({ loading: true });

  useEffect(() => {
    if (!endpoint) return;
    const controller = new AbortController();

    async function load() {
      const items = [];
      try {
        let pageNumber = 1;
        let totalPages;
        do {
          const { data } = await api.get(endpoint, {
            params: { pageNumber, pageSize: 100, sortBy: "name" },
            signal: controller.signal,
          });
          items.push(...data.items);
          totalPages = data.totalPages;
          pageNumber += 1;
        } while (pageNumber <= totalPages);

        if (!controller.signal.aborted) setResult({ data: items });
      } catch (error) {
        if (!controller.signal.aborted) setResult({ error: errorMessage(error) });
      }
    }

    load();
    return () => controller.abort();
  }, [endpoint]);

  return result;
}

function AssignProjects({ teamMemberId }) {
  const projects = useDirectory("/projects");
  const [selected, setSelected] = useState([]);
  const [assigned, setAssigned] = useState([]);
  const [pending, setPending] = useState(false);
  const [errors, setErrors] = useState([]);

  async function assign(event) {
    event.preventDefault();
    setPending(true);
    setErrors([]);
    const results = await Promise.allSettled(
      selected.map((id) => api.put(`/projects/${id}/members/${teamMemberId}`)),
    );
    const saved = selected.filter((_, index) => results[index].status === "fulfilled");
    setAssigned([...assigned, ...saved]);
    setSelected(selected.filter((id) => !saved.includes(id)));
    setErrors(results.flatMap((result, index) => result.status === "rejected"
      ? [`${projects.data.find(({ id }) => id === selected[index]).name}: ${errorMessage(result.reason)}`]
      : []));
    setPending(false);
  }

  return (
    <>
      <p role="status">ProjectManager account created.</p>
      <RequestState result={projects} empty={!projects.data?.length}>
        <form className="card p-3 my-3" onSubmit={assign}>
          <fieldset disabled={pending}>
            <legend className="h5">Assign projects</legend>
            {projects.data?.map(({ id, name }) => (
              <label className="form-check" key={id}>
                <input className="form-check-input" type="checkbox"
                  checked={selected.includes(id) || assigned.includes(id)} disabled={assigned.includes(id)}
                  onChange={(event) => setSelected(event.target.checked
                    ? [...selected, id] : selected.filter((projectId) => projectId !== id))} />
                {name} (ID {id}){assigned.includes(id) && " — assigned"}
              </label>
            ))}
            <button className="btn btn-primary mt-3" disabled={!selected.length}>
              {pending ? "Saving..." : "Assign selected projects"}
            </button>
          </fieldset>
          {errors.map((error, index) => <p className="text-danger mt-2 mb-0" role="alert" key={index}>{error}</p>)}
        </form>
      </RequestState>
    </>
  );
}

export default function RegisterUser() {
  const navigate = useNavigate();
  const members = useDirectory("/teammembers");
  const [registered, setRegistered] = useState(null);
  const [teamMemberId, setTeamMemberId] = useState("");
  const [email, setEmail] = useState("");
  const [role, setRole] = useState("Member");
  const mutation = useMutation(() => setRegistered({ teamMemberId, role }));

  return (
    <MainLayout>
      <Link to="/dashboard">Back to Dashboard</Link>
      <h1>Register User</h1>
      {registered?.role === "ProjectManager" && <AssignProjects teamMemberId={registered.teamMemberId} />}
      {registered?.role === "Member" && <p role="status">Member account created.</p>}
      {!registered && (
        <RequestState result={members} empty={!members.data?.length}>
          <RecordForm heading="Create user account" {...mutation} onCancel={() => navigate("/dashboard")}
            onSubmit={(event) => {
              event.preventDefault();
              mutation.save("post", "/auth/register", {
                teamMemberId: Number(teamMemberId),
                email: email.trim(),
                password: new FormData(event.currentTarget).get("password"),
                role,
              });
            }}>
            <Field label="Team member" required value={teamMemberId}
              options={[["", "Select a team member"], ...(members.data ?? []).map(({ id, name }) => [id, `${name} (ID ${id})`])]}
              onChange={(event) => {
                setTeamMemberId(event.target.value);
                setEmail(members.data.find(({ id }) => id === Number(event.target.value))?.email ?? "");
              }} />
            <Field label="Email" type="email" required autoComplete="email" value={email}
              onChange={(event) => setEmail(event.target.value)} />
            <Field label="Password" name="password" type="password" autoComplete="new-password" minLength={6} required />
            <Field label="Role" value={role} options={[["Member", "Member"], ["ProjectManager", "ProjectManager"]]}
              onChange={(event) => setRole(event.target.value)} />
          </RecordForm>
        </RequestState>
      )}
    </MainLayout>
  );
}

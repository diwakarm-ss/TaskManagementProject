import { useState } from "react";
import MainLayout from "../components/MainLayout";
import { Pagination, RequestState } from "../components/ListControls";
import RecordForm, { Field } from "../components/RecordForm";
import { useMutation } from "../api/useMutation";
import { useRequest } from "../api/useRequest";

export default function TeamMembers() {
  const [search, setSearch] = useState("");
  const [descending, setDescending] = useState(false);
  const [registering, setRegistering] = useState(null);
  const [accountCreated, setAccountCreated] = useState(false);
  const [page, setPage] = useState(1);
  const [editing, setEditing] = useState(null);
  const [revision, setRevision] = useState(0);
  const result = useRequest("/teammembers", { pageNumber: page, search, sortBy: "name", descending }, revision);
  const mutation = useMutation(() => {
    setEditing(null);
    if (result.data?.items.length === 1 && page > 1) setPage(page - 1);
    setRevision(revision + 1);
  });

  const registration = useMutation(() => {
    setRegistering(null);
    setAccountCreated(true);
  });

  return (
    <MainLayout>
      <h1>Team Members</h1>
      <button className="btn btn-primary mb-3" onClick={() => setEditing({})}>Add team member</button>
      <div className="d-flex flex-wrap gap-3">
        <Field label="Search team members" type="search" value={search} onChange={(event) => {
          setSearch(event.target.value);
          setPage(1);
        }} />
        <Field label="Sort team members" value={String(descending)} options={[["false", "Name A to Z"], ["true", "Name Z to A"]]}
          onChange={(event) => {
            setDescending(event.target.value === "true");
            setPage(1);
          }} />
      </div>
      {accountCreated && <p role="status">Account created.</p>}
      {registering && (
        <RecordForm key={registering.id} heading={`Create account for ${registering.name}`}
          {...registration} onCancel={() => setRegistering(null)} onSubmit={(event) => {
            event.preventDefault();
            const form = new FormData(event.currentTarget);
            registration.save("post", "/auth/register", {
              email: registering.email,
              teamMemberId: registering.id,
              password: form.get("password"),
              role: form.get("role"),
            });
          }}>
          <Field label="Password" name="password" type="password" autoComplete="new-password" minLength={6} required />
          <Field label="Role" name="role" options={[["Member", "Member"], ["ProjectManager", "Project Manager"]]} />
        </RecordForm>
      )}
      {editing && (
        <RecordForm key={editing.id ?? "new"} heading={editing.id ? "Edit team member" : "Add team member"}
          {...mutation} onCancel={() => setEditing(null)} onSubmit={(event) => {
            event.preventDefault();
            const form = new FormData(event.currentTarget);
            mutation.save(editing.id ? "put" : "post", editing.id ? `/teammembers/${editing.id}` : "/teammembers", {
              name: form.get("name").trim(), email: form.get("email").trim(),
            });
          }}>
          <Field label="Name" name="name" required pattern=".*\S.*" maxLength={100} defaultValue={editing.name} />
          <Field label="Email" name="email" type="email" required defaultValue={editing.email} />
        </RecordForm>
      )}
      {!editing && mutation.error && <p role="alert" className="text-danger">{mutation.error}</p>}
      <RequestState result={result} empty={!result.data?.items.length}>
        <ul className="list-group">
          {result.data?.items.map((member) => (
            <li key={member.id} className="list-group-item d-flex flex-wrap gap-2 align-items-center">
              <span className="me-auto">{member.name} ({member.email}) · ID {member.id}</span>
              <button className="btn btn-outline-secondary" onClick={() => {
                setAccountCreated(false);
                setRegistering(member);
              }}>Create account</button>
              <button className="btn btn-outline-primary" onClick={() => setEditing(member)}>Edit</button>
              <button className="btn btn-outline-danger" disabled={mutation.pending} onClick={() => {
                if (window.confirm(`Delete ${member.name}?`)) mutation.save("delete", `/teammembers/${member.id}`);
              }}>Delete</button>
            </li>
          ))}
        </ul>
      </RequestState>
      <Pagination data={result.data} page={page} setPage={setPage} />
    </MainLayout>
  );
}

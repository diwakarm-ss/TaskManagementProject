import { useState } from "react";
import { Link } from "react-router-dom";
import MainLayout from "../components/MainLayout";
import { Pagination, RequestState } from "../components/ListControls";
import RecordForm, { Field } from "../components/RecordForm";
import { useMutation } from "../api/useMutation";
import { useRequest } from "../api/useRequest";
import { useAuth } from "../context/useAuth";

export function ProjectForm({ project, onCancel, onSaved }) {
  const mutation = useMutation(onSaved);
  return (
    <RecordForm heading={project ? "Edit project" : "Create project"} {...mutation} onCancel={onCancel}
      onSubmit={(event) => {
        event.preventDefault();
        const form = new FormData(event.currentTarget);
        mutation.save(project ? "put" : "post", project ? `/projects/${project.id}` : "/projects", {
          name: form.get("name").trim(),
          description: form.get("description").trim() || null,
        });
      }}>
      <Field label="Name" name="name" required maxLength={100} pattern=".*\S.*" defaultValue={project?.name} />
      <Field label="Description" name="description" multiline maxLength={1000} defaultValue={project?.description} />
    </RecordForm>
  );
}

export default function Projects() {
  const { isAdmin } = useAuth();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [sort, setSort] = useState("id:asc");
  const [creating, setCreating] = useState(false);
  const [revision, setRevision] = useState(0);
  const [sortBy, sortDirection] = sort.split(":");
  const result = useRequest("/projects", { pageNumber: page, search, sortBy, sortDirection }, revision);

  return (
    <MainLayout>
      <h1>Projects</h1>
      {isAdmin && <button className="btn btn-primary mb-3" onClick={() => setCreating(true)}>Create project</button>}
      {creating && <ProjectForm onCancel={() => setCreating(false)} onSaved={() => {
        setCreating(false);
        setPage(1);
        setRevision(revision + 1);
      }} />}
      <div className="d-flex flex-wrap gap-3">
        <Field label="Search projects" type="search" value={search} onChange={(event) => {
          setSearch(event.target.value);
          setPage(1);
        }} />
        <Field label="Sort projects" value={sort} onChange={(event) => {
          setSort(event.target.value);
          setPage(1);
        }} options={[["id:asc", "Project ID"], ["name:asc", "Name A–Z"], ["name:desc", "Name Z–A"], ["createdat:desc", "Newest"]]} />
      </div>
      <RequestState result={result} empty={!result.data?.items.length}>
        <ul className="list-group">
          {result.data?.items.map((project) => (
            <li className="list-group-item" key={project.id}>
              <Link to={`/projects/${project.id}`}>{project.name}</Link>
              {project.description && <p className="mb-0">{project.description}</p>}
            </li>
          ))}
        </ul>
      </RequestState>
      <Pagination data={result.data} page={page} setPage={setPage} />
    </MainLayout>
  );
}

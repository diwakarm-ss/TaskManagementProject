import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import MainLayout from "../components/MainLayout";
import { RequestState } from "../components/ListControls";
import RecordForm, { Field } from "../components/RecordForm";
import { useMutation } from "../api/useMutation";
import { useRequest } from "../api/useRequest";
import { useAuth } from "../context/useAuth";
import { ProjectForm } from "./Projects";
import { WorkItemList } from "./WorkItems";

function ProjectMembers({ endpoint, result, onSaved }) {
    const { isAdmin } = useAuth();
    const [adding, setAdding] = useState(false);
    const mutation = useMutation(() => {
        setAdding(false);
        onSaved();
    });
    return (
        <section className="my-4">
            <h2 className="h4">Project Members</h2>
            {isAdmin && <button className="btn btn-outline-primary mb-2" onClick={() => setAdding(true)}>Add project member</button>}
            {adding && (
                <RecordForm heading="Add project member" {...mutation} onCancel={() => setAdding(false)}
                    onSubmit={(event) => {
                        event.preventDefault();
                        const id = new FormData(event.currentTarget).get("memberId");
                        mutation.save("put", `${endpoint}/members/${id}`);
                    }}>
                    <Field label="Team member ID" name="memberId" type="number" min={1} max={2147483647} required />
                </RecordForm>
            )}
            {!adding && mutation.error && <p role="alert" className="text-danger">{mutation.error}</p>}
            <RequestState result={result} empty={!result.data?.length}>
                <ul className="list-group">
                    {result.data?.map((member) => (
                        <li className="list-group-item d-flex align-items-center gap-2" key={member.teamMemberId}>
                            <span className="me-auto">{member.name} ({member.role})</span>
                            {isAdmin && <button className="btn btn-sm btn-outline-danger" disabled={mutation.pending} onClick={() => {
                                if (window.confirm(`Remove ${member.name} from this project?`)) {
                                    mutation.save("delete", `${endpoint}/members/${member.teamMemberId}`);
                                }
                            }}>Remove</button>}
                        </li>
                    ))}
                </ul>
            </RequestState>
        </section>
    );
}

function Details({ id }) {
    const { canManage, isAdmin } = useAuth();
    const navigate = useNavigate();
    const endpoint = `/projects/${id}`;
    const [editing, setEditing] = useState(false);
    const [revision, setRevision] = useState(0);
    const [summaryRevision, setSummaryRevision] = useState(0);
    const result = useRequest(endpoint, undefined, revision);
    const summary = useRequest(`${endpoint}/summary`, undefined, summaryRevision);
    const members = useRequest(`${endpoint}/members`, undefined, revision);
    const deletion = useMutation(() => navigate("/projects"));
    const project = result.data;
    return (
        <MainLayout>
            <Link to="/projects">Back to Projects</Link>
            <RequestState result={result}>
                {project && (
                    <>
                        <h1>{project.name}</h1>
                        {project.description && <p>{project.description}</p>}
                        <div className="d-flex gap-2">
                            {canManage && <button className="btn btn-outline-primary" onClick={() => setEditing(true)}>Edit project</button>}
                            {isAdmin && <button className="btn btn-outline-danger" disabled={deletion.pending} onClick={() => {
                                if (window.confirm(`Delete ${project.name} and all of its work items?`)) deletion.save("delete", endpoint);
                            }}>Delete project</button>}
                        </div>
                        {deletion.error && <p role="alert" className="text-danger">{deletion.error}</p>}
                        {editing && <ProjectForm project={project} onCancel={() => setEditing(false)} onSaved={() => {
                            setEditing(false);
                            setRevision(revision + 1);
                        }} />}
                        <section className="my-4">
                            <h2 className="h4">Summary</h2>
                            <RequestState result={summary}>
                                {summary.data && <dl className="d-flex flex-wrap gap-4">
                                    {[["Total", "total"], ["Pending", "pending"], ["In progress", "inProgress"],
                                    ["Completed", "completed"], ["Overdue", "overdue"]].map(([label, key]) => (
                                        <div key={key}><dt>{label}</dt><dd>{summary.data[key]}</dd></div>
                                    ))}
                                </dl>}
                            </RequestState>
                        </section>
                        <ProjectMembers endpoint={endpoint} result={members} onSaved={() => setRevision(revision + 1)} />
                        <WorkItemList projectId={id} onChanged={() => setSummaryRevision(summaryRevision + 1)} />
                    </>
                )}
            </RequestState>
        </MainLayout>
    );
}

export default function ProjectDetails() {
    const { id } = useParams();
    return <Details key={id} id={id} />;
}

import { useId, useState } from "react";
import { Link } from "react-router-dom";
import MainLayout from "../components/MainLayout";
import { Pagination, RequestState } from "../components/ListControls";
import RecordForm, { Field } from "../components/RecordForm";
import { useMutation } from "../api/useMutation";
import { useRequest } from "../api/useRequest";
import { useAuth } from "../context/useAuth";

const statuses = [["pending", "Pending"], ["inprogress", "In progress"], ["completed", "Completed"]];
const priorities = [["low", "Low"], ["medium", "Medium"], ["high", "High"]];
const sortOptions = [
    ["createdat:desc", "Newest"], ["createdat:asc", "Oldest"],
    ["title:asc", "A to Z"], ["title:desc", "Z to A"],
    ["priority:desc", "High Priority"],
    ["duedate:asc", "Low Due Date"], ["duedate:desc", "High Due Date"],
    ["status:asc", "Status"],
];
const blankFilters = {
    search: "", status: "", priority: "", assignedToId: "", dueDateFrom: "",
    dueDateTo: "", projectId: "", sort: "createdat:desc",
};

function ProjectInput({ value, onChange, required }) {
    const listId = useId();
    const result = useRequest("/projects", { pageSize: 100 });
    return (
        <>
            <Field label="Project ID" type="number" min={1} max={2147483647}
                list={listId} value={value} onChange={onChange} required={required} />
            <datalist id={listId}>
                {result.data?.items.map(({ id, name }) => <option key={id} value={id}>{name}</option>)}
            </datalist>
        </>
    );
}

function AssigneeInput({ projectId, value, onChange, filtering }) {
    const listId = useId();
    const { isAdmin } = useAuth();
    const roster = useRequest(projectId ? `/projects/${projectId}/members` : null);
    const directory = useRequest(isAdmin ? "/teammembers" : null, { pageSize: 100 });
    return (
        <div>
            <Field label={filtering ? "Assignee ID" : "Assignee ID (optional)"} type="number"
                min={1} max={2147483647} list={listId} value={value} onChange={onChange} />
            <datalist id={listId}>
                {(isAdmin ? directory.data?.items : roster.data)?.map((member) => (
                    <option key={member.id ?? member.teamMemberId} value={member.id ?? member.teamMemberId}>{member.name}</option>
                ))}
            </datalist>
            {(isAdmin ? directory.error : roster.error) && (
                <p className="text-danger" role="alert">{isAdmin ? directory.error : roster.error}</p>
            )}
        </div>
    );
}

function WorkItemForm({ item, projectId, statusOnly, onCancel, onSaved }) {
    const [selectedProject, setSelectedProject] = useState(item.projectId ?? projectId ?? "");
    const [assignee, setAssignee] = useState(item.assignedToId ?? "");
    const mutation = useMutation(onSaved);
    return (
        <RecordForm heading={statusOnly ? "Update status" : item.id ? "Edit work item" : "Create work item"}
            {...mutation} onCancel={onCancel} onSubmit={(event) => {
                event.preventDefault();
                const form = new FormData(event.currentTarget);
                const status = form.get("status");
                if (statusOnly) {
                    mutation.save("patch", `/workitems/${item.id}/status`, { status });
                    return;
                }
                const dueDate = form.get("dueDate");
                mutation.save(item.id ? "put" : "post", item.id ? `/workitems/${item.id}` : "/workitems", {
                    projectId: Number(selectedProject),
                    assignedToId: assignee ? Number(assignee) : null,
                    title: form.get("title").trim(),
                    description: form.get("description").trim() || null,
                    status,
                    priority: form.get("priority"),
                    dueDate: dueDate === item.dueDate?.slice(0, 10) ? item.dueDate : dueDate || null,
                });
            }}>
            {!statusOnly && (
                <>
                    {!projectId && <ProjectInput required value={selectedProject} onChange={(event) => {
                        setSelectedProject(event.target.value);
                        setAssignee("");
                    }} />}
                    <Field label="Title" name="title" required maxLength={200} pattern=".*\S.*" defaultValue={item.title} />
                    <Field label="Description" name="description" multiline maxLength={2000} defaultValue={item.description} />
                    <AssigneeInput projectId={selectedProject} value={assignee} onChange={(event) => setAssignee(event.target.value)} />
                    <Field label="Priority" name="priority" options={priorities} defaultValue={item.priority?.toLowerCase() ?? "medium"} />
                    <Field label="Due date" name="dueDate" type="date" defaultValue={item.dueDate?.slice(0, 10)} />
                </>
            )}
            <Field label="Status" name="status" options={statuses} defaultValue={item.status?.toLowerCase() ?? "pending"} />
        </RecordForm>
    );
}

export function WorkItemList({ projectId, onChanged }) {
    const { canManage, teamMemberId } = useAuth();
    const [editing, setEditing] = useState(null);
    const [filters, setFilters] = useState(blankFilters);
    const [page, setPage] = useState(1);
    const [revision, setRevision] = useState(0);
    const { sort, ...criteria } = filters;
    const [sortBy, sortDirection] = sort.split(":");
    const invalidDates = filters.dueDateFrom && filters.dueDateTo && filters.dueDateFrom > filters.dueDateTo;
    const result = useRequest(invalidDates ? null : projectId ? `/projects/${projectId}/workitems` : "/workitems", {
        ...criteria, pageNumber: page, sortBy, sortDirection,
    }, revision);

    function changed(deleted = false) {
        setEditing(null);
        if (deleted && result.data?.items.length === 1 && page > 1) setPage(page - 1);
        setRevision(revision + 1);
        onChanged?.();
    }

    const deletion = useMutation(() => changed(true));
    function update(field) {
        return (event) => {
            setFilters({ ...filters, [field]: event.target.value });
            setPage(1);
        };
    }

    return (
        <section>
            <h2 className="h4">Work Items</h2>
            {canManage && <button className="btn btn-primary mb-3" onClick={() => setEditing({})}>Create work item</button>}
            {editing && <WorkItemForm key={editing.id ?? "new"} item={editing} projectId={projectId}
                statusOnly={!canManage} onCancel={() => setEditing(null)} onSaved={() => changed()} />}
            <div className="d-flex flex-wrap gap-3">
                <Field label="Search work items" type="search" value={filters.search} onChange={update("search")} />
                {!projectId && <ProjectInput value={filters.projectId} onChange={update("projectId")} />}
                <Field label="Status" options={[["", "Any status"], ...statuses]} value={filters.status} onChange={update("status")} />
                <Field label="Priority" options={[["", "Any priority"], ...priorities]} value={filters.priority} onChange={update("priority")} />
                {canManage && <AssigneeInput projectId={projectId ?? filters.projectId} filtering value={filters.assignedToId} onChange={update("assignedToId")} />}
                <Field label="Due from" type="date" value={filters.dueDateFrom} onChange={update("dueDateFrom")} />
                <Field label="Due through" type="date" value={filters.dueDateTo} onChange={update("dueDateTo")} />
                <Field label="Sort work items" options={sortOptions} value={sort} onChange={update("sort")} />
            </div>
            {deletion.error && <p className="text-danger" role="alert">{deletion.error}</p>}
            {invalidDates ? <p className="text-danger" role="alert">The end date must be on or after the start date.</p> : (
                <RequestState result={result} empty={!result.data?.items.length}>
                    <div className="table-responsive">
                        <table className="table align-middle">
                            <thead><tr><th>Title</th>{!projectId && <th>Project</th>}<th>Status</th><th>Priority</th><th>Assignee ID</th><th>Due</th><th>Actions</th></tr></thead>
                            <tbody>
                                {result.data?.items.map((item) => (
                                    <tr key={item.id}>
                                        <td>{item.title}{item.description && <div className="small text-body-secondary">{item.description}</div>}</td>
                                        {!projectId && <td><Link to={`/projects/${item.projectId}`}>Project {item.projectId}</Link></td>}
                                        <td>{statuses.find(([key]) => key === item.status.toLowerCase())?.[1] ?? item.status}</td>
                                        <td>{priorities.find(([key]) => key === item.priority.toLowerCase())?.[1] ?? item.priority}</td>
                                        <td>{item.assignedToId ?? "Unassigned"}</td>
                                        <td>{item.dueDate?.slice(0, 10) ?? "No due date"}</td>
                                        <td>
                                            {(canManage || (teamMemberId && teamMemberId === item.assignedToId)) &&
                                                <button className="btn btn-sm btn-outline-primary me-2" onClick={() => setEditing(item)}>
                                                    {canManage ? "Edit" : "Update status"}
                                                </button>}
                                            {canManage && <button className="btn btn-sm btn-outline-danger" disabled={deletion.pending} onClick={() => {
                                                if (window.confirm(`Delete ${item.title}?`)) deletion.save("delete", `/workitems/${item.id}`);
                                            }}>Delete</button>}
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </RequestState>
            )}
            <Pagination data={result.data} page={page} setPage={setPage} />
        </section>
    );
}

export default function WorkItems() {
    return <MainLayout><WorkItemList /></MainLayout>;
}

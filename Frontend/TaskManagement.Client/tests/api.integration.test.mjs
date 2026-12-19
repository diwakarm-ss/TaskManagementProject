import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";
import test from "node:test";

const apiUrl = process.env.TASK_API_TEST_URL?.replace(/\/$/, "");
const credentials = { email: process.env.TASK_API_TEST_ADMIN_EMAIL, password: process.env.TASK_API_TEST_ADMIN_PASSWORD };

async function request(path, { method = "GET", token, body } = {}) {
  const response = await fetch(`${apiUrl}${path}`, {
    method,
    headers: { ...(token && { Authorization: `Bearer ${token}` }), ...(body && { "Content-Type": "application/json" }) },
    body: body && JSON.stringify(body),
    signal: AbortSignal.timeout(30000),
  });
  const text = await response.text();
  let data = text;
  if (text && response.headers.get("Content-Type")?.includes("json")) data = JSON.parse(text);
  return { status: response.status, data };
}

async function expectStatus(path, expected, options) {
  const response = await request(path, options);
  assert.equal(response.status, expected, `${options?.method ?? "GET"} ${path} returned ${response.status}`);
  return response.data;
}

function logIn(account) {
  return expectStatus("/auth/login", 200, { method: "POST", body: account });
}

test("task management API against SQL Server and Redis", async () => {
  assert.ok(apiUrl && credentials.email && credentials.password, "Set TASK_API_TEST_URL and both Admin credential variables.");
  await expectStatus("/projects", 401);
  const run = randomUUID();
  const admin = (await logIn(credentials)).token;
  const asAdmin = (path, status, method, body) => expectStatus(path, status, { token: admin, method, body });
  const createProject = (name) => asAdmin("/projects", 201, "POST", { name: `${name} ${run}` });
  const visible = await createProject("Visible");
  const hidden = await createProject("Hidden");
  const visiblePath = `/projects/${visible.id}`;
  const hiddenPath = `/projects/${hidden.id}`;

  async function createAccount(role) {
    const email = `${role.toLowerCase()}-${run}@example.test`;
    const password = `${randomUUID()}aA1!`;
    const person = await asAdmin("/teammembers", 201, "POST", { name: role, email });
    await asAdmin("/auth/register", 200, "POST", { email, password, teamMemberId: person.id, role });
    if (role === "ProjectManager") await asAdmin(`${visiblePath}/members/${person.id}`, 204, "PUT");
    return { ...await logIn({ email, password }), id: person.id };
  }

  const member = await createAccount("Member");
  const manager = await createAccount("ProjectManager");
  const asMember = (path, status, method, body) => expectStatus(path, status, { token: member.token, method, body });
  const asManager = (path, status, method, body) => expectStatus(path, status, { token: manager.token, method, body });
  const itemPayload = {
    title: "Zebra Test Work Item",
    projectId: visible.id,
    status: "pending",
    priority: "high",
    assignedToId: member.id,
    dueDate: "2030-03-20T17:45:00",
  };

  assert.equal((await asAdmin(`${visiblePath}/summary`, 200)).total, 0);
  const workItem = await asAdmin("/workitems", 201, "POST", itemPayload);
  const anotherItem = await asAdmin("/workitems", 201, "POST", { ...itemPayload, title: "Alpha", assignedToId: null });
  const medium = await asAdmin("/workitems", 201, "POST", {
    ...itemPayload, title: "Beta", priority: "medium", dueDate: "2030-03-19", assignedToId: null,
  });
  const low = await asAdmin("/workitems", 201, "POST", {
    ...itemPayload, title: "Beta", priority: "low", dueDate: null, assignedToId: null,
  });
  const outOfScope =  await asAdmin("/workitems", 201, "POST", { ...itemPayload, projectId: hidden.id, assignedToId: manager.id });
  const itemPath = `/workitems/${workItem.id}`;
  const statusPath = `${itemPath}/status`;
  const outsideItem = `/workitems/${outOfScope.id}`;

  const projects = await asMember(`/projects?search=${run}&sortBy=name`, 200);
  assert.deepEqual(projects.items.map(({ id }) => id), [visible.id]);
  const scoped = await asMember("/workitems", 200);
  assert.equal(scoped.totalCount, 1);
  assert.deepEqual(scoped.items.map(({ id }) => id), [workItem.id]);
  assert.ok(scoped.items.every(({ projectId }) => projectId === visible.id));

  const fixtures = [workItem, anotherItem, medium, low];
  const scopedProjects = `/projects?search=${run}&pageSize=100`;
  assert.deepEqual((await asAdmin(scopedProjects, 200)).items.map(({ id }) => id), [visible.id, hidden.id]);
  assert.deepEqual((await asManager(scopedProjects, 200)).items.map(({ id }) => id), [visible.id]);
  const managerPage = await asManager("/workitems?pageSize=100", 200);
  assert.equal(managerPage.totalCount, fixtures.length);
  assert.deepEqual(managerPage.items.map(({ id }) => id).sort(), fixtures.map(({ id }) => id).sort());

  const oldest = fixtures.toSorted((a, b) => a.createdAtUtc.localeCompare(b.createdAtUtc) || a.id - b.id);
  const newest = fixtures.toSorted((a, b) => b.createdAtUtc.localeCompare(a.createdAtUtc) || a.id - b.id);
  const sorts = [
    ["createdAt", "desc", newest], ["createdAt", "asc", oldest],
    ["title", "asc", [anotherItem, medium, low, workItem]],
    ["title", "desc", [workItem, medium, low, anotherItem]],
    ["priority", "desc", [workItem, anotherItem, medium, low]],
    ["dueDate", "asc", [medium, workItem, anotherItem, low]],
    ["dueDate", "desc", [workItem, anotherItem, medium, low]],
  ];
  for (const [field, direction, expected] of sorts) {
    const query = `status=pending&sortBy=${field}&sortDirection=${direction}&pageSize=2`;
    const first = await asManager(`/workitems?${query}&pageNumber=1`, 200);
    const second = await asManager(`/workitems?${query}&pageNumber=2`, 200);
    assert.equal(first.totalCount, 4);
    assert.equal(first.totalPages, 2);
    assert.deepEqual([...first.items, ...second.items].map(({ id }) => id), expected.map(({ id }) => id), query);
  }

  const roster =  await asMember(`${visiblePath}/members`, 200);
  assert.equal(roster.length, 1);
  const emptySearch = await asMember(`${visiblePath}/workitems?search=no-match-${run}`, 200);
  assert.equal(emptySearch.totalCount, 0);
  const filtered = await asMember(
    `${visiblePath}/workitems?search=zebra&status=PENDING&priority=high&assignedToId=${member.id}&dueDateFrom=2030-03-20&dueDateTo=2030-03-20`, 200,
  );
  assert.deepEqual(filtered.items.map(({ id }) => id), [workItem.id]);
  const secondPage = await asManager(`${visiblePath}/workitems?sortBy=title&sortDirection=asc&pageSize=1&pageNumber=4`, 200);
  assert.equal(secondPage.totalCount, 4);
  assert.equal(secondPage.totalPages, 4);
  assert.equal(secondPage.items[0].id, workItem.id);

  await asAdmin(outsideItem, 200);
  await asAdmin(`${hiddenPath}/summary`, 200);
  await asAdmin(`${hiddenPath}/summary`, 200);
  for (const path of [hiddenPath, `${hiddenPath}/summary`, `${hiddenPath}/members`, `${hiddenPath}/workitems`, outsideItem]) {
    await asMember(path, 403);
    await asManager(path, 403);
  }
  for (const actor of [asMember, asManager]) {
    await actor(`/workitems?projectId=${hidden.id}`, 403);
    await actor(`/workitems/${hidden.id}/summary`, 403);
    await actor(`${outsideItem}/status`, 403, "PATCH", { status: "completed" });
    await actor(outsideItem, 403, "DELETE");
    await actor(`${hiddenPath}/members/${member.id}`, 403, "PUT");
    await actor(hiddenPath, 403, "DELETE");
  }
  await asManager(outsideItem, 403, "PUT", itemPayload);
  assert.equal((await asAdmin(outsideItem, 200)).projectId, hidden.id);
  await asManager(hiddenPath, 403, "PUT", { name: "Forbidden" });
  await asManager(itemPath, 403, "PUT", { ...itemPayload, projectId: hidden.id });
  await asManager("/workitems", 403, "POST", { ...itemPayload, projectId: hidden.id });
  await asMember("/teammembers", 403);
  await asMember(itemPath, 403, "PUT", itemPayload);
  await asMember(`/workitems/${anotherItem.id}`, 403);
  await asMember(`/workitems?assignedToId=${manager.id}`, 403);
  await asMember(`/workitems/${anotherItem.id}/status`, 403, "PATCH", { status: "completed" });
  await asMember(statusPath, 400, "PATCH", { status: "invalid" });
  await asMember(statusPath, 400, "PATCH", { status: "completed", title: "Forbidden" });
  await asMember("/workitems?sortBy=invalid", 400);
  await asMember("/workitems?dueDateFrom=2030-03-21&dueDateTo=2030-03-20", 400);
  await asAdmin("/workitems", 400, "POST", { ...itemPayload, title: " " });
  await asAdmin("/workitems", 400, "POST", { ...itemPayload, assignedToId: 2147483647 });

  assert.equal((await asMember(`${visiblePath}/summary`, 200)).pending, 1);
  await asMember(statusPath, 204, "PATCH", { status: "completed" });
  assert.equal((await asMember(`${visiblePath}/summary`, 200)).completed, 1);
  const persisted = await asMember(itemPath, 200);
  assert.equal(persisted.status, "completed");
  assert.equal(persisted.title, workItem.title);
  assert.equal(persisted.assignedToId, member.id);

  await asManager(visiblePath, 204, "PUT", { name: `Updated ${run}` });
  assert.equal((await asMember(visiblePath, 200)).name, `Updated ${run}`);
  await asManager(itemPath, 204, "PUT", { ...itemPayload, title: "Edited work item" });
  assert.equal((await asMember(itemPath, 200)).title, "Edited work item");

  const refresh = { method: "POST", body: { refreshToken: member.refreshToken } };
  const rotations = await Promise.all([request("/auth/refresh", refresh), request("/auth/refresh", refresh)]);
  assert.deepEqual(rotations.map(({ status }) => status).sort(), [200, 401]);
  const rotated = rotations.find(({ status }) => status === 200).data;
  assert.notEqual(rotated.refreshToken, member.refreshToken);
  await expectStatus("/projects", 200, { token: rotated.token });
  await expectStatus("/auth/refresh", 401, refresh);
  await expectStatus("/auth/refresh", 401, { method: "POST", body: { refreshToken: "unknown" } });
  await expectStatus("/auth/logout", 204, { method: "POST", body: { refreshToken: rotated.refreshToken } });
  await expectStatus("/auth/refresh", 401, { method: "POST", body: { refreshToken: rotated.refreshToken } });

  await asManager(itemPath, 204, "DELETE");
  await asMember(`${visiblePath}/summary`, 403);
  assert.equal((await asMember(`/projects?search=${run}`, 200)).totalCount, 0);
  await asManager(itemPath, 404);
  for (const item of [anotherItem, medium, low]) {
    await asManager(`/workitems/${item.id}`, 204, "DELETE");
  }
  await asAdmin(`${visiblePath}/members/${manager.id}`, 204, "DELETE");
  await asAdmin(visiblePath, 204, "DELETE");
  await asAdmin(hiddenPath, 204, "DELETE");
  await asAdmin(outsideItem, 404);
  await asAdmin(visiblePath, 404);

  const email = `temporary-${run}@example.test`;
  const person = await asAdmin("/teammembers", 201, "POST", { name: "Temporary", email });
  await asAdmin(`/teammembers/${person.id}`, 204, "PUT", { name: "Renamed", email });
  assert.equal((await asAdmin(`/teammembers?search=${run}`, 200)).totalCount, 3);
  assert.equal((await asAdmin(`/teammembers/${person.id}`, 200)).name, "Renamed");
  await asAdmin(`/teammembers/${person.id}`, 204, "DELETE");
  await asAdmin(`/teammembers/${person.id}`, 404);
});

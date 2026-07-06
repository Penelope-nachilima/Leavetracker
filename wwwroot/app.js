const state = {
  currentUser: null,
  balances: [],
  supervisorRequests: [],
  recentlyUpdatedRequestId: null
};

const sessionTimeoutMinutes = 30;
const sessionTimeoutMs = sessionTimeoutMinutes * 60 * 1000;
let sessionTimeoutId = null;

const authPanel = document.getElementById("authPanel");
const dashboard = document.getElementById("dashboard");
const supervisorPanel = document.getElementById("supervisorPanel");
const heroCopy = document.getElementById("heroCopy");
const sessionName = document.getElementById("sessionName");
const sessionRole = document.getElementById("sessionRole");
const welcomeMessage = document.getElementById("welcomeMessage");
const supervisorNotificationButton = document.getElementById("supervisorNotificationButton");
const supervisorNotificationCount = document.getElementById("supervisorNotificationCount");
const logoutButton = document.getElementById("logoutButton");
const balanceGrid = document.getElementById("balanceGrid");
const leaveTypeSelect = document.getElementById("leaveType");
const myRequestsBody = document.getElementById("myRequestsBody");
const supervisorPendingList = document.getElementById("supervisorPendingList");
const supervisorHistoryList = document.getElementById("supervisorHistoryList");
const supervisorSummary = document.getElementById("supervisorSummary");
const selectedBalanceSummary = document.getElementById("selectedBalanceSummary");
const toast = document.getElementById("toast");

document.querySelectorAll(".tab-button").forEach((button) => {
  button.addEventListener("click", () => {
    document.querySelectorAll(".tab-button").forEach((tab) => tab.classList.remove("active"));
    document.querySelectorAll(".tab-content").forEach((tab) => tab.classList.remove("active"));

    button.classList.add("active");
    document.getElementById(button.dataset.tab).classList.add("active");
  });
});

document.getElementById("loginForm").addEventListener("submit", handleLogin);
document.getElementById("setupForm").addEventListener("submit", handleSetupPassword);
document.getElementById("requestForm").addEventListener("submit", handleRequestSubmit);
document.getElementById("refreshBalanceButton").addEventListener("click", loadBalances);
document.getElementById("refreshMyRequestsButton").addEventListener("click", loadMyRequests);
document.getElementById("refreshSupervisorButton").addEventListener("click", loadSupervisorRequests);
logoutButton.addEventListener("click", handleLogout);
supervisorNotificationButton.addEventListener("click", () => {
  supervisorPanel.scrollIntoView({ behavior: "smooth", block: "start" });
});
leaveTypeSelect.addEventListener("change", updateSelectedBalanceSummary);
document.getElementById("startDate").addEventListener("change", updateRequestedDaysFromDates);
document.getElementById("endDate").addEventListener("change", updateRequestedDaysFromDates);

["click", "keydown", "mousemove", "scroll", "touchstart"].forEach((eventName) => {
  window.addEventListener(eventName, resetSessionTimeout, { passive: true });
});

initialize();

async function initialize() {
  const me = await getCurrentUser();

  if (me) {
    await enterAuthenticatedView(me);
    return;
  }

  enterSignedOutView();
}

async function handleLogin(event) {
  event.preventDefault();

  const payload = {
    username: document.getElementById("loginUsername").value.trim(),
    password: document.getElementById("loginPassword").value
  };

  const result = await fetchJson("/api/auth/login", {
    method: "POST",
    body: JSON.stringify(payload)
  });

  if (!result.ok) {
    showToast(result.message || "Unable to sign in.", "error");
    return;
  }

  showToast("Welcome back. Your dashboard is ready.", "success");
  await enterAuthenticatedView(result.data);
}

async function handleSetupPassword(event) {
  event.preventDefault();

  const payload = {
    username: document.getElementById("setupUsername").value.trim(),
    employeeCode: document.getElementById("setupEmployeeCode").value.trim(),
    password: document.getElementById("setupPassword").value,
    confirmPassword: document.getElementById("setupConfirmPassword").value
  };

  const result = await fetchJson("/api/auth/setup-password", {
    method: "POST",
    body: JSON.stringify(payload)
  });

  if (!result.ok) {
    showToast(result.message || "Unable to set password.", "error");
    return;
  }

  showToast("Password saved. You are now signed in.", "success");
  await enterAuthenticatedView(result.data);
}

async function handleLogout() {
  await fetchJson("/api/auth/logout", { method: "POST" });
  state.currentUser = null;
  enterSignedOutView();
  showToast("You have been signed out.", "info");
}

async function handleRequestSubmit(event) {
  event.preventDefault();

  const payload = {
    leaveType: leaveTypeSelect.value,
    startDate: document.getElementById("startDate").value,
    endDate: document.getElementById("endDate").value,
    requestedDays: Number(document.getElementById("requestedDays").value),
    reason: document.getElementById("reason").value.trim()
  };

  const result = await fetchJson("/api/leave/request", {
    method: "POST",
    body: JSON.stringify(payload)
  });

  if (!result.ok) {
    showToast(result.message || "Unable to submit leave request.", "error");
    return;
  }

  document.getElementById("requestForm").reset();
  updateSelectedBalanceSummary();
  await Promise.all([loadBalances(), loadMyRequests(), maybeLoadSupervisorRequests()]);
  showToast(
    result.data?.notificationWarning || "Leave request submitted and notifications sent.",
    result.data?.notificationWarning ? "info" : "success"
  );
}

async function enterAuthenticatedView(user) {
  state.currentUser = user;
  startSessionTimeout();
  authPanel.classList.add("hidden");
  dashboard.classList.remove("hidden");
  logoutButton.classList.remove("hidden");
  sessionName.textContent = user.fullName || user.username;
  sessionRole.textContent = getRoleLabel(user.roleName);
  heroCopy.textContent = getHeroCopy(user.roleName);
  welcomeMessage.textContent = `Welcome, ${getFirstName(user.fullName || user.username)}.`;
  welcomeMessage.classList.remove("hidden");
  supervisorPanel.classList.toggle("hidden", !isSupervisor(user));
  supervisorNotificationButton.classList.toggle("hidden", !isSupervisor(user));
  updateSupervisorNotificationCount();

  await Promise.all([loadBalances(), loadMyRequests(), maybeLoadSupervisorRequests()]);
}

function enterSignedOutView() {
  stopSessionTimeout();
  authPanel.classList.remove("hidden");
  dashboard.classList.add("hidden");
  supervisorPanel.classList.add("hidden");
  logoutButton.classList.add("hidden");
  supervisorNotificationButton.classList.add("hidden");
  supervisorNotificationCount.textContent = "0";
  welcomeMessage.classList.add("hidden");
  welcomeMessage.textContent = "";
  heroCopy.textContent = "Manage leave requests, approvals, and notifications in one secure workspace.";
  sessionName.textContent = "Not signed in";
  sessionRole.textContent = "Sign in to continue.";
}

async function getCurrentUser() {
  const result = await fetchJson("/api/auth/me");
  return result.ok ? result.data : null;
}

function startSessionTimeout() {
  resetSessionTimeout();
}

function resetSessionTimeout() {
  if (!state.currentUser) {
    return;
  }

  window.clearTimeout(sessionTimeoutId);
  sessionTimeoutId = window.setTimeout(handleSessionTimeout, sessionTimeoutMs);
}

function stopSessionTimeout() {
  window.clearTimeout(sessionTimeoutId);
  sessionTimeoutId = null;
}

async function handleSessionTimeout() {
  await fetchJson("/api/auth/logout", { method: "POST" });
  state.currentUser = null;
  enterSignedOutView();
  showToast(`Session ended after ${sessionTimeoutMinutes} minutes of inactivity. Please sign in again.`, "info");
}

async function loadBalances() {
  const result = await fetchJson("/api/leave/me/balance");
  if (!result.ok) {
    balanceGrid.innerHTML = `<p class="empty-state">${escapeHtml(result.message || "Unable to load balances.")}</p>`;
    leaveTypeSelect.innerHTML = "";
    return;
  }

  state.balances = result.data;
  renderBalances(result.data);
  populateLeaveTypes(result.data);
}

function renderBalances(items) {
  if (!items.length) {
    balanceGrid.innerHTML = "<p class='empty-state'>No leave balances found.</p>";
    return;
  }

  balanceGrid.innerHTML = items.map((item) => `
    <article class="balance-item">
      <p class="section-label">${escapeHtml(item.leaveType)}</p>
      <p class="metric">${item.availableToRequest}</p>
      <h3>Available to request</h3>
      <div class="balance-meta">
        <span>Entitlement: ${item.entitlement}</span>
        <span>Taken: ${item.takenDays}</span>
        <span>Pending: ${item.pendingDays}</span>
        <span>Remaining: ${item.remainingDays}</span>
      </div>
    </article>
  `).join("");
}

function populateLeaveTypes(items) {
  leaveTypeSelect.innerHTML = "";

  items.forEach((item, index) => {
    const option = document.createElement("option");
    option.value = item.leaveType;
    option.textContent = `${item.leaveType} (${item.availableToRequest} available)`;
    if (index === 0) {
      option.selected = true;
    }
    leaveTypeSelect.appendChild(option);
  });

  updateSelectedBalanceSummary();
}

function updateSelectedBalanceSummary() {
  const selectedBalance = state.balances.find((item) => item.leaveType === leaveTypeSelect.value);

  if (!selectedBalance) {
    selectedBalanceSummary.textContent = "Choose a leave type to see available balance.";
    return;
  }

  selectedBalanceSummary.innerHTML = `
    <strong>${escapeHtml(selectedBalance.leaveType)}</strong>
    <span>${selectedBalance.availableToRequest} days available | ${selectedBalance.pendingDays} pending | ${selectedBalance.remainingDays} remaining</span>
  `;
}

function updateRequestedDaysFromDates() {
  const startDateValue = document.getElementById("startDate").value;
  const endDateValue = document.getElementById("endDate").value;
  const requestedDaysInput = document.getElementById("requestedDays");

  if (!startDateValue || !endDateValue) {
    return;
  }

  const startDate = new Date(`${startDateValue}T00:00:00`);
  const endDate = new Date(`${endDateValue}T00:00:00`);

  if (Number.isNaN(startDate.getTime()) || Number.isNaN(endDate.getTime()) || endDate < startDate) {
    requestedDaysInput.value = "";
    return;
  }

  const millisecondsPerDay = 24 * 60 * 60 * 1000;
  requestedDaysInput.value = Math.floor((endDate - startDate) / millisecondsPerDay) + 1;
}

async function loadMyRequests() {
  const result = await fetchJson("/api/leave/me/requests");

  if (!result.ok) {
    myRequestsBody.innerHTML = `<tr><td colspan="7">${escapeHtml(result.message || "Unable to load your requests.")}</td></tr>`;
    return;
  }

  if (!result.data.length) {
    myRequestsBody.innerHTML = "<tr><td colspan='7'>No requests yet.</td></tr>";
    return;
  }

  myRequestsBody.innerHTML = result.data.map((request) => `
    <tr>
      <td>${request.utilizationRequestID}</td>
      <td>${escapeHtml(request.leaveType)}</td>
      <td>${formatDate(request.startDate)}</td>
      <td>${formatDate(request.endDate)}</td>
      <td>${request.daysRequested}</td>
      <td>${renderStatus(request.status)}</td>
      <td>${escapeHtml(request.reason || "")}</td>
    </tr>
  `).join("");
}

async function maybeLoadSupervisorRequests() {
  if (!isSupervisor(state.currentUser)) {
    return;
  }

  await loadSupervisorRequests();
}

async function loadSupervisorRequests() {
  const result = await fetchJson("/api/leave/supervisor/requests");

  if (!result.ok) {
    supervisorSummary.innerHTML = "";
    supervisorPendingList.innerHTML = `<p class="empty-state">${escapeHtml(result.message || "Unable to load supervisor requests.")}</p>`;
    supervisorHistoryList.innerHTML = "";
    return;
  }

  state.supervisorRequests = result.data;
  renderSupervisorSummary(result.data);
  renderSupervisorRequests();
  updateSupervisorNotificationCount();
}

function renderSupervisorSummary(requests) {
  const counts = {
    all: requests.length,
    pending: requests.filter((request) => request.status === "Pending").length,
    approved: requests.filter((request) => request.status === "Approved").length,
    rejected: requests.filter((request) => request.status === "Rejected").length
  };

  supervisorSummary.innerHTML = `
    <article class="summary-card">
      <p class="summary-label">Total Requests</p>
      <p class="summary-count">${counts.all}</p>
    </article>
    <article class="summary-card">
      <p class="summary-label">Pending</p>
      <p class="summary-count">${counts.pending}</p>
    </article>
    <article class="summary-card">
      <p class="summary-label">Approved</p>
      <p class="summary-count">${counts.approved}</p>
    </article>
    <article class="summary-card">
      <p class="summary-label">Rejected</p>
      <p class="summary-count">${counts.rejected}</p>
    </article>
  `;
}

function renderSupervisorRequests() {
  const pendingRequests = state.supervisorRequests.filter((request) => request.status === "Pending");
  const completedRequests = state.supervisorRequests
    .filter((request) => request.status !== "Pending")
    .slice(0, 6);

  if (!state.supervisorRequests.length) {
    supervisorPendingList.innerHTML = "<p class='empty-state'>No team requests found.</p>";
    supervisorHistoryList.innerHTML = "<p class='empty-state'>No recent decisions yet.</p>";
    return;
  }

  if (!pendingRequests.length) {
    supervisorPendingList.innerHTML = `
      <div class="empty-approval-state">
        <p class="section-label">All clear</p>
        <h3>No requests are waiting for your approval.</h3>
        <p>New employee requests will appear here automatically when they are submitted.</p>
      </div>
    `;
  } else {
    supervisorPendingList.innerHTML = pendingRequests.map(renderApprovalCard).join("");
  }

  supervisorHistoryList.innerHTML = completedRequests.length
    ? completedRequests.map(renderDecisionItem).join("")
    : "<p class='empty-state'>No recent decisions yet.</p>";
}

function renderApprovalCard(request) {
  const cardClass = request.utilizationRequestID === state.recentlyUpdatedRequestId
    ? "approval-card recently-updated"
    : "approval-card";

  return `
    <article class="${cardClass}" id="request-card-${request.utilizationRequestID}">
      <div class="approval-main">
        <div>
          <p class="section-label">Request #${request.utilizationRequestID}</p>
          ${renderEmployee(request.employeeName, request.employeeCode)}
        </div>
        ${renderStatus(request.status)}
      </div>
      <div class="approval-details">
        <div>
          <span>Leave type</span>
          <strong>${escapeHtml(request.leaveType)}</strong>
        </div>
        <div>
          <span>Dates</span>
          <strong>${formatDate(request.startDate)} to ${formatDate(request.endDate)}</strong>
        </div>
        <div>
          <span>Days</span>
          <strong>${request.daysRequested}</strong>
        </div>
        <div class="approval-reason">
          <span>Reason</span>
          <strong>${escapeHtml(request.reason || "No reason provided")}</strong>
        </div>
      </div>
      <div class="approval-actions">
        <input class="action-note" id="note-${request.utilizationRequestID}" placeholder="Optional supervisor note">
        <button class="approve-button" type="button" data-action-button="${request.utilizationRequestID}" onclick="updateRequestStatus(${request.utilizationRequestID}, 'approve')">Approve</button>
        <button class="reject-button" type="button" data-action-button="${request.utilizationRequestID}" onclick="updateRequestStatus(${request.utilizationRequestID}, 'reject')">Reject</button>
      </div>
    </article>
  `;
}

function renderDecisionItem(request) {
  return `
    <article class="decision-item">
      <div>
        ${renderEmployee(request.employeeName, request.employeeCode)}
        <p>${escapeHtml(request.leaveType)} | ${formatDate(request.startDate)} to ${formatDate(request.endDate)} | ${request.daysRequested} days</p>
      </div>
      ${renderStatus(request.status)}
    </article>
  `;
}

async function updateRequestStatus(id, action) {
  const noteInput = document.getElementById(`note-${id}`);
  const actionLabel = action === "approve" ? "approve" : "reject";
  const confirmed = window.confirm(`Are you sure you want to ${actionLabel} this leave request?`);

  if (!confirmed) {
    return;
  }

  const payload = {
    reason: noteInput ? noteInput.value.trim() : ""
  };

  setRequestActionLoading(id, true, action);

  const result = await fetchJson(`/api/leave/requests/${id}/${action}`, {
    method: "PUT",
    body: JSON.stringify(payload)
  });

  if (!result.ok) {
    setRequestActionLoading(id, false);
    showToast(result.message || `Unable to ${action} request.`, "error");
    return;
  }

  state.supervisorRequests = state.supervisorRequests.map((request) => {
    if (request.utilizationRequestID !== id) {
      return request;
    }

    return {
      ...request,
      status: result.data?.status || (action === "approve" ? "Approved" : "Rejected")
    };
  });

  state.recentlyUpdatedRequestId = id;
  renderSupervisorSummary(state.supervisorRequests);
  renderSupervisorRequests();
  updateSupervisorNotificationCount();

  window.clearTimeout(updateRequestStatus.highlightTimeoutId);
  updateRequestStatus.highlightTimeoutId = window.setTimeout(() => {
    state.recentlyUpdatedRequestId = null;
    renderSupervisorRequests();
  }, 2200);

  await Promise.all([loadMyRequests(), loadBalances()]);
  showToast(
    result.data?.notificationWarning || `Request ${action}d successfully. It has been removed from the pending list.`,
    result.data?.notificationWarning ? "info" : "success"
  );
}

function setRequestActionLoading(id, isLoading, action = "") {
  document.querySelectorAll(`[data-action-button="${id}"]`).forEach((button) => {
    if (!isLoading && button.dataset.originalText) {
      button.textContent = button.dataset.originalText;
      delete button.dataset.originalText;
    }

    button.disabled = isLoading;
    button.classList.toggle("is-loading", isLoading);
  });

  const card = document.getElementById(`request-card-${id}`);
  if (card) {
    card.classList.toggle("is-processing", isLoading);
  }

  if (!isLoading) {
    return;
  }

  document.querySelectorAll(`[data-action-button="${id}"]`).forEach((button) => {
    if (button.textContent.toLowerCase().includes(action)) {
      button.dataset.originalText = button.textContent;
      button.textContent = action === "approve" ? "Approving..." : "Rejecting...";
    }
  });
}

async function fetchJson(url, options = {}) {
  const response = await fetch(url, {
    credentials: "same-origin",
    headers: {
      "Content-Type": "application/json",
      ...(options.headers || {})
    },
    ...options
  });

  const contentType = response.headers.get("content-type") || "";
  const data = contentType.includes("application/json")
    ? await response.json()
    : await response.text();

  return {
    ok: response.ok,
    status: response.status,
    data: response.ok ? data : null,
    message: response.ok ? null : normalizeError(data)
  };
}

function normalizeError(data) {
  if (!data) {
    return "Something went wrong.";
  }

  if (typeof data === "string") {
    return data;
  }

  if (typeof data.title === "string") {
    return data.title;
  }

  return JSON.stringify(data);
}

function isSupervisor(user) {
  return user && (user.roleName === "Supervisor" || user.roleName === "Admin");
}

function formatDate(value) {
  return value ? String(value).substring(0, 10) : "";
}

function renderStatus(status) {
  const normalized = (status || "Pending").toLowerCase();
  return `<span class="status-pill status-${normalized}">${escapeHtml(status)}</span>`;
}

function updateSupervisorNotificationCount() {
  const pendingCount = state.supervisorRequests.filter((request) => request.status === "Pending").length;
  supervisorNotificationCount.textContent = pendingCount;
  supervisorNotificationButton.classList.toggle("has-notifications", pendingCount > 0);
}

function renderEmployee(name, code) {
  const safeName = escapeHtml(name || code || "Unknown employee");
  return `
    <div class="employee-cell">
      <strong class="employee-name">${safeName}</strong>
      ${code ? `<span class="employee-code">Staff no. ${escapeHtml(code)}</span>` : ""}
    </div>
  `;
}

function getFirstName(value) {
  return String(value || "there").trim().split(/\s+/)[0];
}

function getRoleLabel(roleName) {
  if (roleName === "Supervisor") {
    return "Supervisor dashboard";
  }

  if (roleName === "Admin") {
    return "Administrator dashboard";
  }

  return "Employee dashboard";
}

function getHeroCopy(roleName) {
  if (roleName === "Supervisor") {
    return "Review pending team leave requests, make approval decisions, and keep employees informed.";
  }

  if (roleName === "Admin") {
    return "Manage leave workflows, monitor approvals, and support employee leave operations.";
  }

  return "Submit leave requests, review your balances, and track approval progress.";
}

function showToast(message, type) {
  toast.textContent = message;
  toast.className = `toast ${type}`;

  window.clearTimeout(showToast.timeoutId);
  showToast.timeoutId = window.setTimeout(() => {
    toast.className = "toast hidden";
  }, 3200);
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

window.updateRequestStatus = updateRequestStatus;

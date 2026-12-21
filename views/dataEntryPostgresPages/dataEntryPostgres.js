// views/dataEntryPostgresPages/dataEntryPostgres.js
(() => {
  const API = "/api/data-entry-postgres";
  const COLUMNS = [
    { key: "fieldA", label: "field_a", required: true },
    { key: "fieldB", label: "field_b", required: true },
    { key: "fieldC", label: "field_c", required: false },
  ];

  const root = document.getElementById("root");
  const tbody = document.getElementById("gridBody");
  const errorBox = document.getElementById("errorBox");
  const saveAllBtn = document.getElementById("saveAllBtn");
  const addRowBtn = document.getElementById("addRowBtn");

  let uidCounter = 0;
  const newUid = () => `row-${++uidCounter}`;
  const emptyRow = () => ({
    uid: newUid(),
    id: null,
    fieldA: "",
    fieldB: "",
    fieldC: "",
    dirty: false,
  });

  let rows = [];
  let savingUid = null;

  const shortId = (id) => id.slice(0, 8);
  const token = () => localStorage.getItem("token");
  const authHeader = () =>
    token() ? { Authorization: `Bearer ${token()}` } : {};
  const showError = (msg) => {
    errorBox.textContent = msg;
    errorBox.style.display = "block";
  };
  const clearError = () => {
    errorBox.style.display = "none";
  };

  function render() {
    tbody.innerHTML = "";
    if (rows.length === 0) {
      tbody.innerHTML = `<tr><td colspan="6" class="empty-cell">no entries — click "+ row" to add one</td></tr>`;
      saveAllBtn.disabled = true;
      return;
    }

    rows.forEach((row, rowIndex) => {
      const tr = document.createElement("tr");
      if (row.dirty) tr.classList.add("dirty-row");
      tr.innerHTML = `
                <td class="td td-row-num">${rowIndex + 1}</td>
                <td class="td td-id" title="${row.id ?? "unsaved"}">${row.id ? shortId(row.id) : "—"}</td>
                ${COLUMNS.map(
                  (c) => `
                    <td class="td">
                        <input class="cell" data-cell="${row.uid}:${c.key}"
                               value="${(row[c.key] ?? "").replace(/"/g, "&quot;")}" />
                    </td>
                `,
                ).join("")}
                <td class="td td-action">
                    <button class="icon-button" data-delete="${row.uid}" title="delete row">×</button>
                </td>`;
      tbody.appendChild(tr);
    });

    rows.forEach((row, rowIndex) => {
      COLUMNS.forEach((c) => {
        const input = tbody.querySelector(`[data-cell="${row.uid}:${c.key}"]`);
        if (!input) return;
        if (savingUid === row.uid && row.id !== null) input.disabled = true;

        input.addEventListener("input", (e) => {
          row[c.key] = e.target.value;
          row.dirty = true;
          tbody.children[rowIndex].classList.add("dirty-row");
          saveAllBtn.disabled = !rows.some((r) => r.dirty);
        });

        input.addEventListener("blur", (e) => {
          const next = e.relatedTarget;
          const tr = e.target.closest("tr");
          if (next && tr?.contains(next)) return;
          saveRow(rowIndex);
        });

        input.addEventListener("keydown", (e) =>
          handleKeyDown(e, rowIndex, c.key),
        );
      });

      tbody
        .querySelector(`[data-delete="${row.uid}"]`)
        ?.addEventListener("click", () => removeRow(rowIndex));
    });
  }

  function focusCell(rowIndex, field) {
    const row = rows[rowIndex];
    if (!row) return;
    root.querySelector(`[data-cell="${row.uid}:${field}"]`)?.focus();
  }

  function addRow() {
    rows.push(emptyRow());
    render();
    focusCell(rows.length - 1, "fieldA");
  }

  function handleKeyDown(e, rowIndex, field) {
    const fieldIdx = COLUMNS.findIndex((c) => c.key === field);

    if (e.key === "Enter") {
      e.preventDefault();
      if (fieldIdx < COLUMNS.length - 1)
        focusCell(rowIndex, COLUMNS[fieldIdx + 1].key);
      else if (rowIndex < rows.length - 1)
        focusCell(rowIndex + 1, COLUMNS[0].key);
      else addRow();
    } else if (
      e.key === "Tab" &&
      e.shiftKey &&
      fieldIdx === 0 &&
      rowIndex > 0
    ) {
      e.preventDefault();
      focusCell(rowIndex - 1, COLUMNS[COLUMNS.length - 1].key);
    } else if (
      e.key === "Tab" &&
      !e.shiftKey &&
      fieldIdx === COLUMNS.length - 1 &&
      rowIndex < rows.length - 1
    ) {
      e.preventDefault();
      focusCell(rowIndex + 1, COLUMNS[0].key);
    } else if (e.key === "Escape") {
      e.target.blur();
    }
  }

  async function removeRow(rowIndex) {
    const row = rows[rowIndex];
    if (row.id !== null) {
      const res = await fetch(`${API}/${row.id}`, {
        method: "DELETE",
        headers: authHeader(),
        credentials: "include",
      });
      if (!res.ok) {
        showError("Delete failed");
        return;
      }
    }
    rows = rows.filter((r) => r.uid !== row.uid);
    render();
  }

  async function saveRow(rowIndex) {
    const row = rows[rowIndex];
    if (!row || !row.dirty) return;

    if (!row.fieldA || !row.fieldB) {
      showError("field_a and field_b are required to save");
      return;
    }

    savingUid = row.uid;
    clearError();

    const body = JSON.stringify({
      fieldA: row.fieldA,
      fieldB: row.fieldB,
      fieldC: row.fieldC || null,
    });

    try {
      const res = await fetch(row.id === null ? API : `${API}/${row.id}`, {
        method: row.id === null ? "POST" : "PUT",
        headers: {
          "Content-Type": "application/json",
          ...authHeader(),
        },
        credentials: "include",
        body,
      });

      if (!res.ok) throw new Error("Save failed");

      const data = await res.json();
      const idx = rows.findIndex((r) => r.uid === row.uid);
      if (idx >= 0) {
        rows[idx] = {
          uid: row.uid,
          id: data.entry.id,
          fieldA: data.entry.fieldA,
          fieldB: data.entry.fieldB,
          fieldC: data.entry.fieldC ?? "",
          dirty: false,
        };
      }
      render();
    } catch (ex) {
      showError(ex.message);
    } finally {
      savingUid = null;
    }
  }

  async function saveAll() {
    const uids = rows.filter((r) => r.dirty).map((r) => r.uid);
    for (const uid of uids) {
      const idx = rows.findIndex((r) => r.uid === uid);
      if (idx >= 0) await saveRow(idx);
    }
  }

  addRowBtn.addEventListener("click", addRow);
  saveAllBtn.addEventListener("click", saveAll);

  // Initial load
  (async () => {
    try {
      const res = await fetch(API, {
        headers: authHeader(),
        credentials: "include",
      });
      if (res.status === 401 || res.status === 403) {
        window.location.href = "/login";
        return;
      }
      if (!res.ok) {
        showError("Failed to load");
      } else {
        const data = await res.json();
        rows = data.entries.map((r) => ({
          uid: newUid(),
          id: r.id,
          fieldA: r.fieldA,
          fieldB: r.fieldB,
          fieldC: r.fieldC ?? "",
          dirty: false,
        }));
      }
    } catch {
      showError("Failed to load");
    }
    render();
  })();
})();

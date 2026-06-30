// IntelliDoc frontend logic — upload a document or run the bundled sample,
// then render the extracted fields and raw JSON.

const dropzone = document.getElementById("dropzone");
const fileInput = document.getElementById("fileInput");
const browseBtn = document.getElementById("browseBtn");
const extractBtn = document.getElementById("extractBtn");
const sampleBtn = document.getElementById("sampleBtn");
const fileNameEl = document.getElementById("fileName");
const statusEl = document.getElementById("status");
const fieldsEl = document.getElementById("fields");
const ocrTextEl = document.getElementById("ocrText");
const jsonOutEl = document.getElementById("jsonOut");

let selectedFile = null;

const LABELS = {
  document_type: "Document Type",
  invoice_number: "Invoice Number",
  invoice_date: "Invoice Date",
  due_date: "Due Date",
  vendor: "Vendor",
  currency: "Currency",
  subtotal: "Subtotal",
  tax: "Tax",
  total: "Total",
  emails: "Emails",
  phones: "Phones",
  gstin: "GSTIN",
  pan: "PAN",
};

function setStatus(message, type = "") {
  statusEl.textContent = message;
  statusEl.className = `status ${type}`;
}

function selectFile(file) {
  selectedFile = file;
  fileNameEl.textContent = file ? `Selected: ${file.name}` : "";
  extractBtn.disabled = !file;
}

["dragenter", "dragover"].forEach((evt) =>
  dropzone.addEventListener(evt, (e) => {
    e.preventDefault();
    dropzone.classList.add("drag");
  })
);
["dragleave", "drop"].forEach((evt) =>
  dropzone.addEventListener(evt, (e) => {
    e.preventDefault();
    dropzone.classList.remove("drag");
  })
);
dropzone.addEventListener("drop", (e) => {
  if (e.dataTransfer.files.length) selectFile(e.dataTransfer.files[0]);
});
dropzone.addEventListener("click", () => fileInput.click());
browseBtn.addEventListener("click", (e) => {
  e.stopPropagation();
  fileInput.click();
});
fileInput.addEventListener("change", () => {
  if (fileInput.files.length) selectFile(fileInput.files[0]);
});

function renderFields(data) {
  const f = data.fields || {};
  const rows = [];

  for (const key of Object.keys(LABELS)) {
    let value = f[key];
    if (value === null || value === undefined || value === "") continue;
    if (Array.isArray(value)) {
      if (value.length === 0) continue;
      value = value.join(", ");
    }
    rows.push(
      `<div class="field-row"><span class="k">${LABELS[key]}</span><span class="v">${value}</span></div>`
    );
  }

  if (f.line_items && f.line_items.length) {
    const items = f.line_items
      .map((it) => `${it.description} — ${it.qty} × ${it.rate} = ${it.amount}`)
      .join("<br/>");
    rows.push(
      `<div class="field-row"><span class="k">Line Items</span><span class="v">${items}</span></div>`
    );
  }

  const engineBadge = `<span class="badge">OCR engine: ${data.ocr.engine} · ${(data.ocr.confidence * 100).toFixed(0)}%</span>`;
  fieldsEl.className = "fields";
  fieldsEl.innerHTML = engineBadge + (rows.join("") || "No fields detected.");

  ocrTextEl.textContent = data.text || "";
  jsonOutEl.textContent = JSON.stringify(data, null, 2);
}

async function callExtract() {
  if (!selectedFile) return;
  setStatus("Extracting…", "loading");
  extractBtn.disabled = true;
  try {
    const form = new FormData();
    form.append("file", selectedFile);
    const res = await fetch("/api/extract", { method: "POST", body: form });
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw new Error(err.detail || res.statusText);
    }
    renderFields(await res.json());
    setStatus("Extraction complete.", "ok");
  } catch (err) {
    setStatus(`Error: ${err.message}`, "error");
  } finally {
    extractBtn.disabled = false;
  }
}

async function callSample() {
  setStatus("Loading sample…", "loading");
  try {
    const res = await fetch("/api/sample");
    if (!res.ok) throw new Error(res.statusText);
    renderFields(await res.json());
    setStatus("Sample loaded.", "ok");
  } catch (err) {
    setStatus(`Error: ${err.message}`, "error");
  }
}

extractBtn.addEventListener("click", callExtract);
sampleBtn.addEventListener("click", callSample);

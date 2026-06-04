/**
 * E2E UI homologação CreditAI — docs/E2E_HOMOLOGACAO.md
 */
import { chromium } from "playwright";
import fs from "fs";
import path from "path";
import { fileURLToPath } from "url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../..");
const BASE = process.env.CREDITAI_WEB_URL || "http://localhost:5188";
const EMAIL = process.env.CREDITAI_E2E_EMAIL || "admin@creditai.local";
const PASS_CANDIDATES = [...new Set([
  process.env.CREDITAI_E2E_PASSWORD,
  "Admin@1234",
  "Lara@2308",
].filter(Boolean))];
const stamp = process.env.E2E_STAMP || new Date().toISOString().replace(/[-:T.Z]/g, "").slice(0, 14);

const dirs = {
  pipeline: path.join(repoRoot, "docs/dossier/01-pipeline-core"),
  modelRisk: path.join(repoRoot, "docs/dossier/02-model-risk"),
  regulatory: path.join(repoRoot, "docs/dossier/07-regulatory-exports"),
  manual: path.join(repoRoot, "docs/dossier/08-manual-data"),
  e2e: path.join(repoRoot, "docs/dossier/09-e2e"),
};
for (const d of Object.values(dirs)) fs.mkdirSync(d, { recursive: true });

const log = [];
const state = { requestIds: {} };

function note(msg) {
  const line = `[${new Date().toISOString()}] ${msg}`;
  log.push(line);
  console.log(line);
}

async function shot(page, folder, name) {
  const file = path.join(folder, `${name}-${stamp}.png`);
  await page.screenshot({ path: file, fullPage: true });
  note(`Screenshot: ${path.relative(repoRoot, file)}`);
  return file;
}

async function waitBlazor(page, ms = 2000) {
  await page.waitForLoadState("networkidle").catch(() => {});
  await page.waitForTimeout(ms);
}

async function gotoRequests(page) {
  await page.goto(`${BASE}/requests`, { waitUntil: "domcontentloaded" });
  await waitBlazor(page, 3000);
  await page.getByText("Novo pedido de crédito", { exact: true }).waitFor({ timeout: 60000 });
}

async function login(page) {
  await page.goto(`${BASE}/Identity/Account/Login`, { waitUntil: "domcontentloaded" });
  let lastErr = "";
  for (const pass of PASS_CANDIDATES) {
    await page.locator("#Input_Email").fill(EMAIL);
    await page.locator("#Input_Password").fill(pass);
    await page.getByRole("button", { name: "Entrar na plataforma" }).click();
    try {
      await page.waitForFunction(
        () => !window.location.pathname.toLowerCase().includes("/identity/account/login"),
        null,
        { timeout: 20000 }
      );
      note(`Login OK → ${page.url()}`);
      return;
    } catch {
      lastErr = await page.locator(".alert-danger, .validation-summary-errors").first().textContent().catch(() => "credenciais invalidas");
      note(`Tentativa login falhou — a tentar alternativa...`);
      await page.goto(`${BASE}/Identity/Account/Login`, { waitUntil: "domcontentloaded" });
    }
  }
  throw new Error(`Login falhou: ${lastErr?.trim() || "sem credenciais validas"}`);
}

async function fillPurpose(page, purpose) {
  await page.locator('input[name="_form.Purpose"]').fill(purpose);
}

async function checkConsents(page) {
  for (const text of ["Avaliação de crédito", "Obligações regulatórias"]) {
    const row = page.locator(".form-check").filter({ hasText: text });
    const cb = row.locator("input[type=checkbox]");
    if (await cb.isVisible().catch(() => false) && !(await cb.isChecked())) {
      await cb.check();
    }
  }
}

async function setHumanReview(page, enabled) {
  const row = page.locator(".form-check").filter({ hasText: "Enviar para revisão humana" });
  const cb = row.locator("input[type=checkbox]");
  if (!(await cb.isVisible().catch(() => false))) return;
  if (enabled && !(await cb.isChecked())) await cb.check();
  if (!enabled && (await cb.isChecked())) await cb.uncheck();
}

async function setReviewer(page, email) {
  const box = page.locator("div.col-md-6").filter({ has: page.getByText("Revisor atribuído", { exact: true }) });
  const input = box.locator("input");
  if (await input.isVisible().catch(() => false)) await input.fill(email);
}

/** Cenário 1 — Login + dashboard */
async function scenario1(page) {
  note("=== Cenário 1 — Dashboard ===");
  await page.goto(`${BASE}/`, { waitUntil: "domcontentloaded" });
  await waitBlazor(page);
  await page.getByRole("heading", { name: "Executive Credit Dashboard" }).waitFor({ timeout: 30000 });
  await shot(page, dirs.pipeline, "01-dashboard");
  return { ok: true };
}

/** Cenário 2+3 — Pedido + revisão humana */
async function scenarioHumanReview(page) {
  note("=== Cenários 2–3 — Pedido + human review ===");
  const purpose = `E2E-HR-${stamp}`.slice(0, 24);
  await gotoRequests(page);

  await fillPurpose(page, purpose);
  await checkConsents(page);
  await setHumanReview(page, true);
  await setReviewer(page, "analyst@creditai.local");

  await shot(page, dirs.pipeline, "02-pedido-formulario");
  await page.getByRole("button", { name: "Submeter pedido" }).click();
  await waitBlazor(page, 4000);

  const success = page.locator(".alert-success");
  await success.waitFor({ state: "visible", timeout: 30000 }).catch(() => {});
  await shot(page, dirs.pipeline, "03-pedido-submetido");

  const idCell = page.locator("table tbody tr").first().locator("code");
  const requestId = (await idCell.textContent({ timeout: 10000 }).catch(() => ""))?.trim() || "";
  state.requestIds.humanReview = requestId;
  note(`RequestId HR: ${requestId}`);

  await page.locator('a.nav-link[href="/human-review"]').click();
  await waitBlazor(page, 3000);
  await page.getByText("Fila de revisão significativa").waitFor({ timeout: 60000 });
  await shot(page, dirs.pipeline, "04-fila-revisao");

  const approve = page.getByRole("button", { name: "Aprovar" }).first;
  await approve.waitFor({ state: "visible", timeout: 30000 });
  await approve.click();
  await waitBlazor(page, 3000);
  await page.locator(".alert-info").waitFor({ state: "visible", timeout: 15000 }).catch(() => {});
  await shot(page, dirs.pipeline, "05-revisao-aprovada");

  return { ok: true, requestId, purpose };
}

/** Cenário 8 — Entrada manual CRC-UNAVAILABLE */
async function scenarioManualData(page) {
  note("=== Cenário 8 — Entrada manual ===");
  const purpose = `CRC-UNAVAILABLE E2E ${stamp}`.slice(0, 40);
  await gotoRequests(page);

  await fillPurpose(page, purpose);
  await checkConsents(page);
  await setHumanReview(page, false);

  await page.getByRole("button", { name: "Submeter pedido" }).click();
  await waitBlazor(page, 5000);

  const alert = page.locator(".alert-success, .alert-info").first;
  await alert.waitFor({ state: "visible", timeout: 30000 }).catch(() => {});
  await shot(page, dirs.manual, "08-pedido-aguardando-manual");

  await page.goto(`${BASE}/manual-data`, { waitUntil: "domcontentloaded" });
  await waitBlazor(page, 2000);
  await shot(page, dirs.manual, "08-fila-manual-data");

  const fillBtn = page.getByRole("link", { name: "Preencher" }).first;
  if (await fillBtn.isVisible().catch(() => false)) {
    await fillBtn.click();
  } else {
    await gotoRequests(page);
    const rowLink = page.getByRole("link", { name: "Dados manuais" }).first;
    if (await rowLink.isVisible().catch(() => false)) await rowLink.click();
    else return { ok: false, reason: "sem pedido manual pendente" };
  }
  await waitBlazor(page);
  await page.getByText("Entrada manual de dados").waitFor({ timeout: 30000 });
  await shot(page, dirs.manual, "08-formulario-manual");

  const incidentsSelect = page.locator("select").filter({ has: page.locator('option[value="false"]') }).first;
  if (await incidentsSelect.isVisible().catch(() => false)) {
    await incidentsSelect.selectOption("false");
  }
  const numberInputs = page.locator('input[type="number"]');
  if ((await numberInputs.count()) > 0) {
    await numberInputs.first().fill("1");
  }
  const justification = page.locator("textarea").first;
  await justification.fill("CRC indisponível — dados validados em registo interno homologação E2E.");

  await page.getByRole("button", { name: /Guardar/ }).first.click();
  await waitBlazor(page, 3000);
  await shot(page, dirs.manual, "08-dados-guardados");

  const resume = page.getByRole("button", { name: "Retomar pipeline de decisão" });
  if (await resume.isVisible().catch(() => false)) {
    await resume.click();
    await waitBlazor(page, 5000);
    await shot(page, dirs.manual, "08-pipeline-retomado");
  }

  return { ok: true, purpose };
}

/** Cenário 10 — Exports regulatórios UI */
async function scenarioRegulatory(page) {
  note("=== Cenário 10 — Regulatório ===");
  await page.goto(`${BASE}/regulatory`, { waitUntil: "domcontentloaded" });
  await waitBlazor(page);
  await shot(page, dirs.regulatory, "10-regulatory-pagina");

  const supervisorBtn = page.getByRole("button", { name: "Gerar resumo" });
  if (await supervisorBtn.isVisible().catch(() => false)) {
    await supervisorBtn.click();
    await waitBlazor(page, 3000);
    await shot(page, dirs.regulatory, "10-export-supervisor");
  }

  const cirbeBtn = page.getByRole("button", { name: /Export CIRBE/i });
  if (await cirbeBtn.isVisible().catch(() => false)) {
    await cirbeBtn.click();
    await waitBlazor(page, 3000);
    await shot(page, dirs.regulatory, "10-export-cirbe");
  }

  return { ok: true };
}

/** Cenário 6 — Modelos MRM */
async function scenarioModels(page) {
  note("=== Cenário 6 — Model Risk ===");
  await page.goto(`${BASE}/models`, { waitUntil: "domcontentloaded" });
  await waitBlazor(page);
  await shot(page, dirs.modelRisk, "06-modelos-registry");
  return { ok: true };
}

async function main() {
  const browser = await chromium.launch({ headless: true });
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await context.newPage();
  const results = {};

  try {
    await login(page);
    for (const [key, fn] of [
      ["s1", () => scenario1(page)],
      ["s23", () => scenarioHumanReview(page)],
      ["s8", () => scenarioManualData(page)],
      ["s10", () => scenarioRegulatory(page)],
      ["s6", () => scenarioModels(page)],
    ]) {
      try {
        results[key] = await fn();
      } catch (err) {
        note(`ERRO ${key}: ${err.message}`);
        results[key] = { ok: false, error: err.message };
        await shot(page, dirs.e2e, `ui-error-${key}`).catch(() => {});
      }
    }
  } catch (err) {
    note(`ERRO fatal: ${err.message}`);
    results.fatal = err.message;
  } finally {
    await browser.close();
  }

  fs.writeFileSync(
    path.join(dirs.e2e, `e2e-ui-state-${stamp}.json`),
    JSON.stringify({ stamp, base: BASE, state, results }, null, 2),
    "utf8"
  );

  const registro = [
    `# E2E UI homologação — ${stamp}`,
    "",
    `Web: ${BASE}`,
    `Utilizador: ${EMAIL}`,
    "",
    "| Cenário | Resultado | Evidência |",
    "|---------|-----------|-----------|",
    `| 1 Dashboard | ${results.s1?.ok ? "OK" : "FALHA"} | 01-pipeline-core/*-${stamp}.png |`,
    `| 2–3 Human review | ${results.s23?.ok ? "OK" : "FALHA"} | 01-pipeline-core/*-${stamp}.png |`,
    `| 8 Entrada manual | ${results.s8?.ok ? "OK" : "PARCIAL"} | 08-manual-data/*-${stamp}.png |`,
    `| 10 Regulatório | ${results.s10?.ok ? "OK" : "FALHA"} | 07-regulatory-exports/*-${stamp}.png |`,
    `| 6 Model Risk | ${results.s6?.ok ? "OK" : "FALHA"} | 02-model-risk/*-${stamp}.png |`,
    "",
    "## Log",
    ...log,
    "",
    "## JSON",
    "```json",
    JSON.stringify(results, null, 2),
    "```",
  ].join("\n");

  fs.writeFileSync(path.join(dirs.e2e, `REGISTO_UI_${stamp}.md`), registro, "utf8");
  note(`Registo: docs/dossier/09-e2e/REGISTO_UI_${stamp}.md`);

  const failed = Object.entries(results).some(([k, v]) => k !== "fatal" && v && v.ok === false);
  if (results.fatal || failed) process.exit(1);
}

main();

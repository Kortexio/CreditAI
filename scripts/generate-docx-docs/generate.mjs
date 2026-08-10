#!/usr/bin/env node
/**
 * Generates official CreditAI documentation in .docx format from docs/
 */
import fs from "fs";
import path from "path";
import { fileURLToPath } from "url";
import {
  Document,
  Paragraph,
  TextRun,
  HeadingLevel,
  Table,
  TableRow,
  TableCell,
  WidthType,
  ShadingType,
  PageBreak,
} from "docx";
import {
  markdownToChildren,
  createCoverPage,
  createStandardDocument,
  writeDocument,
  addImageSection,
} from "./md-to-docx.mjs";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const REPO_ROOT = path.resolve(__dirname, "../..");
const DOCS = path.join(REPO_ROOT, "docs");
const DOSSIER = path.join(DOCS, "dossier");
const OUTPUT = path.join(DOCS, "docx");

const META = [
  ["Version", "June 2026"],
  ["Classification", "Confidential — Internal use / Institutional homologation"],
  ["Generation date", new Date().toISOString().slice(0, 10)],
];

function readMd(relativePath) {
  const full = path.join(DOCS, relativePath);
  if (!fs.existsSync(full)) return "";
  return fs.readFileSync(full, "utf8");
}

function latestFile(dir, pattern) {
  if (!fs.existsSync(dir)) return null;
  const re = new RegExp(pattern);
  return fs
    .readdirSync(dir)
    .filter((f) => re.test(f))
    .map((f) => ({ f, t: fs.statSync(path.join(dir, f)).mtimeMs }))
    .sort((a, b) => b.t - a.t)[0]?.f ?? null;
}

function sectionHeader(text) {
  return new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(text)] });
}

function sectionSub(text) {
  return new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(text)] });
}

function collectScreenshots(folder) {
  const dir = path.join(DOSSIER, folder);
  if (!fs.existsSync(dir)) return [];
  return fs
    .readdirSync(dir)
    .filter((f) => f.endsWith(".png"))
    .sort()
    .map((f) => ({
      path: path.join(dir, f),
      caption: f.replace(/-\d{8}-\d{6}\.png$/, "").replace(/-/g, " "),
    }));
}

async function generateTestReport() {
  const e2eMd = readMd("E2E_HOMOLOGATION.md");
  const executionRecord = latestFile(path.join(DOSSIER, "09-e2e"), "^EXECUTION_RECORD_.*\\.md$");
  const uiRecord = latestFile(path.join(DOSSIER, "09-e2e"), "^UI_RECORD_.*\\.md$");
  const trx = latestFile(path.join(DOSSIER, "09-e2e"), "^test-results-.*\\.trx$");

  const children = [
    ...createCoverPage(
      "E2E Test Report",
      "Automated tests and CreditAI homologation evidence",
      META
    ),
    sectionHeader("1. Executive summary"),
    new Paragraph({
      children: [
        new TextRun(
          "Consolidation of dotnet test, MRM gate (CreditAI.MrmGate), and E2E scenarios documented in docs/E2E_HOMOLOGATION.md."
        ),
      ],
    }),
    new Paragraph({
      spacing: { before: 200 },
      children: [new TextRun({ text: "Most recent artifacts:", bold: true })],
    }),
    ...markdownToChildren(`
| Item | File |
|------|------|
| TRX | ${trx ? `docs/dossier/09-e2e/${trx}` : "(run generate-homologation-evidence.ps1)"} |
| Execution record | ${executionRecord ? `docs/dossier/09-e2e/${executionRecord}` : "—"} |
| UI record | ${uiRecord ? `docs/dossier/09-e2e/${uiRecord}` : "—"} |
`),
    sectionHeader("2. E2E scenarios — Record"),
    ...markdownToChildren(e2eMd.split("## Execution record")[1]?.split("---")[0] || e2eMd),
  ];

  if (executionRecord) {
    children.push(sectionHeader("3. Automated execution record"));
    children.push(...markdownToChildren(readMd(`dossier/09-e2e/${executionRecord}`)));
  }
  if (uiRecord) {
    children.push(sectionHeader("4. UI execution record (Playwright)"));
    children.push(...markdownToChildren(readMd(`dossier/09-e2e/${uiRecord}`)));
  }

  children.push(sectionHeader("5. Commands"));
  children.push(
    ...markdownToChildren(`
\`\`\`powershell
dotnet test CreditAI.sln
dotnet run --project tools/CreditAI.MrmGate
.\\scripts\\generate-homologation-evidence.ps1 -StartApp
.\\scripts\\run-e2e-ui-homologation.ps1
.\\scripts\\run-homologation-full.ps1
\`\`\`
`)
  );

  const doc = new Document({
    creator: "CreditAI Platform",
    title: "E2E Test Report",
    sections: [{ children }],
  });
  await writeDocument(doc, path.join(OUTPUT, "05_E2E_Test_Report_Homologation.docx"));
}

async function generateEvidenceDossier() {
  const children = [
    ...createCoverPage(
      "Evidence Dossier",
      "Institutional homologation — F1–F5 CreditAI",
      META
    ),
    sectionHeader("1. Structure"),
    ...markdownToChildren(readMd("dossier/README.md")),
    sectionHeader("2. Checklist"),
    ...markdownToChildren(readMd("HOMOLOGATION_CHECKLIST.md")),
    sectionHeader("3. Visual evidence (screenshots)"),
  ];

  const folders = [
    ["01-pipeline-core", "F1 — Pipeline, intake, human review"],
    ["02-model-risk", "F2 — Model Risk"],
    ["03-aml-solvency", "F3 — AML and solvency"],
    ["04-narrative-ai", "F4 — AI Narrative"],
    ["05-monitoring", "F5 — EWI Monitoring"],
    ["06-audit", "Append-only audit"],
    ["07-regulatory-exports", "Regulatory exports"],
    ["08-manual-data", "Conditional manual entry"],
    ["10-security", "Pen test"],
  ];

  for (const [folder, title] of folders) {
    const shots = collectScreenshots(folder);
    if (shots.length === 0) continue;
    children.push(new Paragraph({ children: [new PageBreak()] }));
    children.push(sectionSub(title));
    for (const shot of shots) {
      children.push(...addImageSection(shot.path, shot.caption));
    }
  }

  children.push(new Paragraph({ children: [new PageBreak()] }));
  children.push(sectionHeader("4. Signatures"));
  children.push(
    new Table({
      width: { size: 100, type: WidthType.PERCENTAGE },
      rows: [
        new TableRow({
          tableHeader: true,
          children: ["Role", "Name", "Signature", "Date"].map(
            (h) =>
              new TableCell({
                shading: { type: ShadingType.CLEAR, fill: "1F4E79" },
                children: [new Paragraph({ children: [new TextRun({ text: h, bold: true, color: "FFFFFF" })] })],
              })
          ),
        }),
        ...["Technical lead", "Compliance", "Model validator", "DPO"].map(
          (role) =>
            new TableRow({
              children: [role, "", "", ""].map(
                (c) =>
                  new TableCell({
                    children: [new Paragraph({ children: [new TextRun(c)], spacing: { before: 400, after: 400 } })],
                  })
              ),
            })
        ),
      ],
    })
  );

  const doc = new Document({
    creator: "CreditAI Platform",
    title: "Evidence Dossier",
    sections: [{ children }],
  });
  await writeDocument(doc, path.join(OUTPUT, "08_Evidence_Dossier_Homologation.docx"));
}

async function generateComplianceDoc() {
  const files = [
    ["compliance/model-risk-policy.md", "Model Risk Policy"],
    ["compliance/aml-solvency-policy.md", "AML and Solvency Policy"],
    ["compliance/narrative-ai-policy.md", "AI Narrative Policy"],
    ["compliance/post-concession-monitoring-policy.md", "Post-Origination Monitoring"],
    ["compliance/dpia-credit-scoring.md", "DPIA Scoring"],
    ["compliance/ropa.md", "RoPA"],
    ["architecture/ADR-001-llm-scoring-separation.md", "ADR-001 LLM/Scoring"],
    ["SECURITY_PEN_TEST_CHECKLIST.md", "Pen Test Checklist"],
  ];

  const children = [
    ...createCoverPage("Policies and Compliance", "F1–F5, GDPR (RGPD), model risk and security", META),
  ];

  for (const [rel, title] of files) {
    const full = path.join(DOCS, rel);
    if (!fs.existsSync(full)) continue;
    children.push(new Paragraph({ children: [new PageBreak()] }));
    children.push(sectionHeader(title));
    children.push(...markdownToChildren(fs.readFileSync(full, "utf8")));
  }

  const doc = new Document({
    creator: "CreditAI Platform",
    title: "Compliance Policies",
    sections: [{ children }],
  });
  await writeDocument(doc, path.join(OUTPUT, "07_Compliance_Policies.docx"));
}

async function main() {
  console.log("CreditAI — Generating .docx documentation\n");
  fs.mkdirSync(OUTPUT, { recursive: true });

  const standardDocs = [
    {
      file: "01_Application_Documentation_CreditAI.docx",
      md: "APPLICATION_DOCUMENTATION.md",
      title: "Application Documentation",
      subtitle: "Architecture, stack, flows, APIs and security",
    },
    {
      file: "02_Feature_Catalog.docx",
      md: "FEATURE_CATALOG.md",
      title: "Feature Catalog",
      subtitle: "Modules, APIs and legal basis",
    },
    {
      file: "03_Operations_and_Homologation.docx",
      md: "OPERATIONS_AND_HOMOLOGATION.md",
      title: "Operations and Homologation",
      subtitle: "Deployment, runbooks, E2E and dossier",
    },
    {
      file: "04_Institutional_Requirements_Matrix.docx",
      md: "INSTITUTIONAL_REQUIREMENTS_MATRIX.md",
      title: "Institutional Requirements Matrix",
      subtitle: "Requirement → implementation → evidence",
    },
    {
      file: "06_Homologation_Checklist.docx",
      md: "HOMOLOGATION_CHECKLIST.md",
      title: "Homologation Checklist",
      subtitle: "F1–F5, GDPR (RGPD), execution and operations",
    },
  ];

  for (const spec of standardDocs) {
    const doc = createStandardDocument({
      title: spec.title,
      subtitle: spec.subtitle,
      meta: META,
      mdPath: path.join(DOCS, spec.md),
      repoRoot: REPO_ROOT,
    });
    await writeDocument(doc, path.join(OUTPUT, spec.file));
  }

  await generateTestReport();
  await generateComplianceDoc();
  await generateEvidenceDossier();

  const indexMd = `# Index — Official Documentation (.docx)

Generated on ${new Date().toISOString().slice(0, 10)}.

| # | File | Content |
|---|------|---------|
| 01 | 01_Application_Documentation_CreditAI.docx | Architecture and application |
| 02 | 02_Feature_Catalog.docx | Feature catalog |
| 03 | 03_Operations_and_Homologation.docx | Deployment and homologation |
| 04 | 04_Institutional_Requirements_Matrix.docx | Institutional matrix |
| 05 | 05_E2E_Test_Report_Homologation.docx | E2E tests and record |
| 06 | 06_Homologation_Checklist.docx | F1–F5 checklist |
| 07 | 07_Compliance_Policies.docx | Compliance policies |
| 08 | 08_Evidence_Dossier_Homologation.docx | Screenshots + signatures |

## Regenerate

\`\`\`powershell
cd scripts/generate-docx-docs
npm install
npm run generate
\`\`\`
`;
  fs.writeFileSync(path.join(OUTPUT, "README.md"), indexMd);
  console.log(`\nCompleted — ${standardDocs.length + 3} documents in docs/docx/`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});

#!/usr/bin/env node
/**
 * Gera documentação oficial CreditAI em .docx a partir de docs/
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
  ["Versão", "Junho 2026"],
  ["Classificação", "Confidencial — Uso interno / Homologação institucional"],
  ["Data de geração", new Date().toISOString().slice(0, 10)],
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
  const e2eMd = readMd("E2E_HOMOLOGACAO.md");
  const registoAuto = latestFile(path.join(DOSSIER, "09-e2e"), "^REGISTO_EXECUCAO_.*\\.md$");
  const registoUi = latestFile(path.join(DOSSIER, "09-e2e"), "^REGISTO_UI_.*\\.md$");
  const trx = latestFile(path.join(DOSSIER, "09-e2e"), "^test-results-.*\\.trx$");

  const children = [
    ...createCoverPage(
      "Relatório de Testes E2E",
      "Testes automatizados e evidências de homologação CreditAI",
      META
    ),
    sectionHeader("1. Resumo executivo"),
    new Paragraph({
      children: [
        new TextRun(
          "Consolidação dos testes dotnet test, gate MRM (CreditAI.MrmGate) e cenários E2E documentados em docs/E2E_HOMOLOGACAO.md."
        ),
      ],
    }),
    new Paragraph({
      spacing: { before: 200 },
      children: [new TextRun({ text: "Artefactos mais recentes:", bold: true })],
    }),
    ...markdownToChildren(`
| Item | Ficheiro |
|------|----------|
| TRX | ${trx ? `docs/dossier/09-e2e/${trx}` : "(executar generate-homologation-evidence.ps1)"} |
| Registo auto | ${registoAuto ? `docs/dossier/09-e2e/${registoAuto}` : "—"} |
| Registo UI | ${registoUi ? `docs/dossier/09-e2e/${registoUi}` : "—"} |
`),
    sectionHeader("2. Cenários E2E — Registo"),
    ...markdownToChildren(e2eMd.split("## Registo de execução")[1]?.split("---")[0] || e2eMd),
  ];

  if (registoAuto) {
    children.push(sectionHeader("3. Registo execução automatizada"));
    children.push(...markdownToChildren(readMd(`dossier/09-e2e/${registoAuto}`)));
  }
  if (registoUi) {
    children.push(sectionHeader("4. Registo execução UI (Playwright)"));
    children.push(...markdownToChildren(readMd(`dossier/09-e2e/${registoUi}`)));
  }

  children.push(sectionHeader("5. Comandos"));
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
    title: "Relatório de Testes E2E",
    sections: [{ children }],
  });
  await writeDocument(doc, path.join(OUTPUT, "05_Relatorio_Testes_E2E_Homologacao.docx"));
}

async function generateEvidenceDossier() {
  const children = [
    ...createCoverPage(
      "Dossier de Evidências",
      "Homologação institucional — F1–F5 CreditAI",
      META
    ),
    sectionHeader("1. Estrutura"),
    ...markdownToChildren(readMd("dossier/README.md")),
    sectionHeader("2. Checklist"),
    ...markdownToChildren(readMd("CHECKLIST_HOMOLOGACAO_CREDITAI.md")),
    sectionHeader("3. Evidências visuais (screenshots)"),
  ];

  const folders = [
    ["01-pipeline-core", "F1 — Pipeline, intake, human review"],
    ["02-model-risk", "F2 — Model Risk"],
    ["03-aml-solvency", "F3 — AML e solvabilidade"],
    ["04-narrative-ai", "F4 — Narrativa IA"],
    ["05-monitoring", "F5 — Monitorização EWI"],
    ["06-audit", "Auditoria append-only"],
    ["07-regulatory-exports", "Exports regulatórios"],
    ["08-manual-data", "Entrada manual condicionada"],
    ["10-seguranca", "Pen test"],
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
  children.push(sectionHeader("4. Assinaturas"));
  children.push(
    new Table({
      width: { size: 100, type: WidthType.PERCENTAGE },
      rows: [
        new TableRow({
          tableHeader: true,
          children: ["Função", "Nome", "Assinatura", "Data"].map(
            (h) =>
              new TableCell({
                shading: { type: ShadingType.CLEAR, fill: "1F4E79" },
                children: [new Paragraph({ children: [new TextRun({ text: h, bold: true, color: "FFFFFF" })] })],
              })
          ),
        }),
        ...["Responsável técnico", "Compliance", "Model validator", "DPO"].map(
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
    title: "Dossier de Evidências",
    sections: [{ children }],
  });
  await writeDocument(doc, path.join(OUTPUT, "08_Dossier_Evidencias_Homologacao.docx"));
}

async function generateComplianceDoc() {
  const files = [
    ["compliance/model-risk-policy.md", "Política Model Risk"],
    ["compliance/aml-solvency-policy.md", "Política AML e Solvabilidade"],
    ["compliance/narrative-ai-policy.md", "Política IA Narrativa"],
    ["compliance/post-concession-monitoring-policy.md", "Monitorização pós-concessão"],
    ["compliance/dpia-credit-scoring.md", "DPIA Scoring"],
    ["compliance/ropa.md", "ROPA"],
    ["architecture/ADR-001-llm-scoring-separation.md", "ADR-001 LLM/Scoring"],
    ["SECURITY_PEN_TEST_CHECKLIST.md", "Checklist Pen Test"],
  ];

  const children = [
    ...createCoverPage("Políticas e Conformidade", "F1–F5, RGPD, model risk e segurança", META),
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
    title: "Políticas de Conformidade",
    sections: [{ children }],
  });
  await writeDocument(doc, path.join(OUTPUT, "07_Politicas_Conformidade.docx"));
}

async function main() {
  console.log("CreditAI — Geração de documentação .docx\n");
  fs.mkdirSync(OUTPUT, { recursive: true });

  const standardDocs = [
    {
      file: "01_Documentacao_Aplicacao_CreditAI.docx",
      md: "DOCUMENTACAO_APLICACAO.md",
      title: "Documentação da Aplicação",
      subtitle: "Arquitetura, stack, fluxos, APIs e segurança",
    },
    {
      file: "02_Catalogo_Funcionalidades.docx",
      md: "CATALOGO_FUNCIONALIDADES.md",
      title: "Catálogo de Funcionalidades",
      subtitle: "Módulos, APIs e base legal",
    },
    {
      file: "03_Operacoes_e_Homologacao.docx",
      md: "OPERACOES_E_HOMOLOGACAO.md",
      title: "Operações e Homologação",
      subtitle: "Deploy, runbooks, E2E e dossier",
    },
    {
      file: "04_Matriz_Requisitos_Institucionais.docx",
      md: "MATRIZ_REQUISITOS_INSTITUCIONAIS.md",
      title: "Matriz de Requisitos Institucionais",
      subtitle: "Requisito → implementação → evidência",
    },
    {
      file: "06_Checklist_Homologacao_CreditAI.docx",
      md: "CHECKLIST_HOMOLOGACAO_CREDITAI.md",
      title: "Checklist de Homologação",
      subtitle: "F1–F5, RGPD, execução e operacional",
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

  const indexMd = `# Índice — Documentação Oficial (.docx)

Gerado em ${new Date().toISOString().slice(0, 10)}.

| # | Ficheiro | Conteúdo |
|---|----------|----------|
| 01 | 01_Documentacao_Aplicacao_CreditAI.docx | Arquitetura e aplicação |
| 02 | 02_Catalogo_Funcionalidades.docx | Catálogo de features |
| 03 | 03_Operacoes_e_Homologacao.docx | Deploy e homologação |
| 04 | 04_Matriz_Requisitos_Institucionais.docx | Matriz institucional |
| 05 | 05_Relatorio_Testes_E2E_Homologacao.docx | Testes e registo E2E |
| 06 | 06_Checklist_Homologacao_CreditAI.docx | Checklist F1–F5 |
| 07 | 07_Politicas_Conformidade.docx | Políticas compliance |
| 08 | 08_Dossier_Evidencias_Homologacao.docx | Screenshots + assinaturas |

## Regenerar

\`\`\`powershell
cd scripts/generate-docx-docs
npm install
npm run generate
\`\`\`
`;
  fs.writeFileSync(path.join(OUTPUT, "README.md"), indexMd);
  console.log(`\nConcluído — ${standardDocs.length + 3} documentos em docs/docx/`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});

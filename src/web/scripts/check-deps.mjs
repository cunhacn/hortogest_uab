/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Verifica que as dependências do package.json estão instaladas (ex.: depois de atualizar para uma versão nova do código)
// e explica o que fazer, em vez dos erros «Cannot find module» do TypeScript ou do Vite.
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";

const pkg = JSON.parse(readFileSync("package.json", "utf8"));
const missing = Object.keys({ ...pkg.dependencies, ...pkg.devDependencies }).filter((d) => !existsSync(join("node_modules", d, "package.json")));
if (missing.length) {
  console.error(`\nFaltam dependências instaladas: ${missing.join(", ")}.\nExecute primeiro, na pasta src/web:  npm install\n`);
  process.exit(1);
}

/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { defineConfig } from "vitest/config";
// Testes da lógica offline (sincronização, regras de bordo) em Node, com SQLite nativo do Node (node:sqlite).
export default defineConfig({ test: { include: ["test/**/*.test.ts"], environment: "node" } });

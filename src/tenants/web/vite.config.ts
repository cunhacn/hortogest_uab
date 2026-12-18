/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// API de Gestão de Empresas em http://localhost:5090; o build vai para o wwwroot dessa API (mesma origem, cookie SameSite=Strict).
const api = process.env.HORTOGEST_OPS_API ?? "http://localhost:5090";
export default defineConfig({
  plugins: [react()],
  server: { port: 5174, proxy: { "/ops": api, "/health": api } },
  build: { outDir: "../HortoGest.Tenants.Api/wwwroot", emptyOutDir: true },
});

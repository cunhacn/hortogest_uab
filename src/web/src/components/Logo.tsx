/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";

/**
 * Logótipo (PLT-RF-014): o da empresa (carregado na Gestão de Empresas) ou, sem logótipo próprio, o do produto em
 * /logo.svg — gerado num só passo por `python3 tools/brand.py <imagem>`.
 */
export function Logo({
  src,
  size = 30,
  alt = "Logótipo",
  className = "logo-img",
}: {
  src?: string | null;
  size?: number;
  alt?: string;
  className?: string;
}) {
  const [failed, setFailed] = useState(false);
  const url = !src || failed ? "/logo.svg" : src;
  return (
    <img
      className={className}
      src={url}
      alt={alt}
      width={size}
      height={size}
      onError={() => setFailed(true)}
      style={{ width: size, height: size, objectFit: "contain" }}
    />
  );
}

/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { Image } from "react-native";
import type { TenantInfo } from "../../../shared/core/api";

// Logótipo do produto por omissão (gerado por tools/brand.py a partir de uma única imagem)
const DEFAULT = require("../../assets/logo.png");

/** Logótipo da empresa (servidor, com cache do Image) ou o do produto quando a empresa não tem logótipo ou sem rede. */
export function Logo({
  tenant,
  absolute,
  size = 32,
}: {
  tenant: TenantInfo | null | undefined;
  absolute: (p: string) => string;
  size?: number;
}) {
  const [failed, setFailed] = useState(false);
  const src =
    tenant?.hasLogo && !failed ? { uri: absolute(tenant.logoUrl) } : DEFAULT;
  return (
    <Image
      source={src}
      onError={() => setFailed(true)}
      style={{
        width: size,
        height: size,
        borderRadius: size / 5,
        backgroundColor: "#fff",
      }}
      resizeMode="contain"
      accessibilityLabel={tenant ? `Logótipo ${tenant.name}` : "HortoGest"}
    />
  );
}

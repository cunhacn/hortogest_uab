/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Plugin de configuração Expo: permite ligações http:// (servidor de desenvolvimento na rede local).
// Em produção a API deve usar https:// — retirar este plugin de app.json quando o servidor tiver TLS.
const { withAndroidManifest } = require("expo/config-plugins");

module.exports = function withCleartext(config) {
  return withAndroidManifest(config, (c) => {
    const app = c.modResults.manifest.application?.[0];
    if (app) app.$["android:usesCleartextTraffic"] = "true";
    return c;
  });
};

/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { expect, test } from "@playwright/test";
import { login } from "./auth";

// Pré-visualização de desenvolvimento: PAGES="/fleet,/fleet/1" USER_LOGIN=admin SHOTS_DIR=… npx playwright test zz-preview
const pages = (process.env.PAGES ?? "").split(",").filter(Boolean);
test.skip(pages.length === 0, "sem PAGES");
test("pré-visualizar páginas", async ({ page }) => {
  test.setTimeout(600_000);
  page.setDefaultTimeout(15_000);
  const errors: string[] = [];
  page.on("console", (m) => 
    { 
      if (m.type() === "error") 
        errors.push(`${page.url()} ${m.text()}`); 
    });

  page.on("pageerror", (e) => errors.push(`${page.url()} ${e.message}`));
  await login(page, process.env.USER_LOGIN ?? "admin");
  // entrada: "/x" ou "/x|Separador|Botão:Texto" — clica em separadores (ou botões) e tira uma captura de cada passo
  for (const entry of pages) {

    const [p, ...steps] = entry.split("|");

    await page.goto(p);
    await page.waitForLoadState("networkidle");
    await page.waitForTimeout(800);

    const snap = async (suffix: string) => {
      const boxes = await page.locator(".banner.r[role=alert]").allTextContents();
      if (boxes.length) 
        errors.push(`${p}${suffix} ERRO NA PÁGINA: ${boxes.join(" | ")}`);
      await page.screenshot({  
          path: `${process.env.SHOTS_DIR ?? "/tmp"}/pv_${(p + suffix).replace(/[^a-z0-9]+/gi, "_")}.png`, fullPage: true 
        });
    };
    await snap("");
    for (const st of steps) {
      // passos sem captura: sel:#id=Rótulo, chk:Texto da linha, fill:#id=valor, lk:#id=texto (pesquisa); shot:nome tira a captura
      const [k, rest = ""] = [st.slice(0, st.indexOf(":")), st.slice(st.indexOf(":") + 1)];
      const [sel, val = ""] = rest.split("=");

      if (k === "sel") { 
        await page.locator(sel).selectOption({ label: val }); 
        await page.waitForTimeout(600); 
        continue; 
      }

      if (k === "chk") { 
        await page.locator("tr", { hasText: rest }).locator("input[type=checkbox]").first().check(); 
        await page.waitForTimeout(400); 
        continue; 
      }

      if (k === "fill") { 
        await page.locator(sel).fill(val); 
        await page.waitForTimeout(400); 
        continue; 
      }

      if (k === "lk") { 
        await page.locator(sel).click(); 
        await page.locator(sel).fill(val); 
        await page.locator(".dropdown.lookup [role=option]").first().click(); 
        await page.waitForTimeout(600); 
        continue; 
      }

      if (k === "dlg") { 
        await page.locator("[role=dialog], .modal").getByRole("button", { name: rest, exact: true }).last().click(); 
        await page.waitForLoadState("networkidle"); 
        await page.waitForTimeout(1200); 
        continue; 
      }

      if (k === "btnp") { 
        await page.getByRole("button", { name: new RegExp(`^${rest.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")}`) }).first().click(); 
        await page.waitForLoadState("networkidle"); 
        await page.waitForTimeout(1200); 
        continue; 
      }

      if (k === "shot") { 
        await page.waitForLoadState("networkidle"); 
        await page.waitForTimeout(900); 
        await snap(`_${rest}`); 
        continue; 
      }
      if (st.startsWith("btn:")) 
        await page.getByRole("button", { name: st.slice(4), exact: true }).first().click();
      else if (st.startsWith("close")) 
        await page.keyboard.press("Escape");
      else 
        await page.getByRole("tab", { name: st }).or(page.locator(".tabs button", { hasText: st })).first().click();

      await page.waitForLoadState("networkidle");
      await page.waitForTimeout(700);
      await snap(`_${st}`);

    }

  }
  console.log("ERROS:\n" + errors.join("\n"));
  expect(true).toBe(true);

});

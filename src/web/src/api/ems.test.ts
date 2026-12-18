/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, expect, it } from "vitest";
import { ApiError } from "./client";
import { enqueue, fitWithin, flushQueue, readQueue, type KV, type Sender } from "./ems";

const mem = (): KV => { 
  const m = new Map<string, string>(); 
  return { 
    getItem: (k) => m.get(k) ?? null, 
    setItem: (k, v) => void m.set(k, v) 
  }; 
};

const PNG = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

describe("EMS — comprovativos e fila offline do telemóvel (EMS-RN-001/004)", () => {
  it("redimensiona mantendo a proporção", () => {
    expect(fitWithin(4000, 3000, 1600)).toEqual({ w: 1600, h: 1200 });
    expect(fitWithin(800, 600, 1600)).toEqual({ w: 800, h: 600 });
  });

  it("envia comprovativo → despesa → submissão e esvazia a fila", async () => {
    const kv = mem();
    const calls: string[] = [];
    const send: Sender = { 
      upload: async () => { 
        calls.push("upload"); 
        return "att-1"; 
      }, 
      create: async (b) => { 
        calls.push(`create:${b.receiptUid}`); 
      }, 
      submit: async (u) => { 
        calls.push(`submit:${u}`); 
      } 
    };
    enqueue({ 
      uid: "u1", 
      body: { description: "Gelo" }, 
      receipt: PNG, 
      submit: true, 
      queuedAt: "x" }, kv);
    expect(await flushQueue(send, kv)).toMatchObject({ sent: 1, left: 0 });
    expect(calls).toEqual(["upload", "create:att-1", "submit:u1"]);
  });

  it("sem rede mantém a fila; o comprovativo já enviado não é reenviado", async () => {
    const kv = mem();
    let n = 0;

    const offline: Sender = { 
      upload: async () => { n++; return "att-9"; }, 
      create: async () => { throw new TypeError("Failed to fetch"); }, 
      submit: async () => undefined 
    };

    enqueue({ 
      uid: "u2", 
      body: { description: "Rancho" }, 
      receipt: PNG, 
      submit: true, 
      queuedAt: "x" }, kv);

    expect(await flushQueue(offline, kv)).toMatchObject({ sent: 0, left: 1 });

    expect(readQueue(kv)[0].body.receiptUid).toBe("att-9");

    const ok: Sender = { 
      upload: async () => { n++; return "nunca"; }, 
      create: async (b) => expect(b.receiptUid).toBe("att-9"), 
      submit: async () => undefined 
    };
    
    expect(await flushQueue(ok, kv)).toMatchObject({ sent: 1, left: 0 });
    expect(n).toBe(1);
    
  });

  it("erro de regra na criação fica no item; na submissão a despesa fica em rascunho", async () => {
    const kv = mem();
    const bad: Sender = { upload: async () => "a", create: async () => { throw new ApiError(422, "x", [{ ruleId: "EMSR-005", message: "Sem câmbio" }]); }, submit: async () => undefined };
    enqueue({ uid: "u3", body: { description: "USD" }, submit: false, queuedAt: "x" }, kv);
    await flushQueue(bad, kv);
    expect(readQueue(kv)[0].error).toContain("EMSR-005");
    const kv2 = mem();
    const subFail: Sender = { upload: async () => "a", create: async () => undefined, submit: async () => { throw new ApiError(422, "x", [{ ruleId: "EMSR-006", message: "Litros" }]); } };
    enqueue({ uid: "u4", body: { description: "Gasóleo" }, submit: true, queuedAt: "x" }, kv2);
    const r = await flushQueue(subFail, kv2);
    expect(r).toMatchObject({ failed: 1, left: 0 });
    expect(r.drafts[0]).toContain("EMSR-006");
  });
});

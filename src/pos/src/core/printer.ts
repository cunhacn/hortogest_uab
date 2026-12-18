/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Abstração da impressora do POS. A impressora interna da Sunmi V2 PRO é acedida por um módulo nativo
// (binding a escolher na compilação; não testável neste ambiente). Sem módulo, o talão fica em pré-visualização.
import { toBase64 } from "../../../domain-ts/src/shared/crypto.ts";

export interface Printer {
  readonly name: string;
  available(): Promise<boolean>;
  /** Envia bytes ESC/POS crus. */
  printRaw(bytes: Uint8Array): Promise<void>;
}

/** Interface mínima esperada de um módulo nativo Sunmi (ex.: método sendRAWData(base64) do serviço InnerPrinter). A CONFIRMAR no equipamento. */
export interface SunmiNative {
  sendRAWData(base64: string): Promise<void> | void;
  getPrinterStatus?(): Promise<number>;
}

export class SunmiPrinter implements Printer {
  readonly name = "Sunmi (impressora interna)";
  constructor(private native: SunmiNative | null) {}
  async available() {
    if (!this.native) return false;
    if (!this.native.getPrinterStatus) return true;
    return (await this.native.getPrinterStatus()) === 1; // 1 = pronta (documentação Sunmi)
  }
  async printRaw(bytes: Uint8Array) {
    if (!this.native)
      throw new Error("Impressora indisponível neste dispositivo.");
    await this.native.sendRAWData(toBase64(bytes));
  }
}

/** Impressora de teste: guarda os trabalhos em memória. */
export class MemoryPrinter implements Printer {
  readonly name = "Memória (testes)";
  jobs: Uint8Array[] = [];
  async available() {
    return true;
  }
  async printRaw(bytes: Uint8Array) {
    this.jobs.push(bytes);
  }
}

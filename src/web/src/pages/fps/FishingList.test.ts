/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, expect, it } from "vitest";
import { calendarDays } from "./FishingList";

const key = (d: Date) => `${d.getFullYear()}-${d.getMonth() + 1}-${d.getDate()}`;

describe("Calendário de pescas — dias mostrados", () => {
  it("mês de outubro de 2026: semanas completas de segunda a domingo, sem dias repetidos na mudança da hora (25/10)", () => {
    const days = calendarDays(new Date(2026, 9, 24), "month");
    expect(days.length % 7).toBe(0);
    expect(days[0].getDay()).toBe(1);                                   // segunda-feira
    expect(days[days.length - 1].getDay()).toBe(0);                     // domingo
    expect(new Set(days.map(key)).size).toBe(days.length);              // nenhum dia duplicado
    expect(days.map(key)).toContain("2026-10-25");
    expect(days.map(key)).toContain("2026-10-26");
    expect(days.map(key)).toContain("2026-10-31");
  });

  it("quinzena: 14 dias seguidos a partir da segunda-feira, atravessando a mudança da hora", () => {
    const days = calendarDays(new Date(2026, 9, 24), "weeks");
    expect(days).toHaveLength(14);
    expect(key(days[0])).toBe("2026-10-19");
    expect(key(days[13])).toBe("2026-11-1");
    expect(new Set(days.map(key)).size).toBe(14);
  });

  it("fevereiro e meses que começam ao domingo", () => {
    const feb = calendarDays(new Date(2026, 1, 10), "month");
    expect(key(feb[0])).toBe("2026-1-26");
    expect(key(feb[feb.length - 1])).toBe("2026-3-1");
    const mar = calendarDays(new Date(2026, 2, 1), "month");           // 1/3/2026 é domingo
    expect(key(mar[0])).toBe("2026-2-23");
  });
});

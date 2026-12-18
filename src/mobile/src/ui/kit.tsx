/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Componentes do sistema de design "Maré" para tablet e telemóvel (alvos de toque ≥ 48 px, contraste para uso ao sol).
import type { ReactNode } from "react";
import { ActivityIndicator, Pressable, StyleSheet, Text, TextInput, View, useWindowDimensions, type TextInputProps, type ViewStyle } from "react-native";

/** Ecrã estreito (telemóvel na vertical): os layouts passam a uma coluna e os espaçamentos diminuem. */
export const COMPACT_MAX_WIDTH = 720;
export function useCompact() {
  const { width } = useWindowDimensions();
  return width < COMPACT_MAX_WIDTH;
}

export const C = {
  ocean900: "#062F40", ocean700: "#0B4F6C", ocean500: "#1F7A9C", ocean100: "#E3F0F6", ocean50: "#F2F8FB",
  teal600: "#138A63", teal100: "#DDF3EA", amber600: "#B97F00", amber100: "#FFF3D1", red600: "#C0392B", red100: "#FBE4E1",
  ink: "#14212B", ink2: "#44535F", ink3: "#6B7A86", line: "#DCE3E8", bg: "#F5F7F9", card: "#FFFFFF",
};

export function Btn({ title, onPress, kind = "default", disabled, big, busy, style }: { title: string; onPress: () => void; kind?: "default" | "pri" | "ok" | "danger" | "warn"; disabled?: boolean; big?: boolean; busy?: boolean; style?: ViewStyle }) {
  const bg = { default: C.card, pri: C.ocean700, ok: C.teal600, danger: C.card, warn: C.amber600 }[kind];
  const fg = { default: C.ink, pri: "#fff", ok: "#fff", danger: C.red600, warn: "#fff" }[kind];
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={title} disabled={disabled || busy} onPress={onPress}
      style={({ pressed }) => [s.btn, big && s.big, { backgroundColor: bg, borderColor: kind === "default" || kind === "danger" ? C.line : bg, opacity: disabled ? 0.5 : pressed ? 0.85 : 1 }, style]}>
      {busy ? <ActivityIndicator color={fg} /> : <Text style={[s.btnText, big && { fontSize: 18 }, { color: fg }]}>{title}</Text>}
    </Pressable>
  );
}

export const Card = ({ title, right, children, style }: { title?: string; right?: ReactNode; children: ReactNode; style?: ViewStyle }) => (
  <View style={[s.card, style]}>
    {title && <View style={s.cardH}><Text style={[s.h2, { flexShrink: 1 }]}>{title}</Text>{right}</View>}
    {children}
  </View>
);

export function Field({ label, hint, ...p }: TextInputProps & { label: string; hint?: string }) {
  return (
    <View style={{ gap: 6, flexGrow: 1, flexShrink: 0, minWidth: 160 }}>
      <Text style={s.label}>{label}</Text>
      <TextInput accessibilityLabel={label} placeholderTextColor={C.ink3} {...p} style={[s.input, p.multiline && { height: 90, textAlignVertical: "top", paddingTop: 10 }, p.style]} />
      {hint && <Text style={s.small}>{hint}</Text>}
    </View>
  );
}

export const Chip = ({ text, kind = "n" }: { text: string; kind?: "g" | "a" | "r" | "b" | "n" }) => {
  const m = { g: [C.teal100, C.teal600], a: [C.amber100, C.amber600], r: [C.red100, C.red600], b: [C.ocean100, C.ocean700], n: ["#EEF1F4", C.ink2] }[kind];
  return <View style={[s.chip, { backgroundColor: m[0] }]}><Text style={{ color: m[1], fontWeight: "700", fontSize: 13 }}>{text}</Text></View>;
};

export const Banner = ({ text, kind = "b" }: { text: string; kind?: "a" | "r" | "b" | "g" }) => {
  const m = { a: [C.amber100, "#7A5600"], r: [C.red100, "#8A2318"], b: [C.ocean100, C.ocean900], g: [C.teal100, C.teal600] }[kind];
  return <View style={[s.banner, { backgroundColor: m[0] }]}><Text style={{ color: m[1], fontSize: 15, fontWeight: "600" }}>{text}</Text></View>;
};

/** Seletor de opções em botões (melhor do que listas pendentes com luvas/mãos molhadas). */
export function Choice<T extends string | number>({ label, options, value, onChange }: { label: string; options: { value: T; label: string }[]; value: T | null; onChange: (v: T) => void }) {
  return (
    <View style={{ gap: 6 }}>
      <Text style={s.label}>{label}</Text>
      <View style={{ flexDirection: "row", flexWrap: "wrap", gap: 8 }}>
        {options.map((o) => (
          <Pressable key={String(o.value)} accessibilityRole="radio" accessibilityState={{ selected: o.value === value }} onPress={() => onChange(o.value)}
            style={[s.opt, o.value === value && { backgroundColor: C.ocean700, borderColor: C.ocean700 }]}>
            <Text style={{ color: o.value === value ? "#fff" : C.ink, fontWeight: "600", fontSize: 15 }}>{o.label}</Text>
          </Pressable>
        ))}
      </View>
    </View>
  );
}

/** Interruptor grande sim/não (presenças). */
export function Toggle({ label, sub, value, onChange }: { label: string; sub?: string; value: boolean | null; onChange: (v: boolean) => void }) {
  return (
    <View style={s.toggleRow}>
      <View style={{ flexGrow: 1, flexBasis: 140 }}><Text style={{ fontSize: 16, fontWeight: "700", color: C.ink }}>{label}</Text>{sub && <Text style={s.small}>{sub}</Text>}</View>
      <Pressable accessibilityLabel={`${label} presente`} onPress={() => onChange(true)} style={[s.yn, value === true && { backgroundColor: C.teal600, borderColor: C.teal600 }]}><Text style={{ color: value === true ? "#fff" : C.ink, fontWeight: "700" }}>Presente</Text></Pressable>
      <Pressable accessibilityLabel={`${label} faltou`} onPress={() => onChange(false)} style={[s.yn, value === false && { backgroundColor: C.red600, borderColor: C.red600 }]}><Text style={{ color: value === false ? "#fff" : C.ink, fontWeight: "700" }}>Faltou</Text></Pressable>
    </View>
  );
}

export const s = StyleSheet.create({
  screen: { flex: 1, backgroundColor: C.bg },
  head: { backgroundColor: C.ocean700, paddingHorizontal: 20, paddingVertical: 14, flexDirection: "row", alignItems: "center", gap: 14 },
  headT: { color: "#fff", fontSize: 20, fontWeight: "700" },
  body: { padding: 14, gap: 14 },
  row: { flexDirection: "row", gap: 14, flexWrap: "wrap" },
  card: { backgroundColor: C.card, borderColor: C.line, borderWidth: 1, borderRadius: 14, padding: 16, gap: 12 },
  cardH: { flexDirection: "row", flexWrap: "wrap", justifyContent: "space-between", alignItems: "center", gap: 8 },
  h1: { fontSize: 24, fontWeight: "700", color: C.ink }, h2: { fontSize: 17, fontWeight: "700", color: C.ink },
  label: { fontSize: 13, fontWeight: "700", color: C.ink2 }, small: { fontSize: 13, color: C.ink3 }, text: { fontSize: 15, color: C.ink },
  input: { height: 52, borderColor: C.line, borderWidth: 1, borderRadius: 10, paddingHorizontal: 14, backgroundColor: "#fff", fontSize: 18, color: C.ink },
  btn: { minHeight: 48, paddingHorizontal: 18, borderRadius: 10, borderWidth: 1, alignItems: "center", justifyContent: "center" },
  big: { minHeight: 64, borderRadius: 14, paddingHorizontal: 24 },
  btnText: { fontSize: 16, fontWeight: "700" },
  chip: { borderRadius: 12, paddingHorizontal: 10, paddingVertical: 3, alignSelf: "flex-start" },
  banner: { borderRadius: 10, padding: 12 },
  opt: { borderWidth: 1, borderColor: C.line, borderRadius: 10, paddingHorizontal: 14, minHeight: 48, justifyContent: "center", backgroundColor: "#fff" },
  toggleRow: { flexDirection: "row", flexWrap: "wrap", alignItems: "center", gap: 10, paddingVertical: 8, borderBottomColor: "#EEF1F4", borderBottomWidth: 1 },
  yn: { borderWidth: 1, borderColor: C.line, borderRadius: 10, minHeight: 48, paddingHorizontal: 14, justifyContent: "center", backgroundColor: "#fff" },
});

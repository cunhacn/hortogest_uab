/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Componentes do sistema de design "Maré" para o POS em retrato (Sunmi V2 PRO, 5,99"): alvos de toque ≥ 48 px, contraste para uso ao sol.
import { useEffect, useState, type ReactNode } from "react";
import { parseQty } from "../screens/format";
import {
  ActivityIndicator,
  Pressable,
  StyleSheet,
  Text,
  TextInput,
  View,
  type TextInputProps,
  type ViewStyle,
} from "react-native";

export const C = {
  ocean900: "#062F40",
  ocean700: "#0B4F6C",
  ocean500: "#1F7A9C",
  ocean100: "#E3F0F6",
  ocean50: "#F2F8FB",
  teal600: "#138A63",
  teal100: "#DDF3EA",
  amber600: "#B97F00",
  amber100: "#FFF3D1",
  red600: "#C0392B",
  red100: "#FBE4E1",
  ink: "#14212B",
  ink2: "#44535F",
  ink3: "#6B7A86",
  line: "#DCE3E8",
  bg: "#F5F7F9",
  card: "#FFFFFF",
};

export function Btn({
  title,
  onPress,
  kind = "default",
  disabled,
  big,
  busy,
  style,
}: {
  title: string;
  onPress: () => void;
  kind?: "default" | "pri" | "ok" | "danger" | "warn";
  disabled?: boolean;
  big?: boolean;
  busy?: boolean;
  style?: ViewStyle;
}) {
  const bg = {
    default: C.card,
    pri: C.ocean700,
    ok: C.teal600,
    danger: C.card,
    warn: C.amber600,
  }[kind];
  const fg = {
    default: C.ink,
    pri: "#fff",
    ok: "#fff",
    danger: C.red600,
    warn: "#fff",
  }[kind];
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={title}
      disabled={disabled || busy}
      onPress={onPress}
      style={({ pressed }) => [
        s.btn,
        big && s.big,
        {
          backgroundColor: bg,
          borderColor: kind === "default" || kind === "danger" ? C.line : bg,
          opacity: disabled ? 0.5 : pressed ? 0.85 : 1,
        },
        style,
      ]}
    >
      {busy ? (
        <ActivityIndicator color={fg} />
      ) : (
        <Text style={[s.btnText, big && { fontSize: 18 }, { color: fg }]}>
          {title}
        </Text>
      )}
    </Pressable>
  );
}

export const Card = ({
  title,
  right,
  children,
  style,
}: {
  title?: string;
  right?: ReactNode;
  children: ReactNode;
  style?: ViewStyle;
}) => (
  <View style={[s.card, style]}>
    {title && (
      <View style={s.cardH}>
        <Text style={s.h2}>{title}</Text>
        {right}
      </View>
    )}
    {children}
  </View>
);

export function Field({
  label,
  hint,
  ...p
}: TextInputProps & { label: string; hint?: string }) {
  return (
    <View style={{ gap: 6, flexGrow: 1, minWidth: 140 }}>
      <Text style={s.label}>{label}</Text>
      <TextInput
        accessibilityLabel={label}
        placeholderTextColor={C.ink3}
        {...p}
        style={[
          s.input,
          p.multiline && {
            height: 90,
            textAlignVertical: "top",
            paddingTop: 10,
          },
          p.style,
        ]}
      />
      {hint && <Text style={s.small}>{hint}</Text>}
    </View>
  );
}

export const Chip = ({
  text,
  kind = "n",
}: {
  text: string;
  kind?: "g" | "a" | "r" | "b" | "n";
}) => {
  const m = {
    g: [C.teal100, C.teal600],
    a: [C.amber100, C.amber600],
    r: [C.red100, C.red600],
    b: [C.ocean100, C.ocean700],
    n: ["#EEF1F4", C.ink2],
  }[kind];
  return (
    <View style={[s.chip, { backgroundColor: m[0] }]}>
      <Text style={{ color: m[1], fontWeight: "700", fontSize: 13 }}>
        {text}
      </Text>
    </View>
  );
};

export const Banner = ({
  text,
  kind = "b",
}: {
  text: string;
  kind?: "a" | "r" | "b" | "g";
}) => {
  const m = {
    a: [C.amber100, "#7A5600"],
    r: [C.red100, "#8A2318"],
    b: [C.ocean100, C.ocean900],
    g: [C.teal100, C.teal600],
  }[kind];
  return (
    <View style={[s.banner, { backgroundColor: m[0] }]}>
      <Text style={{ color: m[1], fontSize: 15, fontWeight: "600" }}>
        {text}
      </Text>
    </View>
  );
};

/** Seletor de opções em botões (melhor do que listas pendentes com luvas/mãos molhadas). */
export function Choice<T extends string | number>({
  label,
  options,
  value,
  onChange,
}: {
  label: string;
  options: { value: T; label: string }[];
  value: T | null;
  onChange: (v: T) => void;
}) {
  return (
    <View style={{ gap: 6 }}>
      <Text style={s.label}>{label}</Text>
      <View style={{ flexDirection: "row", flexWrap: "wrap", gap: 8 }}>
        {options.map((o) => (
          <Pressable
            key={String(o.value)}
            accessibilityRole="radio"
            accessibilityState={{ selected: o.value === value }}
            onPress={() => onChange(o.value)}
            style={[
              s.opt,
              o.value === value && {
                backgroundColor: C.ocean700,
                borderColor: C.ocean700,
              },
            ]}
          >
            <Text
              style={{
                color: o.value === value ? "#fff" : C.ink,
                fontWeight: "600",
                fontSize: 15,
              }}
            >
              {o.label}
            </Text>
          </Pressable>
        ))}
      </View>
    </View>
  );
}

/** Quantidade com botões − / + ou escrita no teclado (caixas inteiras). */
export function Stepper({
  value,
  onChange,
  step = 1,
  label,
}: {
  value: number;
  onChange: (v: number) => void;
  step?: number;
  label: string;
}) {
  const show = (v: number) => String(v);
  const [text, setText] = useState(show(value));
  // acompanha as alterações feitas pelos botões ou de fora (ex.: limpar a venda)
  useEffect(() => {
    if (parseQty(text) !== value) setText(show(value));
  }, [value]); // eslint-disable-line react-hooks/exhaustive-deps
  const typed = (t: string) => {
    const clean = t.replace(/[^0-9]/g, ""); // só dígitos: não se vende meia caixa
    setText(clean);
    const q = parseQty(clean);
    if (q !== null) onChange(q);
  };
  return (
    <View style={{ flexDirection: "row", alignItems: "center", gap: 8 }}>
      <Pressable
        accessibilityLabel={`Menos ${label}`}
        onPress={() => onChange(Math.max(0, value - step))}
        style={s.step}
      >
        <Text style={s.stepT}>−</Text>
      </Pressable>
      <TextInput
        accessibilityLabel={label}
        value={text}
        onChangeText={typed}
        onBlur={() => setText(show(value))}
        selectTextOnFocus
        keyboardType="number-pad"
        inputMode="numeric"
        maxLength={5}
        style={{
          minWidth: 64,
          height: 52,
          textAlign: "center",
          fontSize: 22,
          fontWeight: "800",
          color: C.ink,
          borderWidth: 1,
          borderColor: C.line,
          borderRadius: 12,
          backgroundColor: "#fff",
          paddingHorizontal: 6,
        }}
      />
      <Pressable
        accessibilityLabel={`Mais ${label}`}
        onPress={() => onChange(value + step)}
        style={s.step}
      >
        <Text style={s.stepT}>+</Text>
      </Pressable>
    </View>
  );
}

/** Barra de separadores inferior (navegação principal do POS). */
export function TabBar<T extends string>({
  tabs,
  value,
  onChange,
}: {
  tabs: [T, string, string][];
  value: T;
  onChange: (t: T) => void;
}) {
  return (
    <View style={s.tabbar}>
      {tabs.map(([k, icon, label]) => (
        <Pressable
          key={k}
          accessibilityRole="tab"
          accessibilityState={{ selected: k === value }}
          onPress={() => onChange(k)}
          style={s.tab}
        >
          <Text
            style={{ fontSize: 20, color: k === value ? C.ocean700 : C.ink3 }}
          >
            {icon}
          </Text>
          <Text
            style={{
              fontSize: 12,
              fontWeight: "700",
              color: k === value ? C.ocean700 : C.ink3,
            }}
          >
            {label}
          </Text>
        </Pressable>
      ))}
    </View>
  );
}

/** Linha "rótulo ........ valor". */
export const KV = ({
  k,
  v,
  bold,
}: {
  k: string;
  v: string;
  bold?: boolean;
}) => (
  <View
    style={{ flexDirection: "row", justifyContent: "space-between", gap: 8 }}
  >
    <Text style={[s.text, bold && { fontWeight: "800" }]}>{k}</Text>
    <Text
      style={[
        s.text,
        { fontVariant: ["tabular-nums"] },
        bold && { fontWeight: "800" },
      ]}
    >
      {v}
    </Text>
  </View>
);

export const s = StyleSheet.create({
  screen: { flex: 1, backgroundColor: C.bg },
  head: {
    backgroundColor: C.ocean700,
    paddingHorizontal: 14,
    paddingVertical: 10,
    flexDirection: "row",
    alignItems: "center",
    gap: 10,
  },
  headT: { color: "#fff", fontSize: 18, fontWeight: "700" },
  body: { padding: 12, gap: 12, paddingBottom: 24 },
  row: { flexDirection: "row", gap: 14, flexWrap: "wrap" },
  card: {
    backgroundColor: C.card,
    borderColor: C.line,
    borderWidth: 1,
    borderRadius: 14,
    padding: 16,
    gap: 12,
  },
  cardH: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center",
  },
  h1: { fontSize: 24, fontWeight: "700", color: C.ink },
  h2: { fontSize: 17, fontWeight: "700", color: C.ink },
  label: { fontSize: 13, fontWeight: "700", color: C.ink2 },
  small: { fontSize: 13, color: C.ink3 },
  text: { fontSize: 15, color: C.ink },
  input: {
    height: 52,
    borderColor: C.line,
    borderWidth: 1,
    borderRadius: 10,
    paddingHorizontal: 14,
    backgroundColor: "#fff",
    fontSize: 18,
    color: C.ink,
  },
  btn: {
    minHeight: 48,
    paddingHorizontal: 18,
    borderRadius: 10,
    borderWidth: 1,
    alignItems: "center",
    justifyContent: "center",
  },
  big: { minHeight: 64, borderRadius: 14, paddingHorizontal: 24 },
  btnText: { fontSize: 16, fontWeight: "700" },
  chip: {
    borderRadius: 12,
    paddingHorizontal: 10,
    paddingVertical: 3,
    alignSelf: "flex-start",
  },
  banner: { borderRadius: 10, padding: 12 },
  opt: {
    borderWidth: 1,
    borderColor: C.line,
    borderRadius: 10,
    paddingHorizontal: 14,
    minHeight: 48,
    justifyContent: "center",
    backgroundColor: "#fff",
  },
  step: {
    width: 52,
    height: 52,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: C.line,
    backgroundColor: "#fff",
    alignItems: "center",
    justifyContent: "center",
  },
  stepT: { fontSize: 26, fontWeight: "800", color: C.ocean700 },
  tabbar: {
    flexDirection: "row",
    borderTopWidth: 1,
    borderTopColor: C.line,
    backgroundColor: "#fff",
  },
  tab: {
    flex: 1,
    alignItems: "center",
    paddingVertical: 8,
    gap: 2,
    minHeight: 56,
  },
  tile: {
    backgroundColor: "#fff",
    borderWidth: 1,
    borderColor: C.line,
    borderRadius: 14,
    padding: 12,
    gap: 6,
  },
  mono: { fontFamily: "monospace", fontSize: 12, color: C.ink },
});

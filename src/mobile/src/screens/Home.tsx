/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { FlatList, Pressable, Text, View } from "react-native";
import type { Row } from "../core/store";
import { Banner, C, Chip, s } from "../ui/kit";
import { fmt, STATUS } from "./format";

/** Lista de pescas da embarcação (FPS-RF-005): em curso, próximas e recentes. */
export function HomeScreen({
  fishing,
  onOpen,
  rejected,
}: {
  fishing: Row[];
  onOpen: (uid: string) => void;
  rejected: number;
}) {
  const current = fishing.find((f) => f.fis_status === "IN_PROGRESS");
  return (
    <View style={[s.body, { flex: 1 }]}>
      {rejected > 0 && (
        <Banner
          kind="r"
          text={`${rejected} registo(s) recusado(s) ou em conflito na última sincronização — veja "Sincronização".`}
        />
      )}
      {current && (
        <Banner
          kind="g"
          text={`Pesca em curso: ${String(current.fis_code)} desde ${fmt(current.fis_actual_departure_at)}`}
        />
      )}
      <FlatList
        data={fishing}
        keyExtractor={(f) => String(f.fis_uid)}
        contentContainerStyle={{ gap: 12 }}
        ListEmptyComponent={
          <Text style={[s.text, { textAlign: "center", padding: 40 }]}>
            Sem pescas sincronizadas para esta embarcação.
          </Text>
        }
        renderItem={({ item: f }) => {
          const st = STATUS[String(f.fis_status)] ?? {
            label: String(f.fis_status),
            chip: "n" as const,
          };
          return (
            <Pressable
              accessibilityRole="button"
              accessibilityLabel={`Abrir ${String(f.fis_code)}`}
              onPress={() => onOpen(String(f.fis_uid))}
              style={({ pressed }) => [
                s.card,
                {
                  flexDirection: "row",
                  flexWrap: "wrap",
                  alignItems: "center",
                  gap: 10,
                  opacity: pressed ? 0.8 : 1,
                },
                f.fis_status === "IN_PROGRESS" && {
                  borderColor: C.teal600,
                  borderWidth: 2,
                },
              ]}
            >
              <View style={{ flexGrow: 1, flexBasis: 220, gap: 4 }}>
                <Text style={s.h2}>{String(f.fis_code)}</Text>
                <Text style={s.small}>
                  Partida{" "}
                  {fmt(f.fis_actual_departure_at ?? f.fis_planned_departure_at)}{" "}
                  · regresso{" "}
                  {fmt(f.fis_actual_return_at ?? f.fis_planned_return_at)}
                </Text>
              </View>
              {f.fis_risk_level === "RED" && (
                <Chip kind="r" text="Risco vermelho" />
              )}
              {f.fis_risk_level === "AMBER" && (
                <Chip kind="a" text="Risco amarelo" />
              )}
              <Chip kind={st.chip} text={st.label} />
            </Pressable>
          );
        }}
      />
    </View>
  );
}

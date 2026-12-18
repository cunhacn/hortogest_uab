/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState, type ReactNode } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { ErrorBox, Field, Modal, useToast } from "./ui";

export type Opt = { value: string; label: string };
export type FieldSpec = {
  key: string;
  label: string;
  type?:
    | "text"
    | "number"
    | "date"
    | "datetime"
    | "select"
    | "checkbox"
    | "textarea"
    | "password";
  options?: Opt[];
  required?: boolean;
  full?: boolean;
  step?: string;
  hint?: ReactNode;
  /** Converte o valor da opção (string) para número ao gravar. */
  numeric?: boolean;
};

export type Values = Record<string, unknown>;

/** Converte valores do formulário para o corpo JSON esperado pela API. */
export function toBody(fields: FieldSpec[], v: Values): Values {
  const out: Values = { ...v };
  for (const f of fields) {
    const x = v[f.key];
    if (x === "" || x === undefined) out[f.key] = null;
    else if (f.type === "number" || (f.type === "select" && f.numeric))
      out[f.key] = x === null ? null : Number(x);
    else if (f.type === "datetime" && typeof x === "string")
      out[f.key] = new Date(x).toISOString();
  }
  return out;
}

export function FormFields({
  fields,
  v,
  onChange,
}: {
  fields: FieldSpec[];
  v: Values;
  onChange: (k: string, val: unknown) => void;
}) {
  return (
    <div className="form-grid">
      {fields.map((f) => {
        const val = v[f.key];
        const common = { id: `f-${f.key}`, name: f.key, required: f.required };
        let input: ReactNode;
        switch (f.type) {
          case "select":
            input = (
              <select
                className="input"
                {...common}
                value={val === null || val === undefined ? "" : String(val)}
                onChange={(e) => onChange(f.key, e.target.value)}
              >
                <option value="">{f.required ? "— escolher —" : "—"}</option>
                {f.options?.map((o) => (
                  <option key={o.value} value={o.value}>
                    {o.label}
                  </option>
                ))}
              </select>
            );
            break;
          case "checkbox":
            input = (
              <label
                className="small"
                style={{
                  display: "flex",
                  gap: 8,
                  alignItems: "center",
                  height: 38,
                }}
              >
                <input
                  type="checkbox"
                  {...common}
                  checked={!!val}
                  onChange={(e) => onChange(f.key, e.target.checked)}
                />{" "}
                {f.hint ?? "Sim"}
              </label>
            );
            break;
          case "textarea":
            input = (
              <textarea
                className="input"
                {...common}
                value={(val as string) ?? ""}
                onChange={(e) => onChange(f.key, e.target.value)}
              />
            );
            break;
          default: {
            const t =
              f.type === "datetime" ? "datetime-local" : (f.type ?? "text");
            const shown =
              f.type === "datetime" &&
              typeof val === "string" &&
              val.length > 16
                ? isoToLocal(val)
                : f.type === "date" && typeof val === "string"
                  ? val.slice(0, 10)
                  : val;
            input = (
              <input
                className="input"
                type={t}
                step={f.step ?? (f.type === "number" ? "any" : undefined)}
                {...common}
                value={(shown as string | number | null) ?? ""}
                onChange={(e) => onChange(f.key, e.target.value)}
              />
            );
          }
        }
        return (
          <Field
            key={f.key}
            label={f.label + (f.required ? " *" : "")}
            full={f.full || f.type === "textarea"}
            hint={f.type === "checkbox" ? undefined : f.hint}
          >
            {input}
          </Field>
        );
      })}
    </div>
  );
}

/** Janela com formulário que grava na API e invalida as consultas indicadas. */
export function FormModal({
  title,
  fields,
  initial,
  onClose,
  submit,
  invalidate,
  success,
  extra,
}: {
  title: string;
  fields: FieldSpec[];
  initial: Values;
  onClose: () => void;
  submit: (body: Values) => Promise<unknown>;
  invalidate: unknown[][];
  success?: string;
  extra?: ReactNode;
}) {
  const [v, setV] = useState<Values>(initial);
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () => submit(toBody(fields, v)),
    onSuccess: async () => {
      await Promise.all(
        invalidate.map((k) => qc.invalidateQueries({ queryKey: k })),
      );
      toast(success ?? "Gravado.");
      onClose();
    },
  });
  return (
    <Modal
      title={title}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={m.isPending}
            onClick={() => m.mutate()}
          >
            {m.isPending ? "A gravar…" : "Gravar"}
          </button>
        </>
      }
    >
      <form
        onSubmit={(e) => {
          e.preventDefault();
          m.mutate();
        }}
      >
        <FormFields
          fields={fields}
          v={v}
          onChange={(k, val) => setV((s) => ({ ...s, [k]: val }))}
        />
        <button type="submit" hidden />
      </form>
      {extra}
      <ErrorBox error={m.error} />
    </Modal>
  );
}

export const opts = (pairs: [string, string][]): Opt[] =>
  pairs.map(([value, label]) => ({ value, label }));

/** ISO (UTC) → valor de <input type="datetime-local"> na hora local do navegador. */
export function isoToLocal(iso: string) {
  const d = new Date(iso);
  return new Date(d.getTime() - d.getTimezoneOffset() * 60_000)
    .toISOString()
    .slice(0, 16);
}

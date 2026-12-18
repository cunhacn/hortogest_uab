/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import {
  cloneElement,
  createContext,
  isValidElement,
  useCallback,
  useContext,
  useEffect,
  useId,
  useState,
  type ReactNode,
} from "react";
import { createPortal } from "react-dom";
import { ApiError, type RuleViolation } from "../api/client";

export const Chip = ({
  kind = "n",
  children,
  title,
}: {
  kind?: string;
  children: ReactNode;
  title?: string;
}) => (
  <span className={`chip ${kind}`} title={title}>
    {children}
  </span>
);

export function Card({
  title,
  actions,
  children,
  flush,
}: {
  title?: ReactNode;
  actions?: ReactNode;
  children: ReactNode;
  flush?: boolean;
}) {
  return (
    <section className={`card${flush ? " flush" : ""}`}>
      {(title !== undefined || actions !== undefined) &&
        (flush ? (
          <div className="card-h">
            {title !== undefined ? <h2>{title}</h2> : <span />}
            {actions}
          </div>
        ) : (
          <div className="between" style={{ marginBottom: 12 }}>
            {title !== undefined ? <h2>{title}</h2> : <span />}
            {actions}
          </div>
        ))}
      {children}
    </section>
  );
}

/** Campo com rótulo associado ao controlo (acessibilidade: o id é injetado no elemento filho). */
export function Field({
  label,
  children,
  full,
  hint,
}: {
  label: string;
  children: ReactNode;
  full?: boolean;
  hint?: ReactNode;
}) {
  const auto = useId();
  const child =
    isValidElement<{ id?: string }>(children) &&
    typeof children.type === "string"
      ? children
      : null;
  const id = child?.props.id ?? auto;
  return (
    <div className={`field${full ? " full" : ""}`}>
      <label htmlFor={child ? id : undefined}>{label}</label>
      {child ? cloneElement(child, { id }) : children}
      {hint && <span className="small muted">{hint}</span>}
    </div>
  );
}

export const Loading = ({ label = "A carregar…" }: { label?: string }) => (
  <div className="empty">
    <span className="spin" /> {label}
  </div>
);
export const Empty = ({ children }: { children: ReactNode }) => (
  <div className="empty">{children}</div>
);

/** Mostra um erro da API; as regras violadas aparecem com o respetivo código (rastreabilidade com os requisitos). */
export function ErrorBox({ error }: { error: unknown }) {
  if (!error) return null;
  const e = error instanceof ApiError ? error : null;
  return (
    <div
      className="banner r"
      role="alert"
      style={{ flexDirection: "column", alignItems: "flex-start" }}
    >
      <b>
        {e?.violations.length
          ? "Não foi possível gravar — regras violadas:"
          : (e?.message ?? String(error))}
      </b>
      {e && e.violations.length > 0 && <RuleList violations={e.violations} />}
    </div>
  );
}

export function RuleList({
  violations,
  ok,
}: {
  violations: RuleViolation[];
  ok?: string[];
}) {
  return (
    <div style={{ width: "100%" }}>
      {ok?.map((r) => (
        <div className="rule" key={r}>
          <span className="st" style={{ background: "var(--teal-600)" }}>
            ✓
          </span>
          <span>
            <b>{r}</b>
          </span>
        </div>
      ))}
      {violations.map((v, i) => (
        <div className="rule" key={i}>
          <span className="st" style={{ background: "var(--red-600)" }}>
            ✕
          </span>
          <span>
            <b>{v.ruleId}</b> {v.message}
          </span>
        </div>
      ))}
    </div>
  );
}

export function Tabs<T extends string>({
  tabs,
  value,
  onChange,
}: {
  tabs: [T, string][];
  value: T;
  onChange: (t: T) => void;
}) {
  return (
    <div className="tabs" role="tablist">
      {tabs.map(([k, label]) => (
        <button
          key={k}
          role="tab"
          aria-selected={k === value}
          className={k === value ? "on" : ""}
          onClick={() => onChange(k)}
        >
          {label}
        </button>
      ))}
    </div>
  );
}

export function Modal({
  title,
  onClose,
  children,
  footer,
  wide,
}: {
  title: string;
  onClose: () => void;
  children: ReactNode;
  footer?: ReactNode;
  wide?: boolean;
}) {
  useEffect(() => {
    const k = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", k);
    return () => window.removeEventListener("keydown", k);
  }, [onClose]);
  // portal: a janela não herda o estilo de onde foi aberta (ex.: célula de uma tabela alinhada à direita)
  return createPortal(
    <div
      className="modal-back"
      onMouseDown={(e) => e.target === e.currentTarget && onClose()}
    >
      <div
        className={`modal${wide ? " wide" : ""}`}
        role="dialog"
        aria-label={title}
      >
        <div className="mh">
          <h2>{title}</h2>
          <button className="x" aria-label="Fechar" onClick={onClose}>
            ×
          </button>
        </div>
        <div className="mb">{children}</div>
        {footer && <div className="mf">{footer}</div>}
      </div>
    </div>,
    document.body,
  );
}

// ---------------------------------------------------------------- avisos breves
const ToastCtx = createContext<(msg: string) => void>(() => undefined);
export function ToastProvider({ children }: { children: ReactNode }) {
  const [msg, setMsg] = useState<string | null>(null);
  const show = useCallback((m: string) => {
    setMsg(m);
    setTimeout(() => setMsg(null), 3500);
  }, []);
  return (
    <ToastCtx.Provider value={show}>
      {children}
      {msg && (
        <div className="toast" role="status">
          {msg}
        </div>
      )}
    </ToastCtx.Provider>
  );
}
export const useToast = () => useContext(ToastCtx);

/** Estado de formulário simples com atualização por campo. */
export function useForm<T extends object>(initial: T) {
  const [v, setV] = useState<T>(initial);
  const set =
    <K extends keyof T>(k: K) =>
    (e: { target: { value: string; type?: string; checked?: boolean } }) => {
      const t = e.target;
      setV((s) => ({
        ...s,
        [k]:
          t.type === "checkbox"
            ? t.checked
            : t.type === "number"
              ? t.value === ""
                ? null
                : Number(t.value)
              : t.value,
      }));
    };
  return {
    v,
    setV,
    set,
    patch: (p: Partial<T>) => setV((s) => ({ ...s, ...p })),
  };
}

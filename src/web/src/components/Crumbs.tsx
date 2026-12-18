/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import {
  createContext,
  useContext,
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from "react";
import { Link, useRouter, useRouterState } from "@tanstack/react-router";

/**
 * Caminho de navegação (breadcrumbs) hierárquico: cada nível anterior é uma ligação, para voltar sem passar pelo menu.
 * O nível do menu vem do próprio menu, o resto da rota; as páginas de detalhe dão o nome do registo
 * com <CrumbLabel>. O botão «Voltar» usa o histórico da aplicação.
 */
export interface Crumb {
  label: string;
  to?: string;
}
export interface MenuEntry {
  to: string;
  label: string;
  section: string;
}

const Ctx = createContext<{
  label: string | null;
  set: (l: string | null) => void;
}>({ label: null, set: () => undefined });

export function CrumbProvider({ children }: { children: ReactNode }) {
  const [label, set] = useState<string | null>(null);
  return <Ctx.Provider value={{ label, set }}>{children}</Ctx.Provider>;
}

/** Nome do registo aberto (ex.: «Hortomar I», «P-2026-0047») para o último nível do caminho. */
export function CrumbLabel({ label }: { label: string | null | undefined }) {
  const { set } = useContext(Ctx);
  useEffect(() => {
    set(label ?? null);
    return () => set(null);
  }, [label, set]);
  return null;
}

const DETAIL: [
  RegExp,
  (m: RegExpMatchArray, label: string | null) => Crumb[],
][] = [
  [/^\/fleet\/(\d+)$/, (_, l) => [{ label: l ?? "Embarcação" }]],
  [/^\/fishing\/new$/, () => [{ label: "Planear pesca" }]],
  [
    /^\/fishing\/([^/]+)\/edit$/,
    (m, l) => [
      {
        label: l?.replace(/^Editar pesca /, "") ?? "Pesca",
        to: `/fishing/${m[1]}`,
      },
      { label: "Editar" },
    ],
  ],
  [/^\/fishing\/([^/]+)$/, (_, l) => [{ label: l ?? "Pesca" }]],
  [/^\/sales\/([^/]+)$/, (_, l) => [{ label: l ?? "Documento" }]],
  [/^\/buyers\/([^/]+)$/, (_, l) => [{ label: l ?? "Comprador" }]],
  [/^\/landings\/([^/]+)$/, (_, l) => [{ label: l ?? "Lote" }]],
  [/^\/expenses\/([^/]+)$/, (_, l) => [{ label: l ?? "Despesa" }]],
];

/** Constrói o caminho para um endereço (função pura — testada em Crumbs.test.ts). */
export function buildCrumbs(
  path: string,
  menu: MenuEntry[],
  label: string | null,
): Crumb[] {
  const match = (to: string) =>
    to === "/" ? path === "/" : path === to || path.startsWith(`${to}/`);
  const home: Crumb = { label: "Painel", to: "/" };
  if (path === "/") return [{ label: "Painel" }];

  // nível do menu: o item de caminho mais longo que contém o endereço
  const parent = menu
    .filter((x) => x.to !== "/" && match(x.to))
    .sort((a, b) => b.to.length - a.to.length)[0];
  const out: Crumb[] = [home];
  if (parent) {
    out.push({ label: parent.section });
    const isExact = parent.to === path;
    out.push(
      isExact
        ? { label: parent.label }
        : { label: parent.label, to: parent.to },
    );
    if (isExact) return out;
  }
  const d = DETAIL.find(([r]) => r.test(path));
  if (d) return [...out, ...d[1](path.match(d[0])!, label)];
  return label ? [...out, { label }] : out;
}

export function Breadcrumbs({ menu }: { menu: MenuEntry[] }) {
  const { label } = useContext(Ctx);
  const path = useRouterState({ select: (s) => s.location.pathname });
  const router = useRouter();
  // histórico interno: o botão «Voltar» só aparece depois de navegar dentro da aplicação
  const depth = useRef(0);
  const last = useRef(path);
  if (last.current !== path) {
    depth.current++;
    last.current = path;
  }
  const crumbs = buildCrumbs(path, menu, label);
  return (
    <nav className="crumb" aria-label="Caminho">
      {depth.current > 0 && (
        <button
          className="back"
          aria-label="Voltar à página anterior"
          title="Voltar (Alt+←)"
          onClick={() => router.history.back()}
        >
          ‹
        </button>
      )}
      <ol>
        {crumbs.map((c, i) => {
          const lastOne = i === crumbs.length - 1;
          return (
            <li key={i}>
              {c.to && !lastOne ? (
                <Link to={c.to}>{c.label}</Link>
              ) : lastOne ? (
                <b aria-current="page">{c.label}</b>
              ) : (
                <span>{c.label}</span>
              )}
            </li>
          );
        })}
      </ol>
    </nav>
  );
}

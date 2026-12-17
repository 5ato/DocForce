"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import {
  ArrowLeft,
  CircleAlert,
  CircleDashed,
  Clock,
  History,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { StatusBadge } from "@/components/proposals/status-badge";
import { VoteTally } from "@/components/proposals/vote-tally";
import type {
  DocumentDetailDTO,
  PagedResult,
  PendingVoteListItem,
  ProposalListItemDTO,
  UserDTO,
} from "@/lib/api-types";
import { toCount } from "@/lib/api-types";
import { daysLeftText, formatDate, isExpiringSoon } from "@/lib/format-date";

const PAGE_SIZE = 50;

async function fetchJson<T>(
  path: string,
): Promise<{ status: number; data: T | null }> {
  try {
    const response = await fetch(path);
    if (!response.ok) return { status: response.status, data: null };
    return { status: response.status, data: (await response.json()) as T };
  } catch {
    return { status: 0, data: null };
  }
}

type ProposalsState = {
  items: ProposalListItemDTO[];
  page: number;
  totalCount: number;
  totalPages: number;
  status: "loading" | "ready" | "error" | "forbidden";
  loadingMore: boolean;
  moreError: boolean;
};

function initialProposals(): ProposalsState {
  return {
    items: [],
    page: 1,
    totalCount: 0,
    totalPages: 1,
    status: "loading",
    loadingMore: false,
    moreError: false,
  };
}

export function ProposalsPage({
  communityId,
  slug,
}: {
  communityId: string;
  slug: string;
}) {
  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [docId, setDocId] = useState<string | null>(null);
  const [docTitle, setDocTitle] = useState<string | null>(null);
  const [docState, setDocState] = useState<"loading" | "ready" | "notfound" | "error">(
    "loading",
  );
  const [canPropose, setCanPropose] = useState(false);
  const [pendingIds, setPendingIds] = useState<Set<string>>(new Set());
  const [proposals, setProposals] = useState<ProposalsState>(initialProposals);

  const fetchProposalsPage = useCallback(
    (documentId: string, page: number) =>
      fetchJson<PagedResult<ProposalListItemDTO>>(
        `/api/documents/${encodeURIComponent(documentId)}/proposals?status=0&page=${page}&pageSize=${PAGE_SIZE}`,
      ),
    [],
  );

  function applyProposals(
    result: { status: number; data: PagedResult<ProposalListItemDTO> | null },
    page: number,
    append: boolean,
  ) {
    if (result.status === 401) {
      setSessionExpired(true);
      return;
    }
    if (result.status === 403 && !append) {
      setProposals((prev) => ({ ...prev, status: "forbidden" }));
      return;
    }
    if (!result.data) {
      setProposals((prev) =>
        append
          ? { ...prev, loadingMore: false, moreError: true }
          : { ...prev, status: "error", loadingMore: false },
      );
      return;
    }
    const data = result.data;
    setProposals((prev) => ({
      items: append
        ? [
            ...prev.items,
            ...data.items.filter(
              (item) =>
                !prev.items.some((old) => old.id === item.id),
            ),
          ]
        : data.items,
      page: toCount(data.pageNumber) || page,
      totalCount: toCount(data.totalCount),
      totalPages: toCount(data.totalPages) || 1,
      status: "ready",
      loadingMore: false,
      moreError: false,
    }));
  }

  useEffect(() => {
    let cancelled = false;

    void fetchJson<UserDTO>("/api/users/me").then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) setMe(data);
    });

    void fetchJson<PagedResult<PendingVoteListItem>>(
      `/api/users/me/pending-votes?communityId=${encodeURIComponent(communityId)}&page=1&pageSize=100`,
    ).then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) {
        setPendingIds(new Set(data.items.map((item) => item.proposalId)));
      }
    });

    void fetch(
      `/api/communities/${encodeURIComponent(communityId)}/documents/by-slug/${encodeURIComponent(slug)}`,
    )
      .then(async (response) => {
        if (cancelled) return;
        if (response.status === 401) {
          setSessionExpired(true);
          return;
        }
        if (response.status === 404) {
          setDocState("notfound");
          return;
        }
        if (!response.ok) {
          setDocState("error");
          return;
        }
        const data = (await response.json()) as DocumentDetailDTO;
        if (cancelled) return;
        setDocId(data.id);
        setDocTitle(data.currentVersion.title);
        setCanPropose(!!data.permissions?.canPropose);
        setDocState("ready");
        void fetchProposalsPage(data.id, 1).then((result) => {
          if (!cancelled) applyProposals(result, 1, false);
        });
      })
      .catch(() => {
        if (!cancelled) setDocState("error");
      });

    return () => {
      cancelled = true;
    };
    // applyProposals пересоздаётся на рендере, эффект — один раз на маунте.
  }, [communityId, slug, fetchProposalsPage]);

  function retryProposals() {
    if (!docId) return;
    setProposals({ ...initialProposals(), status: "loading" });
    void fetchProposalsPage(docId, 1).then((result) =>
      applyProposals(result, 1, false),
    );
  }

  function loadMoreProposals() {
    if (!docId) return;
    setProposals((prev) => ({ ...prev, loadingMore: true, moreError: false }));
    const nextPage = proposals.page + 1;
    void fetchProposalsPage(docId, nextPage).then((result) =>
      applyProposals(result, nextPage, true),
    );
  }

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} />

      <main className="mx-auto max-w-[820px] px-4 pb-16 pt-12 md:px-8">
        <Link
          href={`/c/${communityId}/d/${slug}`}
          className="inline-flex items-center gap-2 text-[13px] leading-[18px]"
          style={{ color: "var(--muted)" }}
        >
          <ArrowLeft size={16} aria-hidden />
          К документу
        </Link>

        {sessionExpired ? (
          <div className="py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сессия истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите снова, чтобы увидеть предложения.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : docState === "notfound" ? (
          <div className="py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Страница не найдена
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Страница не найдена или у вас нет к ней доступа.
            </p>
            <Link href={`/c/${communityId}`} className="btn btn-secondary mt-6">
              К сообществу
            </Link>
          </div>
        ) : docState === "loading" ? (
          <div aria-hidden className="mt-8 space-y-4">
            <span className="sr-only" role="status">
              Загружаем документ
            </span>
            <div className="skeleton w-1/2" style={{ height: "30px" }} />
            <div className="skeleton w-full" style={{ height: "110px" }} />
            <div className="skeleton w-full" style={{ height: "110px" }} />
          </div>
        ) : docState === "error" ? (
          <div className="mt-8">
            <p
              className="notice notice-error flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
              role="alert"
            >
              <span className="flex items-start gap-2">
                <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                Не удалось загрузить документ.
              </span>
              <Link href={`/c/${communityId}/d/${slug}`} className="btn btn-secondary">
                К документу
              </Link>
            </p>
          </div>
        ) : (
          <>
            <div className="mt-4 flex flex-wrap items-center gap-2">
              <h1 className="text-[24px] font-semibold leading-[30px]">
                Открытые предложения
              </h1>
              {proposals.status === "ready" && (
                <span className="badge status-open">{proposals.totalCount}</span>
              )}
            </div>
            <p className="muted mt-2">
              <span className="mono">{slug}</span>
              {docTitle ? ` · ${docTitle}` : ""}
            </p>

            <div className="mt-8">
              {proposals.status === "loading" && (
                <>
                  <span className="sr-only" role="status">
                    Загружаем предложения
                  </span>
                  <div aria-hidden className="space-y-4">
                    <div className="skeleton w-full" style={{ height: "128px" }} />
                    <div className="skeleton w-full" style={{ height: "128px" }} />
                  </div>
                </>
              )}

              {proposals.status === "error" && (
                <p
                  className="notice notice-error flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                  role="alert"
                >
                  <span className="flex items-start gap-2">
                    <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                    Не удалось загрузить предложения. Попробуйте ещё раз.
                  </span>
                  <button
                    type="button"
                    className="btn btn-secondary"
                    onClick={retryProposals}
                  >
                    Повторить
                  </button>
                </p>
              )}

              {proposals.status === "forbidden" && (
                <p
                  className="notice flex items-start gap-2 text-[13px] leading-[18px]"
                  role="status"
                  style={{
                    background: "var(--neutral-soft)",
                    borderColor: "var(--neutral)",
                  }}
                >
                  <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                  У вас нет доступа к списку предложений этого документа.
                </p>
              )}

              {proposals.status === "ready" && proposals.items.length === 0 && (
                <div className="py-8 text-center">
                  <p style={{ color: "var(--muted)" }}>
                    Открытых предложений нет.
                  </p>
                  {canPropose && docId && (
                    <Link
                      href={`/c/${communityId}/d/${slug}/edit`}
                      className="btn btn-secondary mt-4"
                    >
                      Предложить правку
                    </Link>
                  )}
                </div>
              )}

              {proposals.items.length > 0 && (
                <div className="space-y-4">
                  {proposals.items.map((proposal) => {
                    const awaitingMine = pendingIds.has(proposal.id);
                    const soon = isExpiringSoon(proposal.expiresAt);
                    return (
                      <Link
                        key={proposal.id}
                        href={`/proposals/${proposal.id}`}
                        className="card"
                        aria-label={`Предложение: ${proposal.title}`}
                      >
                        <div className="flex flex-wrap items-start justify-between gap-3">
                          <h2 className="min-w-0 break-words text-[15px] font-semibold leading-[22px]">
                            {proposal.title}
                          </h2>
                          <div className="flex shrink-0 flex-wrap items-center gap-2">
                            {proposal.isBaseOutdated && (
                              <span className="badge status-outdated">
                                <History size={14} aria-hidden />
                                Основание устарело
                              </span>
                            )}
                            {awaitingMine && (
                              <span className="badge vote-pending">
                                <CircleDashed size={14} aria-hidden />
                                Ждёт вашего решения
                              </span>
                            )}
                            <StatusBadge status={proposal.status} />
                          </div>
                        </div>

                        {proposal.description && (
                          <p className="mt-1 line-clamp-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                            {proposal.description}
                          </p>
                        )}

                        <p className="muted mt-2">
                          {proposal.author.username} · основано на{" "}
                          <span className="mono">
                            v{toCount(proposal.baseVersion)}
                          </span>{" "}
                          · создан{" "}
                          <time dateTime={proposal.createdAt}>
                            {formatDate(proposal.createdAt)}
                          </time>
                        </p>

                        <div className="mt-3 flex flex-wrap items-end justify-between gap-3">
                          <p
                            className="flex items-center gap-2 text-[13px] leading-[18px]"
                            style={{
                              color: soon ? "var(--warning)" : "var(--muted)",
                              fontWeight: soon ? 600 : 400,
                            }}
                          >
                            <Clock size={16} aria-hidden />
                            {daysLeftText(proposal.expiresAt)}
                          </p>
                          <div className="w-full max-w-[280px]">
                            <VoteTally tally={proposal.tally} />
                          </div>
                        </div>
                      </Link>
                    );
                  })}
                </div>
              )}

              {proposals.moreError && (
                <p className="field-error mt-2" role="alert">
                  Не удалось подгрузить ещё.{" "}
                  <button
                    type="button"
                    className="btn btn-ghost"
                    style={{ minHeight: "auto", padding: "0 4px" }}
                    onClick={loadMoreProposals}
                  >
                    Повторить
                  </button>
                </p>
              )}

              {proposals.status === "ready" &&
                proposals.page < proposals.totalPages &&
                !proposals.moreError && (
                  <button
                    type="button"
                    className="btn btn-secondary mt-4"
                    disabled={proposals.loadingMore}
                    aria-busy={proposals.loadingMore}
                    onClick={loadMoreProposals}
                  >
                    {proposals.loadingMore ? "Загружаем…" : "Показать ещё"}
                  </button>
                )}
            </div>
          </>
        )}
      </main>
    </div>
  );
}

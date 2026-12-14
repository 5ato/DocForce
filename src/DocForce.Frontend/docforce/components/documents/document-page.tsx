"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  CircleAlert,
  FilePenLine,
  GitPullRequest,
  History,
  Trash2,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { MarkdownContent } from "@/components/documents/markdown-content";
import { VersionTimeline } from "@/components/documents/version-timeline";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type {
  DocumentBySlugDTO,
  DocumentDetailDTO,
  MyCommunityDetailDTO,
  PermissionDTO,
  UserDTO,
  VersionDetailDTO,
  VersionListResponseDTO,
} from "@/lib/api-types";
import { hasPermission, toCount } from "@/lib/api-types";
import { formatDate } from "@/lib/format-date";

type LoadState = "loading" | "ready" | "notfound" | "error";

async function fetchJsonOrThrow<T>(path: string): Promise<T> {
  const response = await fetch(path);
  if (!response.ok) {
    const error = new Error(`Request failed: ${response.status}`) as Error & {
      status?: number;
    };
    error.status = response.status;
    throw error;
  }
  return (await response.json()) as T;
}

function errorStatus(error: unknown): number | undefined {
  return (error as { status?: number } | null)?.status;
}

export function DocumentPage({
  communityId,
  slug,
  versionQuery,
}: {
  communityId: string;
  slug: string;
  versionQuery?: string;
}) {
  const router = useRouter();
  const queryClient = useQueryClient();
  const dialogRef = useRef<HTMLDialogElement>(null);
  const cancelRef = useRef<HTMLButtonElement>(null);
  const rollbackDialogRef = useRef<HTMLDialogElement>(null);
  const rollbackCancelRef = useRef<HTMLButtonElement>(null);

  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [doc, setDoc] = useState<DocumentDetailDTO | null>(null);
  const [docState, setDocState] = useState<LoadState>("loading");
  const [permissions, setPermissions] = useState<PermissionDTO[]>([]);
  const [reloadKey, setReloadKey] = useState(0);

  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deletePending, setDeletePending] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const [rollbackOpen, setRollbackOpen] = useState(false);
  const [rollbackDescription, setRollbackDescription] = useState("");
  const [rollbackDays, setRollbackDays] = useState(7);
  const [rollbackPending, setRollbackPending] = useState(false);
  const [rollbackError, setRollbackError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    const docPath = `/api/communities/${encodeURIComponent(communityId)}/documents/by-slug/${encodeURIComponent(slug)}`;
    const detailPath = `/api/communities/${encodeURIComponent(communityId)}`;

    void fetch(docPath)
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
        const data = (await response.json()) as DocumentBySlugDTO;
        if (cancelled) return;
        setDoc(data.document);
        setDocState("ready");
        // Запоминаем текущую версию: нужна как baseVersionId для proposal.
        try {
          sessionStorage.setItem(
            `docforce:current-version:${data.document.id}`,
            data.document.currentVersion.id,
          );
        } catch {
          // sessionStorage может быть недоступен — значение также в ссылке ниже.
        }
      })
      .catch(() => {
        if (!cancelled) setDocState("error");
      });

    void fetch(detailPath)
      .then(async (response) => {
        if (cancelled) return;
        if (response.status === 401) setSessionExpired(true);
        else if (response.ok) {
          const data = (await response.json()) as MyCommunityDetailDTO;
          setPermissions(data.myMembership?.permissions ?? []);
        }
      })
      .catch(() => {
        // Без detail просто не покажем кнопки по правам.
      });

    void fetch("/api/users/me")
      .then(async (response) => {
        if (cancelled) return;
        if (response.status === 401) setSessionExpired(true);
        else if (response.ok) setMe((await response.json()) as UserDTO);
      })
      .catch(() => {
        // Шапка без имени — не критично.
      });

    return () => {
      cancelled = true;
    };
  }, [communityId, slug, reloadKey]);

  useEffect(() => {
    const dialog = dialogRef.current;
    if (dialog && deleteOpen && !dialog.open) {
      dialog.showModal();
      cancelRef.current?.focus();
    }
  }, [deleteOpen]);

  useEffect(() => {
    const dialog = rollbackDialogRef.current;
    if (dialog && rollbackOpen && !dialog.open) {
      dialog.showModal();
      rollbackCancelRef.current?.focus();
    }
  }, [rollbackOpen]);

  const docId = doc?.id ?? "";

  const versionsQuery = useQuery({
    queryKey: ["document", docId, "versions"],
    enabled: !!docId,
    staleTime: 30_000,
    queryFn: () =>
      fetchJsonOrThrow<VersionListResponseDTO>(
        `/api/documents/${encodeURIComponent(docId)}/versions`,
      ),
  });

  const versionItems = versionsQuery.data?.items ?? [];
  const currentNumber = doc
    ? toCount(
        versionItems.find((item) => item.isCurrent)?.version ??
          doc.currentVersion.version,
      )
    : 0;
  const maxVersion = versionItems.length
    ? Math.max(...versionItems.map((item) => toCount(item.version)))
    : currentNumber;

  const parsedVersion =
    versionQuery !== undefined && /^\d+$/.test(versionQuery)
      ? Number.parseInt(versionQuery, 10)
      : null;
  const invalidFormat =
    versionQuery !== undefined && (parsedVersion === null || parsedVersion < 1);
  const notInList =
    parsedVersion !== null &&
    versionsQuery.isSuccess &&
    !versionItems.some((item) => toCount(item.version) === parsedVersion);

  let selectedNumber = parsedVersion ?? currentNumber;
  if (invalidFormat || notInList) selectedNumber = currentNumber;

  const versionQueryResult = useQuery({
    queryKey: ["document", docId, "version", selectedNumber],
    enabled: !!docId && selectedNumber > 0,
    // Версии неизменяемы.
    staleTime: Infinity,
    retry: false,
    queryFn: () =>
      fetchJsonOrThrow<VersionDetailDTO>(
        `/api/documents/${encodeURIComponent(docId)}/versions/${selectedNumber}`,
      ),
  });

  const detailIs404 =
    versionQueryResult.isError && errorStatus(versionQueryResult.error) === 404;
  const invalidVersion = invalidFormat || notInList || detailIs404;
  if (detailIs404) {
    selectedNumber = currentNumber;
  }

  const syntheticCurrent: VersionDetailDTO | null = doc
    ? {
        id: doc.currentVersion.id,
        version: doc.currentVersion.version,
        title: doc.currentVersion.title,
        content: doc.currentVersion.content,
        createdAt: doc.currentVersion.createdAt,
        author: doc.currentVersion.author,
        proposal: null,
        isCurrent: true,
      }
    : null;

  const displayedDetail: VersionDetailDTO | null =
    versionQueryResult.data &&
    toCount(versionQueryResult.data.version) === selectedNumber
      ? versionQueryResult.data
      : selectedNumber === currentNumber
        ? syntheticCurrent
        : null;

  const isCurrentSelected = selectedNumber === currentNumber && currentNumber > 0;

  function prefetchVersion(version: number) {
    if (!docId) return;
    void queryClient.prefetchQuery({
      queryKey: ["document", docId, "version", version],
      staleTime: Infinity,
      queryFn: () =>
        fetchJsonOrThrow<VersionDetailDTO>(
          `/api/documents/${encodeURIComponent(docId)}/versions/${version}`,
        ),
    });
  }

  function selectVersion(version: number) {
    router.replace(`/c/${communityId}/d/${slug}?v=${version}`, {
      scroll: false,
    });
  }

  function closeDeleteDialog() {
    dialogRef.current?.close();
    setDeleteOpen(false);
    setDeleteError(null);
  }

  function closeRollbackDialog() {
    rollbackDialogRef.current?.close();
    setRollbackOpen(false);
    setRollbackError(null);
  }

  async function onDelete() {
    if (!doc) return;
    setDeleteError(null);
    setDeletePending(true);

    let response: Response;
    try {
      response = await fetch(`/api/documents/${encodeURIComponent(doc.id)}`, {
        method: "DELETE",
      });
    } catch {
      setDeletePending(false);
      setDeleteError(NETWORK_ERROR_TEXT);
      return;
    }

    if (response.ok) {
      router.push(`/c/${communityId}`);
      router.refresh();
      return;
    }

    setDeletePending(false);

    if (response.status === 401) {
      closeDeleteDialog();
      setSessionExpired(true);
      return;
    }

    let problem: ProblemDetails | null = null;
    try {
      problem = (await response.json()) as ProblemDetails;
    } catch {
      problem = null;
    }

    if (response.status === 403) {
      setDeleteError("У вас нет прав на удаление этого документа");
    } else if (response.status === 404) {
      setDeleteError("Документ не найден или уже удалён");
    } else if (response.status === 502) {
      setDeleteError(NETWORK_ERROR_TEXT);
    } else {
      setDeleteError(
        problem?.detail && problem.detail.length <= 160
          ? problem.detail
          : "Не удалось удалить документ. Попробуйте ещё раз",
      );
    }
  }

  async function onRollback() {
    if (!doc || !displayedDetail) return;
    setRollbackError(null);
    setRollbackPending(true);

    const expiresAt = new Date(
      Date.now() + rollbackDays * 86_400_000,
    ).toISOString();

    let response: Response;
    try {
      response = await fetch(
        `/api/documents/${encodeURIComponent(doc.id)}/rollback`,
        {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            targetVersionId: displayedDetail.id,
            expiresAt,
            description: rollbackDescription.trim() || null,
          }),
        },
      );
    } catch {
      setRollbackPending(false);
      setRollbackError(NETWORK_ERROR_TEXT);
      return;
    }

    if (response.ok) {
      let createdId: string | undefined;
      try {
        const data: unknown = await response.json();
        if (typeof data === "string" && data) {
          // Backend отдаёт id созданного proposal голым JSON-строкой (GUID).
          createdId = data;
        } else if (typeof data === "object" && data !== null) {
          const record = data as {
            id?: string;
            proposalId?: string;
            proposal?: { id?: string };
          };
          createdId = record.proposalId ?? record.id ?? record.proposal?.id;
        }
      } catch {
        createdId = undefined;
      }
      void queryClient.invalidateQueries({
        queryKey: ["document", doc.id, "versions"],
      });
      if (createdId) {
        router.push(`/proposals/${createdId}`);
      } else {
        // WORKAROUND(BE-03): rollback не возвращает id созданного proposal,
        // поэтому перейти на /proposals/{id} не можем — идём в «Мои предложения» на /home.
        router.push("/home");
      }
      router.refresh();
      return;
    }

    setRollbackPending(false);

    if (response.status === 401) {
      closeRollbackDialog();
      setSessionExpired(true);
      return;
    }

    let problem: ProblemDetails | null = null;
    try {
      problem = (await response.json()) as ProblemDetails;
    } catch {
      problem = null;
    }

    if (response.status === 403) {
      setRollbackError("У вас нет прав на предложение отката");
    } else if (response.status === 404) {
      setRollbackError("Версия или документ не найдены");
    } else if (response.status === 409) {
      setRollbackError(
        problem?.detail && problem.detail.length <= 160
          ? problem.detail
          : "Страница изменилась, откат устарел",
      );
    } else if (response.status === 502) {
      setRollbackError(NETWORK_ERROR_TEXT);
    } else {
      setRollbackError(
        problem?.detail && problem.detail.length <= 160
          ? problem.detail
          : "Не удалось предложить откат. Попробуйте ещё раз",
      );
    }
  }

  const canPropose = hasPermission(permissions, "proposalcreate");
  const canDelete = hasPermission(permissions, "documentdelete");
  const currentVersionId = doc?.currentVersion.id;
  const proposeHref = currentVersionId
    ? `/c/${communityId}/d/${slug}/edit?baseVersionId=${currentVersionId}`
    : `/c/${communityId}/d/${slug}/edit`;
  const showRollbackButton =
    canPropose && !!displayedDetail && !isCurrentSelected && !invalidVersion;

  const displayedTitle = displayedDetail?.title ?? doc?.currentVersion.title;
  const displayedAuthor =
    displayedDetail?.author ?? doc?.currentVersion.author;
  const displayedCreatedAt =
    displayedDetail?.createdAt ?? doc?.currentVersion.createdAt;

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} />

      <main className="mx-auto max-w-[1120px] px-4 pb-16 pt-12 md:px-8">
        <Link
          href={`/c/${communityId}`}
          className="inline-flex items-center gap-2 text-[13px] leading-[18px]"
          style={{ color: "var(--muted)" }}
        >
          <ArrowLeft size={16} aria-hidden />
          К сообществу
        </Link>

        {sessionExpired ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сессия истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите снова, чтобы открыть документ.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : docState === "notfound" ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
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
            <div className="skeleton w-1/3" />
            <div className="skeleton w-full" />
            <div className="skeleton w-5/6" />
            <div className="skeleton w-2/3" />
          </div>
        ) : docState === "error" ? (
          <div className="mt-8">
            <p
              className="notice notice-error flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
              role="alert"
            >
              <span className="flex items-start gap-2">
                <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                Не удалось загрузить документ. Попробуйте ещё раз.
              </span>
              <button
                type="button"
                className="btn btn-secondary"
                onClick={() => {
                  setDocState("loading");
                  setReloadKey((key) => key + 1);
                }}
              >
                Повторить
              </button>
            </p>
          </div>
        ) : doc ? (
          <>
            <div className="mt-4 flex flex-wrap items-start justify-between gap-4">
              <div className="min-w-0 max-w-[68ch]">
                <p className="muted">
                  <span className="mono">{doc.slug}</span>
                </p>
                <h1 className="mt-2 break-words text-[24px] font-semibold leading-[30px]">
                  {displayedTitle}
                </h1>
                <p className="muted mt-2">
                  <span className="mono">v{toCount(displayedDetail?.version ?? doc.currentVersion.version)}</span>
                  {" · обновил "}
                  {displayedAuthor?.username},{" "}
                  {displayedCreatedAt && (
                    <time
                      dateTime={displayedCreatedAt}
                      title={
                        displayedCreatedAt
                          ? new Intl.DateTimeFormat("ru-RU", {
                              day: "numeric",
                              month: "long",
                              year: "numeric",
                              hour: "2-digit",
                              minute: "2-digit",
                            }).format(new Date(displayedCreatedAt))
                          : undefined
                      }
                    >
                      {formatDate(displayedCreatedAt)}
                    </time>
                  )}
                  {isCurrentSelected &&
                    toCount(doc.openProposalsCount) > 0 &&
                    ` · открытых предложений: ${toCount(doc.openProposalsCount)}`}
                </p>
                {displayedDetail?.proposal &&
                  (displayedDetail.proposal.id ??
                    displayedDetail.proposal.proposalId) && (
                  <p className="mt-1 text-[13px] leading-[18px]">
                    <Link
                      href={`/proposals/${displayedDetail.proposal.id ?? displayedDetail.proposal.proposalId}`}
                    >
                      Предложение
                      {displayedDetail.proposal.title
                        ? `: ${displayedDetail.proposal.title}`
                        : ""}
                    </Link>
                    {displayedDetail.proposal.description && (
                      <span style={{ color: "var(--muted)" }}>
                        {" — "}
                        {displayedDetail.proposal.description}
                      </span>
                    )}
                  </p>
                )}
              </div>

              <div className="flex flex-wrap items-center gap-2">
                {canPropose && (
                  <Link href={proposeHref} className="btn btn-primary">
                    <FilePenLine size={16} aria-hidden />
                    Предложить правку
                  </Link>
                )}
                <Link
                  href={`/c/${communityId}/d/${slug}/proposals`}
                  className="btn btn-secondary"
                >
                  <GitPullRequest size={16} aria-hidden />
                  Текущие предложения
                </Link>
                {canDelete && (
                  <button
                    type="button"
                    className="btn btn-danger"
                    onClick={() => {
                      setDeleteError(null);
                      setDeleteOpen(true);
                    }}
                  >
                    <Trash2 size={16} aria-hidden />
                    Удалить
                  </button>
                )}
              </div>
            </div>

            <div
              className="mt-8"
              style={{ borderTop: "1px solid var(--border)" }}
              aria-hidden
            />

            {/* Timeline версий */}
            <section className="mt-8" aria-labelledby="versions-title">
              <h2
                id="versions-title"
                className="text-[18px] font-semibold leading-[24px]"
              >
                История версий
              </h2>

              <div className="mt-4">
                {versionsQuery.isPending && (
                  <>
                    <span className="sr-only" role="status">
                      Загружаем версии
                    </span>
                    <div aria-hidden className="space-y-3">
                      <div className="skeleton w-full" style={{ height: "120px" }} />
                    </div>
                  </>
                )}

                {versionsQuery.isError && (
                  <p
                    className="notice notice-error flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                    role="alert"
                  >
                    <span className="flex items-start gap-2">
                      <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                      Не удалось загрузить версии.
                    </span>
                    <button
                      type="button"
                      className="btn btn-secondary"
                      onClick={() => void versionsQuery.refetch()}
                    >
                      Повторить
                    </button>
                  </p>
                )}

                {versionsQuery.isSuccess && (
                  <VersionTimeline
                    items={versionsQuery.data.items}
                    selectedVersion={selectedNumber}
                    currentVersionNumber={currentNumber}
                    onSelect={selectVersion}
                    onPrefetch={prefetchVersion}
                  />
                )}
              </div>
            </section>

            {invalidVersion && (
              <p
                className="notice mt-8 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                role="alert"
                style={{
                  background: "var(--warning-soft)",
                  borderColor: "var(--warning)",
                }}
              >
                <span className="flex items-start gap-2">
                  <History size={16} aria-hidden className="mt-[1px] shrink-0" />
                  Такой версии нет. Показана актуальная версия.
                </span>
                <Link href={`/c/${communityId}/d/${slug}`} className="btn btn-secondary">
                  К актуальной версии
                </Link>
              </p>
            )}

            {!isCurrentSelected && !invalidVersion && displayedDetail && (
              <p
                className="notice mt-8 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                role="status"
                style={{
                  background: "var(--warning-soft)",
                  borderColor: "var(--warning)",
                }}
              >
                <span className="flex items-start gap-2">
                  <History size={16} aria-hidden className="mt-[1px] shrink-0" />
                  <span>
                    Вы смотрите версию {toCount(displayedDetail.version)} из{" "}
                    {maxVersion} от {formatDate(displayedDetail.createdAt)}. Это
                    не актуальная версия.
                  </span>
                </span>
                <Link href={`/c/${communityId}/d/${slug}`} className="btn btn-secondary">
                  К актуальной версии
                </Link>
              </p>
            )}

            <div className="pt-8">
              {versionQueryResult.isPending && selectedNumber !== currentNumber ? (
                <div aria-hidden className="space-y-3">
                  <div className="skeleton w-full" />
                  <div className="skeleton w-5/6" />
                  <div className="skeleton w-2/3" />
                </div>
              ) : versionQueryResult.isError && !detailIs404 && selectedNumber !== currentNumber ? (
                <p
                  className="notice notice-error flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                  role="alert"
                >
                  <span className="flex items-start gap-2">
                    <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                    Не удалось загрузить эту версию.
                  </span>
                  <button
                    type="button"
                    className="btn btn-secondary"
                    onClick={() => void versionQueryResult.refetch()}
                  >
                    Повторить
                  </button>
                </p>
              ) : displayedDetail ? (
                <MarkdownContent markdown={displayedDetail.content} />
              ) : null}
            </div>

            {showRollbackButton && (
              <div className="mt-8">
                <button
                  type="button"
                  className="btn btn-secondary"
                  onClick={() => {
                    setRollbackError(null);
                    setRollbackOpen(true);
                  }}
                >
                  <History size={16} aria-hidden />
                  Предложить откат к этой версии
                </button>
              </div>
            )}
          </>
        ) : null}
      </main>

      {canDelete && (
        <dialog
          ref={dialogRef}
          className="modal"
          aria-labelledby="delete-doc-title"
          onClose={() => setDeleteOpen(false)}
        >
          <h2
            id="delete-doc-title"
            className="text-[18px] font-semibold leading-[24px]"
          >
            Удалить страницу?
          </h2>
          <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
            Страница будет удалена, а её открытые предложения станут
            устаревшими.
          </p>

          {deleteError && (
            <p className="field-error mt-4 flex items-start gap-2" role="alert">
              <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
              <span>{deleteError}</span>
            </p>
          )}

          <div className="modal-actions">
            <button
              ref={cancelRef}
              type="button"
              className="btn btn-ghost"
              disabled={deletePending}
              onClick={closeDeleteDialog}
            >
              Отмена
            </button>
            <button
              type="button"
              className="btn btn-danger-solid"
              disabled={deletePending}
              aria-busy={deletePending}
              onClick={onDelete}
            >
              {deletePending ? "Удаляем…" : "Удалить страницу"}
            </button>
          </div>
        </dialog>
      )}

      {showRollbackButton && (
        <dialog
          ref={rollbackDialogRef}
          className="modal"
          aria-labelledby="rollback-title"
          onClose={() => setRollbackOpen(false)}
        >
          <h2
            id="rollback-title"
            className="text-[18px] font-semibold leading-[24px]"
          >
            Откат к версии {displayedDetail ? toCount(displayedDetail.version) : ""}
          </h2>
          <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
            Откат пройдёт то же голосование, после принятия появится новая
            версия с этим текстом.
          </p>

          {rollbackError && (
            <p className="field-error mt-4 flex items-start gap-2" role="alert">
              <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
              <span>{rollbackError}</span>
            </p>
          )}

          <form
            className="mt-4 space-y-4"
            onSubmit={(event) => {
              event.preventDefault();
              void onRollback();
            }}
          >
            <div>
              <label className="label" htmlFor="rollback-description">
                Описание (необязательно)
              </label>
              <textarea
                id="rollback-description"
                className="input"
                rows={3}
                value={rollbackDescription}
                onChange={(event) => setRollbackDescription(event.target.value)}
                placeholder="Почему откатываемся к этой версии"
              />
            </div>

            <div>
              <label className="label" htmlFor="rollback-days">
                Срок голосования
              </label>
              <select
                id="rollback-days"
                className="input"
                value={rollbackDays}
                onChange={(event) => setRollbackDays(Number(event.target.value))}
              >
                <option value={3}>3 дня</option>
                <option value={7}>7 дней</option>
                <option value={14}>14 дней</option>
              </select>
            </div>

            <div className="modal-actions">
              <button
                ref={rollbackCancelRef}
                type="button"
                className="btn btn-ghost"
                disabled={rollbackPending}
                onClick={closeRollbackDialog}
              >
                Отмена
              </button>
              <button
                type="submit"
                className="btn btn-primary"
                disabled={rollbackPending}
                aria-busy={rollbackPending}
              >
                {rollbackPending ? "Отправляем…" : "Предложить откат"}
              </button>
            </div>
          </form>
        </dialog>
      )}
    </div>
  );
}

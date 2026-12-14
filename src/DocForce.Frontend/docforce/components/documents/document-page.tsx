"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  ArrowLeft,
  CircleAlert,
  FilePenLine,
  Trash2,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { MarkdownContent } from "@/components/documents/markdown-content";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type {
  DocumentBySlugDTO,
  DocumentDetailDTO,
  MyCommunityDetailDTO,
  PermissionDTO,
  UserDTO,
} from "@/lib/api-types";
import { hasPermission, toCount } from "@/lib/api-types";
import { formatDate } from "@/lib/format-date";

type LoadState = "loading" | "ready" | "notfound" | "error";

export function DocumentPage({
  communityId,
  slug,
}: {
  communityId: string;
  slug: string;
}) {
  const router = useRouter();
  const dialogRef = useRef<HTMLDialogElement>(null);
  const cancelRef = useRef<HTMLButtonElement>(null);

  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [doc, setDoc] = useState<DocumentDetailDTO | null>(null);
  const [docState, setDocState] = useState<LoadState>("loading");
  const [permissions, setPermissions] = useState<PermissionDTO[]>([]);

  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deletePending, setDeletePending] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const [reloadKey, setReloadKey] = useState(0);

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
        // Permissions из by-slug не используем: для не-владельцев backend
        // отдаёт там чужой набор. Права текущего юзера берём из detail.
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
    if (!dialog) return;
    if (deleteOpen && !dialog.open) {
      dialog.showModal();
      cancelRef.current?.focus();
    }
  }, [deleteOpen]);

  function closeDeleteDialog() {
    dialogRef.current?.close();
    setDeleteOpen(false);
    setDeleteError(null);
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

  const canPropose = hasPermission(permissions, "proposalcreate");
  const canDelete = hasPermission(permissions, "documentdelete");
  const currentVersionId = doc?.currentVersion.id;
  const proposeHref = currentVersionId
    ? `/c/${communityId}/d/${slug}/edit?baseVersionId=${currentVersionId}`
    : `/c/${communityId}/d/${slug}/edit`;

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
            <div className="skeleton w-full" style={{ height: "16px" }} />
            <div className="skeleton w-5/6" />
            <div className="skeleton w-2/3" />
            <div className="skeleton w-3/4" />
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
                  {doc.currentVersion.title}
                </h1>
                <p className="muted mt-2">
                  <span className="mono">
                    v{toCount(doc.currentVersion.version)}
                  </span>
                  {" · обновил "}
                  {doc.currentVersion.author.username},{" "}
                  <time dateTime={doc.currentVersion.createdAt}>
                    {formatDate(doc.currentVersion.createdAt)}
                  </time>
                  {toCount(doc.openProposalsCount) > 0 && (
                    <>
                      {" · открытых предложений: "}
                      {toCount(doc.openProposalsCount)}
                    </>
                  )}
                </p>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                {canPropose && (
                  <Link href={proposeHref} className="btn btn-primary">
                    <FilePenLine size={16} aria-hidden />
                    Предложить правку
                  </Link>
                )}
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

            <div className="pt-8">
              <MarkdownContent markdown={doc.currentVersion.content} />
            </div>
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
    </div>
  );
}

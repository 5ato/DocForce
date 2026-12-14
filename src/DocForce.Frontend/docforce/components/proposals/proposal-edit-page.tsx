"use client";

import { useEffect, useRef, useState, type FormEvent } from "react";
import dynamic from "next/dynamic";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  ArrowLeft,
  CircleAlert,
  CircleCheck,
  History,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type {
  DocumentBySlugDTO,
  DocumentDetailDTO,
  MyProposalListItem,
  PagedResult,
  UserDTO,
} from "@/lib/api-types";
import { toCount } from "@/lib/api-types";

const MarkdownEditor = dynamic(
  () =>
    import("@/components/editor/markdown-editor").then(
      (mod) => mod.MarkdownEditor,
    ),
  {
    ssr: false,
    loading: () => (
      <div aria-hidden>
        <div className="skeleton" style={{ height: "392px" }} />
      </div>
    ),
  },
);

type DraftShape = {
  title: string;
  description: string;
  markdown: string;
  baseVersionId: string;
  baseVersionNumber: number;
  savedAt: string;
};

type Conflict = {
  versionId: string;
  versionNumber: number;
  title: string;
  content: string;
};

function draftKey(communityId: string, slug: string): string {
  return `docforce:proposal-draft:${communityId}:${slug}`;
}

async function fetchJsonOk<T>(path: string): Promise<T | null> {
  try {
    const response = await fetch(path);
    if (!response.ok) return null;
    return (await response.json()) as T;
  } catch {
    return null;
  }
}

export function ProposalEditPage({
  communityId,
  slug,
}: {
  communityId: string;
  slug: string;
}) {
  const router = useRouter();
  const conflictDialogRef = useRef<HTMLDialogElement>(null);
  const loadNewRef = useRef<HTMLButtonElement>(null);

  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [doc, setDoc] = useState<DocumentDetailDTO | null>(null);
  const [loadState, setLoadState] = useState<
    "loading" | "ready" | "notfound" | "error"
  >("loading");

  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [content, setContent] = useState("");
  const [isDirty, setIsDirty] = useState(false);
  const [editorInitial, setEditorInitial] = useState<string | null>(null);
  const [baseVersionId, setBaseVersionId] = useState("");
  const [baseVersionNumber, setBaseVersionNumber] = useState(0);
  const [baseContent, setBaseContent] = useState("");
  const [defaultTitle, setDefaultTitle] = useState("");
  const [draftStale, setDraftStale] = useState(false);

  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [acceptedVersion, setAcceptedVersion] = useState<number | null>(null);

  const [conflict, setConflict] = useState<Conflict | null>(null);
  const [conflictOpen, setConflictOpen] = useState(false);

  const key = draftKey(communityId, slug);

  // Загрузка документа: by-slug даёт id, основной источник — GET /documents/{id}.
  useEffect(() => {
    let cancelled = false;

    void fetch("/api/users/me")
      .then(async (response) => {
        if (cancelled) return;
        if (response.status === 401) setSessionExpired(true);
        else if (response.ok) setMe((await response.json()) as UserDTO);
      })
      .catch(() => {
        // Шапка без имени — не критично.
      });

    void (async () => {
      const bySlugResponse = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}/documents/by-slug/${encodeURIComponent(slug)}`,
      ).catch(() => null);
      if (cancelled) return;
      if (bySlugResponse?.status === 401) {
        setSessionExpired(true);
        return;
      }
      if (bySlugResponse?.status === 404) {
        setLoadState("notfound");
        return;
      }
      if (!bySlugResponse?.ok) {
        setLoadState("error");
        return;
      }

      const bySlug = (await bySlugResponse.json()) as DocumentBySlugDTO;
      const slugDoc = bySlug.document;

      const byId = await fetchJsonOk<DocumentDetailDTO>(
        `/api/documents/${encodeURIComponent(slugDoc.id)}`,
      );
      if (cancelled) return;
      const loaded = byId ?? slugDoc;

      try {
        sessionStorage.setItem(
          `docforce:current-version:${loaded.id}`,
          loaded.currentVersion.id,
        );
      } catch {
        // Не critical: baseVersionId держим в состоянии компонента.
      }

      let draft: DraftShape | null = null;
      try {
        const raw = sessionStorage.getItem(key);
        if (raw) {
          const parsed = JSON.parse(raw) as Partial<DraftShape>;
          if (
            typeof parsed.markdown === "string" &&
            typeof parsed.title === "string"
          ) {
            draft = {
              title: parsed.title,
              description:
                typeof parsed.description === "string" ? parsed.description : "",
              markdown: parsed.markdown,
              baseVersionId:
                typeof parsed.baseVersionId === "string" ? parsed.baseVersionId : "",
              baseVersionNumber:
                typeof parsed.baseVersionNumber === "number"
                  ? parsed.baseVersionNumber
                  : toCount(loaded.currentVersion.version),
              savedAt: typeof parsed.savedAt === "string" ? parsed.savedAt : "",
            };
          }
        }
      } catch {
        draft = null;
      }

      setDoc(loaded);
      setBaseVersionId(loaded.currentVersion.id);
      setBaseVersionNumber(toCount(loaded.currentVersion.version));
      setBaseContent(loaded.currentVersion.content);
      setDefaultTitle(loaded.currentVersion.title);
      setTitle(draft?.title ?? loaded.currentVersion.title);
      setDescription(draft?.description ?? "");
      setEditorInitial(draft?.markdown ?? loaded.currentVersion.content);
      setContent(draft?.markdown ?? loaded.currentVersion.content);
      setIsDirty(
        draft ? draft.markdown.trim() !== loaded.currentVersion.content.trim() : false,
      );
      setDraftStale(!!draft && draft.baseVersionId !== loaded.currentVersion.id);
      setLoadState("ready");
    })();

    return () => {
      cancelled = true;
    };
  }, [communityId, slug, key]);

  // Автосохранение черновика (debounce 300 мс).
  useEffect(() => {
    if (loadState !== "ready" || acceptedVersion !== null || !doc) return;
    const timer = setTimeout(() => {
      try {
        const unchanged =
          !isDirty &&
          title.trim() === defaultTitle.trim() &&
          !description.trim();
        if (unchanged) {
          sessionStorage.removeItem(key);
        } else {
          const draft: DraftShape = {
            title,
            description,
            markdown: content,
            baseVersionId,
            baseVersionNumber,
            savedAt: new Date().toISOString(),
          };
          sessionStorage.setItem(key, JSON.stringify(draft));
        }
      } catch {
        // sessionStorage недоступен — черновик просто не сохранится.
      }
    }, 300);
    return () => clearTimeout(timer);
  }, [
    loadState,
    acceptedVersion,
    doc,
    title,
    description,
    content,
    isDirty,
    defaultTitle,
    baseVersionId,
    baseVersionNumber,
    key,
  ]);

  // Предупреждение при закрытии вкладки с несохранёнными изменениями.
  const hasUnsaved =
    acceptedVersion === null &&
    (isDirty ||
      title.trim() !== defaultTitle.trim() ||
      description.trim().length > 0);
  useEffect(() => {
    if (!hasUnsaved) return;
    const handler = (event: BeforeUnloadEvent) => {
      event.preventDefault();
      event.returnValue = "";
    };
    window.addEventListener("beforeunload", handler);
    return () => window.removeEventListener("beforeunload", handler);
  }, [hasUnsaved]);

  useEffect(() => {
    const dialog = conflictDialogRef.current;
    if (dialog && conflictOpen && !dialog.open) {
      dialog.showModal();
      loadNewRef.current?.focus();
    }
  }, [conflictOpen]);

  function validate(values: { title: string; content: string }) {
    const errors: Record<string, string> = {};
    if (!values.title.trim()) errors.title = "Укажите заголовок";
    if (!values.content.trim()) errors.content = "Напишите текст правки";
    return errors;
  }

  function focusFirstError(errors: Record<string, string>) {
    const ids: Record<string, string> = {
      title: "proposal-title",
      content: "doc-content",
    };
    for (const field of ["title", "content"] as const) {
      if (errors[field]) {
        document.getElementById(ids[field])?.focus();
        return;
      }
    }
  }

  async function fetchFreshConflict(): Promise<Conflict | null> {
    if (!doc) return null;
    const fresh =
      (await fetchJsonOk<DocumentDetailDTO>(
        `/api/documents/${encodeURIComponent(doc.id)}`,
      )) ??
      (await fetchJsonOk<DocumentBySlugDTO>(
        `/api/communities/${encodeURIComponent(communityId)}/documents/by-slug/${encodeURIComponent(slug)}`,
      ))?.document;
    if (!fresh) return null;
    return {
      versionId: fresh.currentVersion.id,
      versionNumber: toCount(fresh.currentVersion.version),
      title: fresh.currentVersion.title,
      content: fresh.currentVersion.content,
    };
  }

  async function findCreatedProposal(): Promise<MyProposalListItem | null> {
    if (!doc) return null;
    const candidates: MyProposalListItem[] = [];
    for (const status of [0, 1]) {
      const data = await fetchJsonOk<PagedResult<MyProposalListItem>>(
        `/api/users/me/proposals?status=${status}&page=1&pageSize=20`,
      );
      for (const item of data?.items ?? []) {
        if (item.document?.id === doc.id) candidates.push(item);
      }
    }
    if (candidates.length === 0) return null;
    candidates.sort(
      (a, b) =>
        new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime(),
    );
    return candidates[0];
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!doc) return;
    setFormError(null);

    const errors = validate({ title, content });
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) {
      focusFirstError(errors);
      return;
    }
    if (!isDirty) return;

    setPending(true);

    // WORKAROUND(BE-10): срок голосования временно задаёт клиент (+7 дней).
    // После реализации BE-10 поле expiresAt убирается из запроса — срок считает сервер.
    const expiresAt = new Date(Date.now() + 7 * 86_400_000).toISOString();

    let response: Response;
    try {
      response = await fetch(
        `/api/documents/${encodeURIComponent(doc.id)}/proposals`,
        {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            baseVersionId,
            title: title.trim(),
            content,
            expiresAt,
            description: description.trim() || null,
          }),
        },
      );
    } catch {
      setPending(false);
      setFormError(NETWORK_ERROR_TEXT);
      return;
    }

    if (response.ok) {
      try {
        sessionStorage.removeItem(key);
      } catch {
        // ignore
      }
      const created = await findCreatedProposal();
      if (created && toCount(created.status) === 1) {
        const fresh = await fetchJsonOk<DocumentDetailDTO>(
          `/api/documents/${encodeURIComponent(doc.id)}`,
        );
        setAcceptedVersion(
          fresh
            ? toCount(fresh.currentVersion.version)
            : toCount(created.status) === 1
              ? baseVersionNumber + 1
              : baseVersionNumber,
        );
        setPending(false);
        return;
      }
      setPending(false);
      if (created) {
        router.push(`/proposals/${created.proposalId}`);
      } else {
        // WORKAROUND(BE-03): POST /proposals отвечает 204 без id — найти созданное
        // предложение для редиректа можно только поиском по «Моим предложениям».
        router.push(`/c/${communityId}/d/${slug}`);
      }
      router.refresh();
      return;
    }

    setPending(false);

    if (response.status === 401) {
      setSessionExpired(true);
      return;
    }

    let problem: ProblemDetails | null = null;
    try {
      problem = (await response.json()) as ProblemDetails;
    } catch {
      problem = null;
    }

    const isBaseConflict =
      response.status === 409 &&
      ((problem?.title ?? "").includes("BaseVersion") ||
        (problem?.detail ?? "").includes("BaseVersion"));
    if (isBaseConflict) {
      const fresh = await fetchFreshConflict();
      if (fresh) {
        setConflict(fresh);
        setConflictOpen(true);
        return;
      }
      setFormError(
        "Страница обновилась. Обновите страницу и перенесите правку вручную.",
      );
      return;
    }

    if (response.status === 403) {
      setFormError("У вас нет прав на предложение правок");
      return;
    }
    if (response.status === 404) {
      setFormError("Документ не найден или у вас нет к нему доступа");
      return;
    }

    if (response.status === 400 || response.status === 422) {
      const mapped: Record<string, string> = {};
      if (problem?.errors) {
        for (const [rawKey, messages] of Object.entries(problem.errors)) {
          const field = rawKey.toLowerCase();
          const message = messages?.[0];
          if (
            (field === "title" || field === "content" || field === "description") &&
            message &&
            !mapped[field]
          ) {
            mapped[field] = message;
          }
        }
      }
      if (Object.keys(mapped).length > 0) {
        setFieldErrors(mapped);
        focusFirstError(mapped);
      } else {
        setFormError("Проверьте введённые данные и попробуйте ещё раз");
      }
      return;
    }

    setFormError(
      response.status === 502
        ? NETWORK_ERROR_TEXT
        : "Не удалось отправить предложение. Попробуйте ещё раз",
    );
  }

  function closeConflictDialog() {
    conflictDialogRef.current?.close();
    setConflictOpen(false);
  }

  function loadNewVersion() {
    if (!conflict) return;
    setBaseVersionId(conflict.versionId);
    setBaseVersionNumber(conflict.versionNumber);
    setBaseContent(conflict.content);
    setDefaultTitle(conflict.title);
    setTitle(conflict.title);
    setEditorInitial(conflict.content);
    setContent(conflict.content);
    setIsDirty(false);
    closeConflictDialog();
  }

  function transferManually() {
    if (!conflict) return;
    setBaseVersionId(conflict.versionId);
    setBaseVersionNumber(conflict.versionNumber);
    setBaseContent(conflict.content);
    setDefaultTitle(conflict.title);
    setIsDirty(content.trim() !== conflict.content.trim());
    closeConflictDialog();
  }

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} />

      <main className="mx-auto max-w-[1120px] px-4 pb-16 pt-12 md:px-8">
        <Link
          href={`/c/${communityId}/d/${slug}`}
          className="inline-flex items-center gap-2 text-[13px] leading-[18px]"
          style={{ color: "var(--muted)" }}
        >
          <ArrowLeft size={16} aria-hidden />
          К документу
        </Link>

        {sessionExpired ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сессия истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите снова, чтобы предложить правку.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : loadState === "notfound" ? (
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
        ) : loadState === "loading" ? (
          <div aria-hidden className="mt-8 space-y-4">
            <span className="sr-only" role="status">
              Загружаем документ
            </span>
            <div className="skeleton w-1/2" style={{ height: "30px" }} />
            <div className="skeleton w-2/3" />
            <div className="skeleton w-full" style={{ height: "320px" }} />
          </div>
        ) : loadState === "error" || !doc ? (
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
        ) : acceptedVersion !== null ? (
          <div className="mt-8 max-w-[640px]">
            <p
              className="notice flex items-start gap-2 text-[13px] leading-[18px]"
              role="status"
              style={{
                background: "var(--success-soft)",
                borderColor: "var(--success)",
              }}
            >
              <CircleCheck size={16} aria-hidden className="mt-[1px] shrink-0" />
              <span>
                <strong>Правка принята, версия {acceptedVersion}.</strong>{" "}
                Новая версия уже опубликована на странице документа.
              </span>
            </p>
            <div className="mt-6 flex flex-wrap gap-2">
              <Link href={`/c/${communityId}/d/${slug}`} className="btn btn-primary">
                К документу
              </Link>
              <Link href="/home" className="btn btn-secondary">
                На главную
              </Link>
            </div>
          </div>
        ) : (
          <>
            <h1 className="mt-4 text-[24px] font-semibold leading-[30px]">
              Предложить правку
            </h1>
            <p className="muted mt-2">
              <span className="mono">{slug}</span>
              {" · основано на "}
              <span className="mono">v{baseVersionNumber}</span>
            </p>

            {draftStale && (
              <p
                className="notice mt-4 flex items-start gap-2 text-[13px] leading-[18px]"
                role="status"
                style={{
                  background: "var(--warning-soft)",
                  borderColor: "var(--warning)",
                }}
              >
                <History size={16} aria-hidden className="mt-[1px] shrink-0" />
                <span>
                  Черновик основан на устаревшей версии страницы. Текст
                  черновика восстановлен — перенесите изменения в актуальный
                  текст перед отправкой.
                </span>
              </p>
            )}

            <form onSubmit={onSubmit} noValidate className="mt-8 max-w-[820px]">
              {formError && (
                <p
                  className="notice notice-error mb-4 flex items-start gap-2 text-[13px] leading-[18px]"
                  role="alert"
                >
                  <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                  <span>{formError}</span>
                </p>
              )}

              <div>
                <label className="label" htmlFor="proposal-title">
                  Заголовок предложения
                </label>
                <input
                  id="proposal-title"
                  name="title"
                  className="input"
                  autoComplete="off"
                  autoFocus
                  value={title}
                  onChange={(event) => {
                    setTitle(event.target.value);
                    if (fieldErrors.title) {
                      setFieldErrors((prev) => ({ ...prev, title: "" }));
                    }
                  }}
                  onBlur={() =>
                    setFieldErrors((prev) => ({
                      ...prev,
                      title: validate({ title, content }).title ?? "",
                    }))
                  }
                  aria-invalid={fieldErrors.title ? true : undefined}
                  aria-describedby={
                    fieldErrors.title ? "proposal-title-error" : undefined
                  }
                />
                {fieldErrors.title && (
                  <p id="proposal-title-error" className="field-error">
                    {fieldErrors.title}
                  </p>
                )}
              </div>

              <div className="mt-4">
                <label className="label" htmlFor="doc-content">
                  Текст
                </label>
                {editorInitial !== null && (
                  <MarkdownEditor
                    inputId="doc-content"
                    initialMarkdown={editorInitial}
                    baselineMarkdown={baseContent}
                    disabled={pending}
                    invalid={Boolean(fieldErrors.content)}
                    describedBy={
                      fieldErrors.content
                        ? "doc-content-error doc-content-hint"
                        : "doc-content-hint"
                    }
                    onChange={(markdown, meta) => {
                      setContent(markdown);
                      setIsDirty(meta.dirty);
                      if (fieldErrors.content) {
                        setFieldErrors((prev) => ({ ...prev, content: "" }));
                      }
                    }}
                    onBlur={() =>
                      setFieldErrors((prev) => ({
                        ...prev,
                        content: validate({ title, content }).content ?? "",
                      }))
                    }
                  />
                )}
                <p id="doc-content-hint" className="field-hint">
                  Текст преобразуется в Markdown перед отправкой.
                </p>
                {fieldErrors.content && (
                  <p id="doc-content-error" className="field-error">
                    {fieldErrors.content}
                  </p>
                )}
              </div>

              <div className="mt-4">
                <label className="label" htmlFor="proposal-description">
                  Описание{" "}
                  <span style={{ color: "var(--muted)", fontWeight: 400 }}>
                    (необязательно)
                  </span>
                </label>
                <textarea
                  id="proposal-description"
                  name="description"
                  className="input"
                  rows={3}
                  placeholder="Что и зачем изменили"
                  value={description}
                  onChange={(event) => setDescription(event.target.value)}
                />
              </div>

              <div className="mt-6 flex flex-wrap items-center gap-3">
                <button
                  type="submit"
                  className="btn btn-primary"
                  disabled={pending || !isDirty}
                  aria-busy={pending}
                >
                  {pending ? "Отправляем…" : "Отправить на голосование"}
                </button>
                {!pending && !isDirty && (
                  <span className="muted">Пока нет изменений</span>
                )}
              </div>
            </form>
          </>
        )}
      </main>

      <dialog
        ref={conflictDialogRef}
        className="modal"
        aria-labelledby="conflict-title"
        onClose={() => setConflictOpen(false)}
      >
        <h2
          id="conflict-title"
          className="flex items-start gap-2 text-[18px] font-semibold leading-[24px]"
        >
          <History size={20} aria-hidden className="mt-[2px] shrink-0" />
          Страница изменилась
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          Страница обновилась до версии {conflict?.versionNumber}. Ваша правка
          сохранена в редакторе — обновите основу и отправьте ещё раз.
        </p>
        <div className="modal-actions">
          <button
            ref={loadNewRef}
            type="button"
            className="btn btn-secondary"
            onClick={loadNewVersion}
          >
            Загрузить новую версию
          </button>
          <button
            type="button"
            className="btn btn-primary"
            onClick={transferManually}
          >
            Перенести правку вручную
          </button>
        </div>
      </dialog>
    </div>
  );
}

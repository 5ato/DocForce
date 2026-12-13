"use client";

import { useEffect, useState, type FormEvent } from "react";
import dynamic from "next/dynamic";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { ArrowLeft, CircleAlert, FileText } from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type { UserDTO } from "@/lib/api-types";
import { isReservedSlug, SLUG_PATTERN, slugify } from "@/lib/slug";

const FIELD_IDS = {
  title: "doc-title",
  slug: "doc-slug",
  content: "doc-content",
} as const;

// TipTap работает только в браузере: грузим клиентский компонент динамически,
// без SSR, чтобы редактор не рендерился на сервере при сборке страницы.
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

export function CreateDocumentForm({ communityId }: { communityId: string }) {
  const router = useRouter();
  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [title, setTitle] = useState("");
  const [slug, setSlug] = useState("");
  const [slugTouched, setSlugTouched] = useState(false);
  const [content, setContent] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    let cancelled = false;
    void fetch("/api/users/me")
      .then(async (response) => {
        if (cancelled) return;
        if (response.status === 401) {
          setSessionExpired(true);
          return;
        }
        if (response.ok) {
          setMe((await response.json()) as UserDTO);
        }
      })
      .catch(() => {
        // Шапка без имени — не критично для формы.
      });
    return () => {
      cancelled = true;
    };
  }, []);

  function normalizedSlug(): string {
    return slugify(slug || title);
  }

  function validate(values: { title: string; slug: string; content: string }) {
    const errors: Record<string, string> = {};
    if (!values.title.trim()) {
      errors.title = "Укажите заголовок";
    }
    const finalSlug = slugify(values.slug || values.title);
    if (!finalSlug) {
      errors.slug = "Укажите slug";
    } else if (!SLUG_PATTERN.test(finalSlug)) {
      errors.slug =
        "Только строчные латинские буквы, цифры и дефисы, без дефиса в начале и конце";
    } else if (isReservedSlug(finalSlug)) {
      errors.slug = "Этот slug зарезервирован";
    }
    if (!values.content.trim()) {
      errors.content = "Напишите текст страницы";
    }
    return errors;
  }

  function focusFirstError(errors: Record<string, string>) {
    for (const field of ["title", "slug", "content"] as const) {
      if (errors[field]) {
        document.getElementById(FIELD_IDS[field])?.focus();
        return;
      }
    }
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);

    const finalSlug = normalizedSlug();
    const errors = validate({ title, slug: finalSlug, content });
    setSlug(finalSlug);
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) {
      focusFirstError(errors);
      return;
    }

    setPending(true);

    let response: Response;
    try {
      response = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}/documents`,
        {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            slug: finalSlug,
            title: title.trim(),
            content,
          }),
        },
      );
    } catch {
      setPending(false);
      setFormError(NETWORK_ERROR_TEXT);
      return;
    }

    if (response.ok) {
      // Пока ведём на главную авторизованных; позже — на страницу документа.
      router.push("/home");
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

    if (response.status === 403) {
      setFormError("У вас нет прав на создание документов в этом сообществе");
      return;
    }

    if (response.status === 404) {
      setFormError("Сообщество не найдено или у вас нет к нему доступа");
      return;
    }

    if (response.status === 409) {
      const message = "Этот slug уже занят в сообществе";
      setFieldErrors({ slug: message });
      focusFirstError({ slug: message });
      return;
    }

    if (response.status === 400 || response.status === 422) {
      const mapped: Record<string, string> = {};
      if (problem?.errors) {
        for (const [key, messages] of Object.entries(problem.errors)) {
          const field = key.toLowerCase();
          const message = messages?.[0];
          if (
            (field === "slug" || field === "title" || field === "content") &&
            message &&
            !mapped[field]
          ) {
            mapped[field] = message;
          }
        }
      }
      const detail = problem?.detail ?? "";
      if (!mapped.slug && /slug/i.test(detail)) {
        mapped.slug = "Проверьте slug и попробуйте ещё раз";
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
        : "Не удалось создать документ. Попробуйте ещё раз",
    );
  }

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

        <h1 className="mt-4 text-[24px] font-semibold leading-[30px]">
          Новый документ
        </h1>

        <p
          className="notice mt-4 flex items-start gap-2 text-[13px] leading-[18px]"
          role="status"
          style={{ background: "var(--info-soft)", borderColor: "var(--info)" }}
        >
          <FileText size={16} aria-hidden className="mt-[1px] shrink-0" />
          <span>
            Страница создаётся сразу в версии v1 — без голосования; следующие
            правки нужно будет согласовывать.
          </span>
        </p>

        {sessionExpired ? (
          <div className="py-12 text-center">
            <p
              className="notice notice-error inline-flex items-start gap-2 text-left text-[13px] leading-[18px]"
              role="alert"
            >
              <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
              <span>Сессия истекла. Войдите снова, чтобы создать документ.</span>
            </p>
            <div>
              <Link href="/login" className="btn btn-primary mt-6">
                Войти
              </Link>
            </div>
          </div>
        ) : (
          <form onSubmit={onSubmit} noValidate className="mt-8 max-w-[760px]">
            {formError && (
              <p
                className="notice notice-error mb-4 flex items-start gap-2 text-[13px] leading-[18px]"
                role="alert"
              >
                <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                <span>{formError}</span>
              </p>
            )}

            <div className="grid gap-4 sm:grid-cols-2">
              <div>
                <label className="label" htmlFor="doc-title">
                  Заголовок
                </label>
                <input
                  id="doc-title"
                  name="title"
                  className="input"
                  autoComplete="off"
                  autoFocus
                  value={title}
                  onChange={(event) => {
                    const value = event.target.value;
                    setTitle(value);
                    if (!slugTouched) {
                      setSlug(slugify(value));
                    }
                    if (fieldErrors.title) {
                      setFieldErrors((prev) => ({ ...prev, title: "" }));
                    }
                  }}
                  onBlur={() =>
                    setFieldErrors((prev) => ({
                      ...prev,
                      title: validate({ title, slug, content }).title ?? "",
                    }))
                  }
                  aria-invalid={fieldErrors.title ? true : undefined}
                  aria-describedby={
                    fieldErrors.title ? "doc-title-error" : undefined
                  }
                />
                {fieldErrors.title && (
                  <p id="doc-title-error" className="field-error">
                    {fieldErrors.title}
                  </p>
                )}
              </div>

              <div>
                <label className="label" htmlFor="doc-slug">
                  Slug
                </label>
                <input
                  id="doc-slug"
                  name="slug"
                  className="input mono"
                  autoComplete="off"
                  autoCapitalize="off"
                  autoCorrect="off"
                  spellCheck={false}
                  placeholder="deploy-guide"
                  value={slug}
                  onChange={(event) => {
                    const value = event.target.value.toLowerCase();
                    setSlug(value);
                    setSlugTouched(value.length > 0);
                    if (fieldErrors.slug) {
                      setFieldErrors((prev) => ({ ...prev, slug: "" }));
                    }
                  }}
                  onBlur={() => {
                    const normalized = slug ? slugify(slug) : slug;
                    setSlug(normalized);
                    setFieldErrors((prev) => ({
                      ...prev,
                      slug: validate({ title, slug: normalized, content })
                        .slug ?? "",
                    }));
                  }}
                  aria-invalid={fieldErrors.slug ? true : undefined}
                  aria-describedby={
                    fieldErrors.slug
                      ? "doc-slug-error doc-slug-hint"
                      : "doc-slug-hint"
                  }
                />
                <p id="doc-slug-hint" className="field-hint">
                  Строчные латинские буквы, цифры и дефисы — например,{" "}
                  <span className="mono">deploy-guide</span>. Подставляется из
                  заголовка.
                </p>
                {fieldErrors.slug && (
                  <p id="doc-slug-error" className="field-error">
                    {fieldErrors.slug}
                  </p>
                )}
              </div>
            </div>

            <div className="mt-4">
              <label className="label" htmlFor="doc-content">
                Текст
              </label>
              <MarkdownEditor
                inputId="doc-content"
                initialMarkdown=""
                disabled={pending}
                invalid={Boolean(fieldErrors.content)}
                describedBy={
                  fieldErrors.content
                    ? "doc-content-error doc-content-hint"
                    : "doc-content-hint"
                }
                onChange={(markdown) => {
                  setContent(markdown);
                  if (fieldErrors.content) {
                    setFieldErrors((prev) => ({ ...prev, content: "" }));
                  }
                }}
                onBlur={() =>
                  setFieldErrors((prev) => ({
                    ...prev,
                    content: validate({ title, slug, content }).content ?? "",
                  }))
                }
              />
              <p id="doc-content-hint" className="field-hint">
                Текст преобразуется в Markdown перед отправкой.
              </p>
              {fieldErrors.content && (
                <p id="doc-content-error" className="field-error">
                  {fieldErrors.content}
                </p>
              )}
            </div>

            <button
              type="submit"
              className="btn btn-primary mt-6"
              disabled={pending}
              aria-busy={pending}
            >
              {pending ? "Создаём…" : "Создать документ"}
            </button>
          </form>
        )}
      </main>
    </div>
  );
}

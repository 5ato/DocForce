"use client";

import { useEffect, useState, type FormEvent } from "react";
import Link from "next/link";
import { CircleAlert, CircleCheck } from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type { UserDTO } from "@/lib/api-types";
import { formatDate } from "@/lib/format-date";

export function ProfilePage() {
  const [user, setUser] = useState<UserDTO | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadFailed, setLoadFailed] = useState(false);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [username, setUsername] = useState("");
  const [fieldError, setFieldError] = useState("");
  const [formError, setFormError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const [pending, setPending] = useState(false);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let cancelled = false;

    void fetch("/api/users/me")
      .then(async (response) => {
        if (cancelled) return;
        if (response.status === 401) {
          setSessionExpired(true);
          setLoading(false);
          return;
        }
        if (!response.ok) {
          setLoadFailed(true);
          setLoading(false);
          return;
        }
        const data = (await response.json()) as UserDTO;
        if (cancelled) return;
        setUser(data);
        setUsername(data.username);
        setLoading(false);
      })
      .catch(() => {
        if (cancelled) return;
        setLoadFailed(true);
        setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [reloadKey]);

  const trimmed = username.trim();
  const unchanged = !user || trimmed === user.username;
  const saveDisabled = pending || loading || unchanged || !trimmed;

  function validate(value: string) {
    return value.trim() ? "" : "Укажите имя пользователя";
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);
    setSaved(false);

    const error = validate(username);
    setFieldError(error);
    if (error) {
      document.getElementById("profile-username")?.focus();
      return;
    }
    if (!user || trimmed === user.username) return;

    setPending(true);

    let response: Response;
    try {
      response = await fetch("/api/users/me", {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ username: trimmed }),
      });
    } catch {
      setPending(false);
      setFormError(NETWORK_ERROR_TEXT);
      return;
    }

    if (response.ok) {
      // Не перечитываем /users/me: доверяем отправленному значению.
      setUser({ ...user, username: trimmed });
      setPending(false);
      setSaved(true);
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

    if (
      response.status === 400 ||
      response.status === 409 ||
      response.status === 422
    ) {
      const fieldMessage =
        problem?.errors?.username?.[0] ??
        problem?.errors?.Username?.[0] ??
        Object.values(problem?.errors ?? {}).flat()[0];
      const detail = problem?.detail ?? "";
      if (
        fieldMessage ||
        /already|taken|занят|exist/i.test(detail) ||
        response.status === 409
      ) {
        setFieldError(fieldMessage ?? "Это имя пользователя уже занято");
        document.getElementById("profile-username")?.focus();
      } else {
        setFormError("Проверьте имя и попробуйте ещё раз");
      }
      return;
    }

    setFormError(
      response.status === 502
        ? NETWORK_ERROR_TEXT
        : "Не удалось сохранить имя. Попробуйте ещё раз",
    );
  }

  const initial = user?.username?.trim()
    ? user.username.trim().charAt(0).toUpperCase()
    : "?";

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={user?.username ?? null} profileActive />

      <main className="mx-auto w-full max-w-[640px] px-4 pb-16 pt-12 md:px-8">
        <h1 className="text-[24px] font-semibold leading-[30px]">Профиль</h1>

        {sessionExpired ? (
          <div className="py-12 text-center">
            <p
              className="notice notice-error inline-flex items-start gap-2 text-left text-[13px] leading-[18px]"
              role="alert"
            >
              <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
              <span>
                Сессия истекла. Войдите снова, чтобы изменить профиль.
              </span>
            </p>
            <div>
              <Link href="/login" className="btn btn-primary mt-6">
                Войти
              </Link>
            </div>
          </div>
        ) : loadFailed ? (
          <div className="mt-8">
            <p
              className="notice notice-error flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
              role="alert"
            >
              <span className="flex items-start gap-2">
                <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                Не удалось загрузить профиль. Попробуйте ещё раз.
              </span>
              <button
                type="button"
                className="btn btn-secondary"
                onClick={() => {
                  setLoadFailed(false);
                  setLoading(true);
                  setReloadKey((key) => key + 1);
                }}
              >
                Повторить
              </button>
            </p>
          </div>
        ) : (
          <section className="card mt-8" aria-labelledby="profile-username-heading">
            <div className="flex flex-wrap items-center gap-4">
              <span
                className="inline-flex h-12 w-12 shrink-0 items-center justify-center text-[18px] font-semibold"
                style={{
                  borderRadius: "50%",
                  background: "var(--sunken)",
                  border: "1px solid var(--control)",
                  color: "var(--text)",
                }}
                aria-hidden
              >
                {initial}
              </span>
              <div>
                <h2
                  id="profile-username-heading"
                  className="text-[15px] font-semibold leading-[22px]"
                >
                  {loading ? (
                    <span className="skeleton inline-block w-32" aria-hidden />
                  ) : (
                    user?.username
                  )}
                </h2>
                <p className="muted mt-1">
                  {loading ? (
                    "Загружаем профиль…"
                  ) : user ? (
                    <>
                      в системе с{" "}
                      <time dateTime={user.createdAt}>
                        {formatDate(user.createdAt)}
                      </time>
                    </>
                  ) : null}
                </p>
              </div>
            </div>

            <div
              className="my-6"
              style={{ borderTop: "1px solid var(--border)" }}
              aria-hidden
            />

            {saved && (
              <p
                className="notice mb-4 flex items-start gap-2 text-[13px] leading-[18px]"
                role="status"
                style={{
                  background: "var(--success-soft)",
                  borderColor: "var(--success)",
                }}
              >
                <CircleCheck size={16} aria-hidden className="mt-[1px] shrink-0" />
                Имя пользователя обновлено.
              </p>
            )}

            {formError && (
              <p
                className="notice notice-error mb-4 flex items-start gap-2 text-[13px] leading-[18px]"
                role="alert"
              >
                <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                <span>{formError}</span>
              </p>
            )}

            <form onSubmit={onSubmit} noValidate>
              <div>
                <label className="label" htmlFor="profile-username">
                  Имя пользователя
                </label>
                <input
                  id="profile-username"
                  name="username"
                  className="input"
                  autoComplete="username"
                  autoCapitalize="off"
                  autoCorrect="off"
                  spellCheck={false}
                  value={username}
                  disabled={loading}
                  onChange={(event) => {
                    setUsername(event.target.value);
                    if (fieldError) setFieldError("");
                    if (saved) setSaved(false);
                  }}
                  onBlur={() => {
                    if (username || fieldError) setFieldError(validate(username));
                  }}
                  aria-invalid={fieldError ? true : undefined}
                  aria-describedby={
                    fieldError
                      ? "profile-username-error profile-username-hint"
                      : "profile-username-hint"
                  }
                />
                <p id="profile-username-hint" className="field-hint">
                  Это имя видят другие участники ваших сообществ.
                </p>
                {fieldError && (
                  <p id="profile-username-error" className="field-error">
                    {fieldError}
                  </p>
                )}
              </div>

              <div className="mt-6 flex flex-wrap items-center gap-3">
                <button
                  type="submit"
                  className="btn btn-primary"
                  disabled={saveDisabled}
                  aria-busy={pending}
                >
                  {pending ? "Сохраняем…" : "Сохранить"}
                </button>
                {!pending && unchanged && user && (
                  <span className="muted">Имя не изменилось</span>
                )}
              </div>
            </form>
          </section>
        )}
      </main>
    </div>
  );
}

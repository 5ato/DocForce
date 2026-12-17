"use client";

import { useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CircleAlert } from "lucide-react";
import {
  fieldErrorsFromProblem,
  NETWORK_ERROR_TEXT,
  submitAuth,
} from "@/lib/auth-client";
import { PasswordInput } from "./password-input";

const FIELD_IDS = { username: "username", password: "password" } as const;

export function LoginForm({ returnTo = "/home" }: { returnTo?: string }) {
  const router = useRouter();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  function focusFirstError(errors: Record<string, string>) {
    for (const field of ["username", "password"] as const) {
      if (errors[field]) {
        document.getElementById(FIELD_IDS[field])?.focus();
        return;
      }
    }
  }

  function validate(values: { username: string; password: string }) {
    const errors: Record<string, string> = {};
    if (!values.username.trim()) errors.username = "Укажите имя пользователя";
    if (!values.password) errors.password = "Укажите пароль";
    return errors;
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);

    const errors = validate({ username, password });
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) {
      focusFirstError(errors);
      return;
    }

    setPending(true);
    const result = await submitAuth("/api/auth/login", {
      username: username.trim(),
      password,
    });

    if (result.ok) {
      router.push(returnTo);
      router.refresh();
      return;
    }

    setPending(false);

    const detail = result.problem?.detail ?? "";
    if (
      result.status === 401 ||
      result.status === 404 ||
      (result.status === 400 && /incorrect/i.test(detail))
    ) {
      // Не раскрываем, что именно не совпало: имени нет или пароль неверен.
      // Backend неверный пароль отдаёт как 400 User.BadRequest.
      setFormError("Неверное имя или пароль");
      return;
    }

    if (result.status === 400 || result.status === 422) {
      const mapped = fieldErrorsFromProblem(result.problem);
      if (Object.keys(mapped).length > 0) {
        setFieldErrors(mapped);
        focusFirstError(mapped);
      } else {
        setFormError("Проверьте введённые данные и попробуйте ещё раз");
      }
      return;
    }

    setFormError(
      result.status === 0 || result.status === 502
        ? NETWORK_ERROR_TEXT
        : "Не удалось войти. Попробуйте ещё раз",
    );
  }

  return (
    <form onSubmit={onSubmit} noValidate>
      {formError && (
        <p className="notice notice-error mb-4 flex items-start gap-2 text-[13px] leading-[18px]" role="alert">
          <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
          <span>{formError}</span>
        </p>
      )}

      <div className="space-y-4">
        <div>
          <label className="label" htmlFor="username">
            Имя пользователя
          </label>
          <input
            id="username"
            name="username"
            className="input"
            autoComplete="username"
            autoCapitalize="off"
            autoCorrect="off"
            spellCheck={false}
            value={username}
            onChange={(event) => {
              setUsername(event.target.value);
              if (fieldErrors.username) {
                setFieldErrors((prev) => ({ ...prev, username: "" }));
              }
            }}
            onBlur={() =>
              setFieldErrors((prev) => ({
                ...prev,
                username: validate({ username, password }).username ?? "",
              }))
            }
            aria-invalid={fieldErrors.username ? true : undefined}
            aria-describedby={
              fieldErrors.username ? "login-username-error" : undefined
            }
          />
          {fieldErrors.username && (
            <p id="login-username-error" className="field-error">
              {fieldErrors.username}
            </p>
          )}
        </div>

        <div>
          <PasswordInput
            id="password"
            label="Пароль"
            name="password"
            autoComplete="current-password"
            value={password}
            onChange={(value) => {
              setPassword(value);
              if (fieldErrors.password) {
                setFieldErrors((prev) => ({ ...prev, password: "" }));
              }
            }}
            onBlur={() =>
              setFieldErrors((prev) => ({
                ...prev,
                password: validate({ username, password }).password ?? "",
              }))
            }
            invalid={Boolean(fieldErrors.password)}
            describedBy={
              fieldErrors.password ? "login-password-error" : undefined
            }
          />
          {fieldErrors.password && (
            <p id="login-password-error" className="field-error">
              {fieldErrors.password}
            </p>
          )}
        </div>
      </div>

      <button
        type="submit"
        className="btn btn-primary mt-6 w-full"
        disabled={pending}
        aria-busy={pending}
      >
        {pending ? "Отправляем…" : "Войти"}
      </button>

      <p className="mt-6 text-center text-[13px] leading-[18px]">
        <span style={{ color: "var(--muted)" }}>Нет аккаунта? </span>
        <Link
          href={
            returnTo !== "/home"
              ? `/register?returnTo=${encodeURIComponent(returnTo)}`
              : "/register"
          }
        >
          Зарегистрироваться
        </Link>
      </p>
    </form>
  );
}

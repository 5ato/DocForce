"use client";

import { useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CircleAlert } from "lucide-react";
import {
  NETWORK_ERROR_TEXT,
  type ProblemDetails,
} from "@/lib/auth-client";

export function CreateCommunityForm() {
  const router = useRouter();
  const [name, setName] = useState("");
  const [fieldError, setFieldError] = useState("");
  const [formError, setFormError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  function validate(value: string) {
    return value.trim() ? "" : "Укажите название сообщества";
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);

    const error = validate(name);
    setFieldError(error);
    if (error) {
      document.getElementById("community-name")?.focus();
      return;
    }

    setPending(true);

    let response: Response;
    try {
      response = await fetch("/api/communities", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ name: name.trim() }),
      });
    } catch {
      setPending(false);
      setFormError(NETWORK_ERROR_TEXT);
      return;
    }

    if (response.ok) {
      router.push("/home?created=1");
      router.refresh();
      return;
    }

    setPending(false);

    if (response.status === 401) {
      router.push("/login");
      router.refresh();
      return;
    }

    let problem: ProblemDetails | null = null;
    try {
      problem = (await response.json()) as ProblemDetails;
    } catch {
      problem = null;
    }

    if (response.status === 400 || response.status === 422) {
      // Сообщение об ошибке поля name достаём из ProblemDetails напрямую.
      const message =
        problem?.errors?.name?.[0] ??
        Object.values(problem?.errors ?? {}).flat()[0];
      if (message) {
        setFieldError(message);
        document.getElementById("community-name")?.focus();
      } else {
        setFormError("Проверьте название и попробуйте ещё раз");
      }
      return;
    }

    setFormError(
      response.status === 502
        ? NETWORK_ERROR_TEXT
        : "Не удалось создать сообщество. Попробуйте ещё раз",
    );
  }

  return (
    <form onSubmit={onSubmit} noValidate>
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
        <label className="label" htmlFor="community-name">
          Название сообщества
        </label>
        <input
          id="community-name"
          name="name"
          className="input"
          autoComplete="off"
          autoFocus
          value={name}
          onChange={(event) => {
            setName(event.target.value);
            if (fieldError) setFieldError("");
          }}
          onBlur={() => setFieldError(validate(name))}
          aria-invalid={fieldError ? true : undefined}
          aria-describedby={fieldError ? "community-name-error" : undefined}
        />
        {fieldError && (
          <p id="community-name-error" className="field-error">
            {fieldError}
          </p>
        )}
      </div>

      <button
        type="submit"
        className="btn btn-primary mt-6 w-full"
        disabled={pending}
        aria-busy={pending}
      >
        {pending ? "Создаём…" : "Создать сообщество"}
      </button>

      <p className="mt-6 text-center text-[13px] leading-[18px]">
        <Link href="/home">Вернуться на главную</Link>
      </p>
    </form>
  );
}

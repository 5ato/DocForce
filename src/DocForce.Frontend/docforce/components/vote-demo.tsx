"use client";

import { useState } from "react";
import {
  CircleCheck,
  CircleDashed,
  CircleDot,
  CircleX,
  RotateCcw,
} from "lucide-react";

type DemoState = "open" | "rejecting" | "approved" | "rejected";

const VOTERS = [
  { name: "ivan", decision: "approve" as const, note: "автор, голос засчитан сразу" },
  { name: "вы", decision: "pending" as const, note: "ваш голос ещё не отдан" },
] as const;

export function VoteDemo() {
  const [state, setState] = useState<DemoState>("open");
  const [comment, setComment] = useState("");

  const yourDecision =
    state === "approved"
      ? ("approve" as const)
      : state === "rejected"
        ? ("reject" as const)
        : ("pending" as const);

  const approvedCount = state === "approved" ? 2 : 1;
  const rejectedCount = state === "rejected" ? 1 : 0;

  function reset() {
    setState("open");
    setComment("");
  }

  return (
    <div className="card" aria-label="Пример карточки предложения">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div>
          <p className="mono" style={{ color: "var(--muted)" }}>
            /deploy-guide <span aria-hidden>·</span> основано на{" "}
            <span style={{ color: "var(--text)" }}>v7</span>
          </p>
          <p
            className="mt-2 text-[15px] font-semibold leading-[22px]"
            style={{ color: "var(--text)" }}
          >
            Обновить шаги отката в инструкции по релизу
          </p>
          <p className="muted mt-1">
            ivan, голосование до 15 декабря · попробуйте проголосовать
          </p>
        </div>

        {state === "approved" ? (
          <span className="badge status-approved">
            <CircleCheck size={14} aria-hidden />
            Принято
          </span>
        ) : state === "rejected" ? (
          <span className="badge status-rejected">
            <CircleX size={14} aria-hidden />
            Отклонено
          </span>
        ) : (
          <span className="badge status-open">
            <CircleDot size={14} aria-hidden />
            Открыто
          </span>
        )}
      </div>

      <div
        className="mono mt-4 overflow-x-auto whitespace-pre-wrap rounded p-4 leading-[1.7]"
        style={{
          background: "var(--sunken)",
          border: "1px solid var(--border)",
          borderRadius: "var(--r-card)",
          color: "var(--text)",
        }}
      >
        {`## Откат\n1. Остановите выкатку\n2. Верните предыдущий образ\n3. Проверьте health-check`}
        <span className="diff-added block" style={{ borderRadius: "var(--r-control)" }}>
          + 4. Зафиксируйте инцидент в журнале
        </span>
      </div>

      <div className="mt-6">
        <p className="text-[13px] font-medium" role="status">
          Одобрили {approvedCount} из 2
          {rejectedCount === 1 ? ", отклонили 1" : ""}. Текущая версия не
          меняется, пока голосование открыто.
        </p>
        <div className="mt-2 flex gap-[2px]" aria-hidden>
          {Array.from({ length: 2 }).map((_, i) => (
            <span
              key={i}
              className="h-1 flex-1"
              style={{
                background:
                  i < approvedCount
                    ? "var(--success)"
                    : rejectedCount === 1
                      ? "var(--danger)"
                      : "var(--border)",
              }}
            />
          ))}
        </div>

        <ul className="mt-4 list-none p-0">
          {VOTERS.map((voter) => {
            const decision = voter.name === "вы" ? yourDecision : voter.decision;
            return (
              <li
                key={voter.name}
                className="flex flex-wrap items-center justify-between gap-2 py-2"
                style={{ borderBottom: "1px solid var(--border)" }}
              >
                <span>
                  <span className="font-medium">{voter.name}</span>{" "}
                  <span className="muted">— {voter.note}</span>
                  {voter.name === "вы" && state === "rejected" && comment && (
                    <span className="muted block">«{comment}»</span>
                  )}
                </span>
                {decision === "approve" && (
                  <span className="badge vote-approve">
                    <CircleCheck size={14} aria-hidden /> Одобрено
                  </span>
                )}
                {decision === "reject" && (
                  <span className="badge vote-reject">
                    <CircleX size={14} aria-hidden /> Отклонено
                  </span>
                )}
                {decision === "pending" && (
                  <span className="badge vote-pending">
                    <CircleDashed size={14} aria-hidden /> Ожидает
                  </span>
                )}
              </li>
            );
          })}
        </ul>

        {state === "approved" && (
          <p className="notice mt-4 text-[13px]" role="status" style={{ background: "var(--success-soft)", borderColor: "var(--success)" }}>
            Единогласие достигнуто. Создана новая версия{" "}
            <span className="mono">v8</span>, страница <span className="mono">deploy-guide</span>{" "}
            теперь показывает новый текст.
          </p>
        )}

        {state === "rejected" && (
          <p className="notice notice-error mt-4 text-[13px]" role="status">
            Один голос «против» закрывает предложение сразу. Версия{" "}
            <span className="mono">v7</span> осталась текущей.
          </p>
        )}

        {state === "rejecting" && (
          <div className="mt-4">
            <label className="label" htmlFor="demo-comment">
              Комментарий к отклонению
            </label>
            <textarea
              id="demo-comment"
              className="input"
              rows={2}
              value={comment}
              onChange={(e) => setComment(e.target.value)}
              placeholder="Почему эту правку нельзя принимать"
              aria-describedby="demo-comment-hint"
            />
            <p id="demo-comment-hint" className="field-hint">
              Обязателен при отклонении: предложение сразу закроется.
            </p>
          </div>
        )}

        <div className="mt-4 flex flex-wrap items-center gap-2">
          {state === "open" && (
            <>
              <button
                type="button"
                className="btn btn-primary"
                onClick={() => setState("approved")}
              >
                <CircleCheck size={16} aria-hidden /> Одобрить
              </button>
              <button
                type="button"
                className="btn btn-danger"
                onClick={() => setState("rejecting")}
              >
                <CircleX size={16} aria-hidden /> Отклонить
              </button>
              <span className="muted">Голос нельзя изменить</span>
            </>
          )}

          {state === "rejecting" && (
            <>
              <button
                type="button"
                className="btn btn-danger-solid"
                disabled={comment.trim() === ""}
                onClick={() => setState("rejected")}
              >
                Отклонить предложение
              </button>
              <button
                type="button"
                className="btn btn-ghost"
                onClick={() => setState("open")}
              >
                Отмена
              </button>
              {comment.trim() === "" && (
                <span className="muted">Напишите комментарий, чтобы отклонить</span>
              )}
            </>
          )}

          {(state === "approved" || state === "rejected") && (
            <button type="button" className="btn btn-secondary" onClick={reset}>
              <RotateCcw size={16} aria-hidden /> Сбросить демо
            </button>
          )}
        </div>
      </div>
    </div>
  );
}

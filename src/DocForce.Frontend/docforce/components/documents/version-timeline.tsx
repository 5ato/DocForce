"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import type { VersionListItemDTO } from "@/lib/api-types";
import { toCount } from "@/lib/api-types";
import { formatDate } from "@/lib/format-date";

const PAD = 32;
const MIN_GAP_TIME = 48;
const EQUAL_STEP = 72;
const LINE_Y = 76;

type ScaleMode = "time" | "equal";

type TimelinePoint = {
  item: VersionListItemDTO;
  version: number;
  x: number;
};

export function VersionTimeline({
  items,
  selectedVersion,
  currentVersionNumber,
  onSelect,
  onPrefetch,
}: {
  items: VersionListItemDTO[];
  selectedVersion: number;
  currentVersionNumber: number;
  onSelect: (version: number) => void;
  onPrefetch: (version: number) => void;
}) {
  const [mode, setMode] = useState<ScaleMode>("time");
  const [hovered, setHovered] = useState<number | null>(null);
  const [measuredWidth, setMeasuredWidth] = useState(720);
  const outerRef = useRef<HTMLDivElement>(null);
  const buttonRefs = useRef<Record<number, HTMLButtonElement | null>>({});
  const pendingFocusRef = useRef<number | null>(null);

  useEffect(() => {
    const element = outerRef.current;
    if (!element) return;
    const observer = new ResizeObserver((entries) => {
      const width = entries[0]?.contentRect.width;
      if (width) setMeasuredWidth(width);
    });
    observer.observe(element);
    setMeasuredWidth(element.clientWidth || 720);
    return () => observer.disconnect();
  }, []);

  const sorted = useMemo(
    () =>
      [...items].sort(
        (a, b) => toCount(a.version) - toCount(b.version),
      ),
    [items],
  );

  const { points, innerWidth, ticks } = useMemo(() => {
    const n = sorted.length;
    if (n === 0) return { points: [] as TimelinePoint[], innerWidth: 0, ticks: [] as { x: number; label: string; edge: "start" | "mid" | "end" }[] };

    const times = sorted.map((item) => {
      const time = new Date(item.createdAt).getTime();
      return Number.isNaN(time) ? 0 : time;
    });
    const minGap = mode === "equal" ? EQUAL_STEP : MIN_GAP_TIME;
    const targetWidth = Math.max(
      measuredWidth,
      PAD * 2 + Math.max(0, n - 1) * minGap,
    );

    let xs: number[];
    if (n === 1) {
      xs = [PAD + 16];
    } else if (mode === "equal") {
      const step = Math.max(
        EQUAL_STEP,
        (targetWidth - PAD * 2) / (n - 1),
      );
      xs = sorted.map((_, index) => PAD + index * step);
    } else {
      const tMin = Math.min(...times);
      const tMax = Math.max(...times);
      const span = tMax - tMin;
      xs = [];
      sorted.forEach((_, index) => {
        const raw =
          span > 0
            ? PAD + ((times[index] - tMin) / span) * (targetWidth - PAD * 2)
            : PAD + index * MIN_GAP_TIME;
        const prev = xs[index - 1];
        xs.push(prev === undefined ? raw : Math.max(raw, prev + MIN_GAP_TIME));
      });
    }

    const width = Math.max(targetWidth, (xs[xs.length - 1] ?? PAD) + PAD);
    const result: TimelinePoint[] = sorted.map((item, index) => ({
      item,
      version: toCount(item.version),
      x: xs[index],
    }));

    const makeTick = (
      x: number,
      label: string,
      edge: "start" | "mid" | "end",
    ) => ({ x: Math.min(Math.max(x, 8), width - 8), label, edge });

    let tickList: { x: number; label: string; edge: "start" | "mid" | "end" }[] = [];
    if (mode === "time" && n > 1) {
      const tMin = Math.min(...times);
      const span = Math.max(...times) - tMin;
      tickList = [0, 0.25, 0.5, 0.75, 1].map((fraction, index) => {
        const x = PAD + fraction * (width - PAD * 2);
        const label = formatDate(new Date(tMin + span * fraction).toISOString());
        return makeTick(
          x,
          label,
          index === 0 ? "start" : index === 4 ? "end" : "mid",
        );
      });
    } else {
      const indices =
        n === 1
          ? [0]
          : Array.from(
              new Set([0, Math.floor((n - 1) / 2), n - 1]),
            );
      tickList = indices.map((index) => ({
        x: xs[index],
        label: formatDate(sorted[index].createdAt),
        edge:
          index === 0 ? "start" : index === n - 1 ? "end" : ("mid" as const),
      }));
    }

    return { points: result, innerWidth: width, ticks: tickList };
  }, [sorted, mode, measuredWidth]);

  useEffect(() => {
    const pending = pendingFocusRef.current;
    if (pending !== null && pending === selectedVersion) {
      buttonRefs.current[pending]?.focus();
      pendingFocusRef.current = null;
    }
  }, [selectedVersion]);

  function handleKeyDown(
    event: React.KeyboardEvent<HTMLButtonElement>,
    version: number,
  ) {
    const index = sorted.findIndex(
      (item) => toCount(item.version) === version,
    );
    if (index < 0) return;

    let targetIndex: number | null = null;
    if (event.key === "ArrowRight") targetIndex = Math.min(index + 1, sorted.length - 1);
    else if (event.key === "ArrowLeft") targetIndex = Math.max(index - 1, 0);
    else if (event.key === "Home") targetIndex = 0;
    else if (event.key === "End") targetIndex = sorted.length - 1;
    if (targetIndex === null) return;

    event.preventDefault();
    const target = toCount(sorted[targetIndex].version);
    pendingFocusRef.current = target;
    onSelect(target);
  }

  const hoveredPoint = points.find((point) => point.version === hovered) ?? null;

  const fullDate = (iso: string) =>
    new Intl.DateTimeFormat("ru-RU", {
      day: "numeric",
      month: "long",
      year: "numeric",
      hour: "2-digit",
      minute: "2-digit",
    }).format(new Date(iso));

  return (
    <div>
      <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
        <span className="muted">Точки на линии — принятые версии страницы</span>
        <div
          className="inline-flex overflow-hidden"
          style={{
            border: "1px solid var(--control)",
            borderRadius: "var(--r-control)",
            background: "var(--surface)",
          }}
          role="group"
          aria-label="Масштаб таймлайна"
        >
          {(
            [
              { value: "time", label: "Пропорционально времени" },
              { value: "equal", label: "Равные интервалы" },
            ] as { value: ScaleMode; label: string }[]
          ).map((option) => {
            const isActive = mode === option.value;
            return (
              <button
                key={option.value}
                type="button"
                className="btn btn-ghost"
                style={{
                  border: "none",
                  borderRadius: 0,
                  minHeight: "32px",
                  padding: "0 12px",
                  fontSize: "13px",
                  background: isActive ? "var(--sunken)" : undefined,
                  fontWeight: isActive ? 600 : 400,
                }}
                aria-pressed={isActive}
                onClick={() => setMode(option.value)}
              >
                {option.label}
              </button>
            );
          })}
        </div>
      </div>

      <div
        ref={outerRef}
        className="overflow-x-auto"
        style={{
          border: "1px solid var(--border)",
          borderRadius: "var(--r-card)",
          background: "var(--surface)",
        }}
      >
        <div
          className="relative"
          style={{ width: `${innerWidth}px`, height: "168px" }}
        >
          {/* Линия */}
          <div
            aria-hidden
            className="absolute"
            style={{
              top: `${LINE_Y}px`,
              left: `${PAD}px`,
              right: `${PAD}px`,
              height: "1px",
              background: "var(--control)",
            }}
          />

          {/* Засечки времени */}
          {ticks.map((tick, index) => (
            <div key={`${tick.label}-${index}`}>
              <span
                aria-hidden
                className="absolute block"
                style={{
                  left: `${tick.x}px`,
                  top: `${LINE_Y - 4}px`,
                  width: "1px",
                  height: "8px",
                  background: "var(--control)",
                }}
              />
              <span
                aria-hidden
                className="absolute whitespace-nowrap text-[13px] leading-[18px]"
                style={{
                  left: `${tick.x}px`,
                  bottom: "6px",
                  transform:
                    tick.edge === "start"
                      ? "none"
                      : tick.edge === "end"
                        ? "translateX(-100%)"
                        : "translateX(-50%)",
                  color: "var(--muted)",
                }}
              >
                {tick.label}
              </span>
            </div>
          ))}

          {/* Всплывающая подсказка */}
          {hoveredPoint && (
            <div
              aria-hidden
              className="pointer-events-none absolute z-20 max-w-[240px] px-3 py-2"
              style={{
                top: "6px",
                left: `clamp(124px, ${(hoveredPoint.x / innerWidth) * 100}%, calc(100% - 124px))`,
                transform: "translateX(-50%)",
                width: "max-content",
                background: "var(--sunken)",
                border: "1px solid var(--control)",
                borderRadius: "var(--r-card)",
              }}
            >
              <p className="text-[13px] font-semibold leading-[18px]">
                v{hoveredPoint.version} · {fullDate(hoveredPoint.item.createdAt)}
              </p>
              <p className="muted mt-1">
                {hoveredPoint.item.author.username}
              </p>
              {hoveredPoint.item.proposal?.description && (
                <p className="muted mt-1 line-clamp-2">
                  {hoveredPoint.item.proposal.description}
                </p>
              )}
            </div>
          )}

          {/* Точки */}
          {points.map((point) => {
            const isCurrent = point.version === currentVersionNumber || point.item.isCurrent;
            const isSelected = point.version === selectedVersion;
            return (
              <button
                key={point.item.id}
                ref={(element) => {
                  buttonRefs.current[point.version] = element;
                }}
                type="button"
                data-version-point={point.version}
                className="absolute flex flex-col items-center"
                style={{
                  left: `${point.x}px`,
                  top: `${LINE_Y - 16}px`,
                  width: "48px",
                  transform: "translateX(-50%)",
                  background: "transparent",
                  border: "none",
                  padding: 0,
                  cursor: "pointer",
                  color: "inherit",
                }}
                aria-label={`Версия ${point.version} от ${fullDate(point.item.createdAt)}, автор ${point.item.author.username}${isCurrent ? ", текущая" : ""}${isSelected ? ", выбрана" : ""}`}
                aria-pressed={isSelected}
                aria-current={isCurrent ? true : undefined}
                onClick={() => onSelect(point.version)}
                onMouseEnter={() => {
                  setHovered(point.version);
                  onPrefetch(point.version);
                }}
                onMouseLeave={() =>
                  setHovered((prev) => (prev === point.version ? null : prev))
                }
                onFocus={() => {
                  setHovered(point.version);
                  onPrefetch(point.version);
                }}
                onBlur={() =>
                  setHovered((prev) => (prev === point.version ? null : prev))
                }
                onKeyDown={(event) => handleKeyDown(event, point.version)}
              >
                <span
                  aria-hidden
                  className="flex items-center justify-center"
                  style={{
                    width: "20px",
                    height: "20px",
                    borderRadius: "50%",
                    border: `2px solid ${isCurrent ? "var(--text)" : isSelected ? "var(--link)" : "var(--control)"}`,
                    background: "var(--surface)",
                  }}
                >
                  <span
                    aria-hidden
                    style={{
                      width: "8px",
                      height: "8px",
                      borderRadius: "50%",
                      background: isCurrent
                        ? "var(--text)"
                        : isSelected
                          ? "var(--link)"
                          : "var(--control)",
                    }}
                  />
                </span>
                <span
                  className="mono mt-1"
                  style={{
                    color: isSelected || isCurrent ? "var(--text)" : "var(--muted)",
                    fontWeight: isSelected || isCurrent ? 600 : 400,
                  }}
                >
                  v{point.version}
                </span>
              </button>
            );
          })}
        </div>
      </div>

      {sorted.length === 1 && (
        <p className="muted mt-2 text-center">
          Страница пока не менялась
        </p>
      )}
    </div>
  );
}

import type { VoteTallyDTO } from "@/lib/api-types";
import { toCount } from "@/lib/api-types";

export function VoteTally({ tally }: { tally: VoteTallyDTO }) {
  const approved = toCount(tally.approved);
  const pending = toCount(tally.pending);
  const rejected = toCount(tally.rejected);
  const total = approved + pending + rejected;

  if (total === 0) {
    return <p className="muted">Голоса не зафиксированы</p>;
  }

  const segments: string[] = [
    ...Array.from({ length: approved }, () => "var(--success)"),
    ...Array.from({ length: rejected }, () => "var(--danger)"),
    ...Array.from({ length: pending }, () => "var(--border)"),
  ];

  return (
    <div>
      <p className="text-[13px] leading-[18px]" style={{ color: "var(--muted)" }}>
        Одобрили {approved} из {total}
        {rejected > 0 ? `, отклонили ${rejected}` : ""}
        {pending > 0 ? `, ожидают ${pending}` : ""}
      </p>
      <div className="mt-2 flex gap-[2px]" aria-hidden>
        {segments.map((color, index) => (
          <span
            key={index}
            className="h-1 flex-1"
            style={{ background: color }}
          />
        ))}
      </div>
    </div>
  );
}

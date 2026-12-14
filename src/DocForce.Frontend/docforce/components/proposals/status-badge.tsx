import {
  CircleCheck,
  CircleDot,
  CircleX,
  History,
  TimerOff,
  Undo2,
  type LucideIcon,
} from "lucide-react";
import { toCount } from "@/lib/api-types";

export const PROPOSAL_STATUS: Record<
  number,
  { key: string; label: string; icon: LucideIcon }
> = {
  0: { key: "open", label: "Открыто", icon: CircleDot },
  1: { key: "approved", label: "Принято", icon: CircleCheck },
  2: { key: "rejected", label: "Отклонено", icon: CircleX },
  3: { key: "withdrawn", label: "Отозвано", icon: Undo2 },
  4: { key: "expired", label: "Истекло", icon: TimerOff },
  5: { key: "outdated", label: "Устарело", icon: History },
};

export function StatusBadge({ status }: { status: number | string }) {
  const info = PROPOSAL_STATUS[toCount(status)];
  if (!info) {
    return (
      <span className="badge status-withdrawn">Статус {String(status)}</span>
    );
  }
  const Icon = info.icon;
  return (
    <span className={`badge status-${info.key}`}>
      <Icon size={14} aria-hidden />
      {info.label}
    </span>
  );
}

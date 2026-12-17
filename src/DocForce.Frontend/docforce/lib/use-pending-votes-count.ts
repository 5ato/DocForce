"use client";

import { useQuery } from "@tanstack/react-query";
import { toCount } from "@/lib/api-types";

/**
 * Счётчик ожидающих голосов для бейджа в шапке.
 * Основной источник — GET /me/pending-votes/count; пока эндпоинта нет
 * на backend (BE-18), fallback — totalCount списка с pageSize=1.
 */
export function usePendingVotesCount(enabled: boolean) {
  return useQuery({
    queryKey: ["me", "pending-votes", "count"],
    enabled,
    refetchInterval: 60_000,
    refetchIntervalInBackground: false,
    refetchOnWindowFocus: true,
    queryFn: async (): Promise<number> => {
      const countResponse = await fetch("/api/users/me/pending-votes/count");
      if (countResponse.ok) {
        const data: unknown = await countResponse.json();
        if (typeof data === "object" && data !== null) {
          const count = (data as { count?: unknown }).count;
          if (typeof count === "number" || typeof count === "string") {
            return toCount(count);
          }
        }
      }

      const listResponse = await fetch(
        "/api/users/me/pending-votes?page=1&pageSize=1",
      );
      if (!listResponse.ok) {
        const error = new Error(
          `Request failed: ${listResponse.status}`,
        ) as Error & { status?: number };
        error.status = listResponse.status;
        throw error;
      }
      const data = (await listResponse.json()) as {
        totalCount?: number | string;
      };
      return toCount(data.totalCount);
    },
  });
}

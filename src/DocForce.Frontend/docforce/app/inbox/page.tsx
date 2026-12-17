import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { InboxPage } from "@/components/inbox/inbox-page";

export const metadata: Metadata = {
  title: "Ждут вашего голоса",
  description: "Открытые предложения из ваших сообществ, ждущие вашего голоса.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function InboxRoute({
  searchParams,
}: {
  searchParams: Promise<{ community?: string | string[] }>;
}) {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  const query = await searchParams;
  const community = Array.isArray(query.community)
    ? query.community[0]
    : query.community;

  return <InboxPage communityId={community} />;
}

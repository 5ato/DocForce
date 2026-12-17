import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { ProposalDetailPage } from "@/components/proposals/proposal-detail-page";

export const metadata: Metadata = {
  title: "Предложение",
  description: "Карточка предложения правки: сравнение версий и голосование.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function ProposalDetailRoute({
  params,
}: {
  params: Promise<{ proposalId: string }>;
}) {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  const { proposalId } = await params;

  return <ProposalDetailPage proposalId={proposalId} />;
}

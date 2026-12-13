import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { AuthorizedHome } from "@/components/home/authorized-home";

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export const metadata: Metadata = {
  title: "Главная",
  description:
    "Предложения, по которым нужен ваш голос, и все ваши предложения в DocForce.",
};

export default async function HomePage({
  searchParams,
}: {
  searchParams: Promise<{ created?: string | string[] }>;
}) {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  const params = await searchParams;
  const createdParam = Array.isArray(params.created)
    ? params.created[0]
    : params.created;

  return <AuthorizedHome created={createdParam === "1"} />;
}

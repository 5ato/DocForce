/** «8 декабря», для другого года — с годом. Даты в API в UTC. */
export function formatDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso.slice(0, 10);

  const now = new Date();
  const sameYear = date.getFullYear() === now.getFullYear();
  return new Intl.DateTimeFormat("ru-RU", {
    day: "numeric",
    month: "long",
    ...(sameYear ? {} : { year: "numeric" }),
  }).format(date);
}

export function isExpired(iso: string): boolean {
  const time = new Date(iso).getTime();
  return !Number.isNaN(time) && time < Date.now();
}

export function isExpiringSoon(iso: string): boolean {
  const time = new Date(iso).getTime();
  if (Number.isNaN(time)) return false;
  const hours = (time - Date.now()) / 3_600_000;
  return hours >= 0 && hours <= 48;
}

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

/** «осталось N дней» с русской плюрализацией; просрочено — «срок вышел». */
export function daysLeftText(iso: string): string {
  const time = new Date(iso).getTime();
  if (Number.isNaN(time)) return iso.slice(0, 10);
  const ms = time - Date.now();
  if (ms <= 0) return "срок вышел";
  const days = Math.ceil(ms / 86_400_000);
  if (days < 1) return "осталось меньше дня";
  if (days === 1) return "остался 1 день";
  const lastDigit = days % 10;
  const lastTwo = days % 100;
  if (lastDigit >= 2 && lastDigit <= 4 && (lastTwo < 12 || lastTwo > 14)) {
    return `осталось ${days} дня`;
  }
  return `осталось ${days} дней`;
}

export function isExpiringSoon(iso: string): boolean {
  const time = new Date(iso).getTime();
  if (Number.isNaN(time)) return false;
  const hours = (time - Date.now()) / 3_600_000;
  return hours >= 0 && hours <= 48;
}

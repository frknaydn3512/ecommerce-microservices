// API'den gelen tarih bazen "Z" olmadan geliyor, UTC kabul edip düzeltiyoruz
export function parseUtc(value: string): Date {
  return new Date(/(Z|[+-]\d{2}:\d{2})$/.test(value) ? value : value + "Z");
}

export function formatDate(value: string): string {
  return parseUtc(value).toLocaleString("tr-TR");
}

export function formatMoney(value: number): string {
  return value.toLocaleString("tr-TR", { style: "currency", currency: "TRY" });
}
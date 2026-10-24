import { useEffect, useState } from "react";
import { Link, Navigate } from "react-router-dom";
import { api, ApiError } from "../api";
import { useAuth } from "../auth";
import { formatDate, formatMoney, parseUtc } from "../format";
import type { Order } from "../types";

const STATUS_LABEL: Record<string, string> = {
  Pending: "Hazırlanıyor",
  Completed: "Tamamlandı",
  Cancelled: "İptal edildi",
};

// Son 1 dakika içinde verilmiş ve hâlâ Pending olan sipariş var mı?
// (Eski, sonuçlanmamış siparişler için sonsuza kadar sorgulamayalım)
function hasFreshPending(orders: Order[]): boolean {
  return orders.some(
    (o) =>
      o.status === "Pending" &&
      Date.now() - parseUtc(o.createdAt).getTime() < 60_000
  );
}

export default function OrdersPage() {
  const { user } = useAuth();
  const loggedIn = !!user;

  const [orders, setOrders] = useState<Order[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!loggedIn) return;

    let cancelled = false;
    let timer: number | undefined;

    async function load() {
      try {
        const data = await api<Order[]>("/api/orders");
        if (cancelled) return;
        setOrders(data);
        setError("");
        if (hasFreshPending(data)) {
          timer = window.setTimeout(load, 2000);
        }
      } catch (err) {
        if (cancelled) return;
        if (err instanceof ApiError && err.status === 401) {
          setError("Oturumun süresi dolmuş, lütfen tekrar giriş yap.");
        } else {
          setError(err instanceof Error ? err.message : "Siparişler alınamadı");
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [loggedIn]);

  if (!loggedIn) return <Navigate to="/login" replace />;
  if (loading) return <p>Yükleniyor...</p>;
  if (error) return <p className="error">{error} <Link to="/login">Giriş</Link></p>;
  if (orders.length === 0) return <p>Henüz siparişin yok.</p>;

  return (
    <>
      <h2>Siparişlerim</h2>
      {orders.map((o) => (
        <div className="card order" key={o.id}>
          <div className="order-head">
            <strong>Sipariş #{o.id}</strong>
            <span className={`badge ${o.status.toLowerCase()}`}>
              {STATUS_LABEL[o.status] ?? o.status}
            </span>
          </div>
          <p className="muted">{formatDate(o.createdAt)}</p>
          <ul>
            {o.items.map((i) => (
              <li key={i.productId}>
                {i.productName} × {i.quantity} — {formatMoney(i.unitPrice * i.quantity)}
              </li>
            ))}
          </ul>
          <p className="price">Toplam: {formatMoney(o.totalAmount)}</p>
          {o.cancelReason && <p className="error">Sebep: {o.cancelReason}</p>}
        </div>
      ))}
    </>
  );
}
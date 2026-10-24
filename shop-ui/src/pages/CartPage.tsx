import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../auth";
import { useCart } from "../cart";
import { formatMoney } from "../format";
import type { Order } from "../types";

export default function CartPage() {
  const { items, total, setQuantity, clear } = useCart();
  const { user } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function checkout() {
    setError("");
    setBusy(true);
    try {
      await api<Order>("/api/orders", {
        method: "POST",
        body: JSON.stringify({
          items: items.map((i) => ({ productId: i.productId, quantity: i.quantity })),
        }),
      });
      clear();
      navigate("/orders");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Sipariş verilemedi");
    } finally {
      setBusy(false);
    }
  }

  if (items.length === 0) {
    return (
      <>
        <h2>Sepet</h2>
        <p>Sepetin boş. <Link to="/">Ürünlere göz at</Link></p>
      </>
    );
  }

  return (
    <>
      <h2>Sepet</h2>
      <div className="card">
        <table>
          <thead>
            <tr>
              <th>Ürün</th>
              <th>Fiyat</th>
              <th>Adet</th>
              <th>Toplam</th>
            </tr>
          </thead>
          <tbody>
            {items.map((i) => (
              <tr key={i.productId}>
                <td>{i.name}</td>
                <td>{formatMoney(i.price)}</td>
                <td>
                  <div className="qty">
                    <button className="secondary" onClick={() => setQuantity(i.productId, i.quantity - 1)}>-</button>
                    <span>{i.quantity}</span>
                    <button className="secondary" onClick={() => setQuantity(i.productId, i.quantity + 1)} disabled={i.quantity >= i.stock}>+</button>
                  </div>
                </td>
                <td>{formatMoney(i.price * i.quantity)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        <p className="price total">Toplam: {formatMoney(total)}</p>
        {error && <p className="error">{error}</p>}
        {user ? (
          <button onClick={checkout} disabled={busy}>
            {busy ? "Gönderiliyor..." : "Siparişi tamamla"}
          </button>
        ) : (
          <p>Sipariş vermek için <Link to="/login">giriş yapmalısın</Link>.</p>
        )}
      </div>
    </>
  );
}
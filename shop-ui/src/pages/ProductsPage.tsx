import { useEffect, useState } from "react";
import { api } from "../api";
import { useCart } from "../cart";
import { formatMoney } from "../format";
import type { Product } from "../types";

export default function ProductsPage() {
  const [products, setProducts] = useState<Product[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const { items, add } = useCart();

  useEffect(() => {
    api<Product[]>("/api/products")
      .then(setProducts)
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <p>Yükleniyor...</p>;
  if (error) return <p className="error">Ürünler alınamadı: {error}</p>;
  if (products.length === 0) return <p>Henüz ürün yok.</p>;

  return (
    <>
      <h2>Ürünler</h2>
      <div className="grid">
        {products.map((p) => {
          const inCart = items.find((i) => i.productId === p.id)?.quantity ?? 0;
          return (
            <div className="card" key={p.id}>
              <h3>{p.name}</h3>
              <p className="muted">{p.categoryName}</p>
              {p.description && <p>{p.description}</p>}
              <p className="price">{formatMoney(p.price)}</p>
              <p className={p.stock > 0 ? "muted" : "error"}>
                {p.stock > 0 ? `Stok: ${p.stock}` : "Tükendi"}
              </p>
              <button onClick={() => add(p)} disabled={p.stock === 0 || inCart >= p.stock}>
                {inCart > 0 ? `Sepette: ${inCart}` : "Sepete ekle"}
              </button>
            </div>
          );
        })}
      </div>
    </>
  );
}
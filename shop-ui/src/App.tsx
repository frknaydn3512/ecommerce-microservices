import { Link, Route, Routes } from "react-router-dom";
import { useAuth } from "./auth";
import { useCart } from "./cart";
import CartPage from "./pages/CartPage";
import LoginPage from "./pages/LoginPage";
import OrdersPage from "./pages/OrdersPage";
import ProductsPage from "./pages/ProductsPage";

export default function App() {
  const { user, logout } = useAuth();
  const { count } = useCart();

  return (
    <>
      <header className="header">
        <Link to="/" className="brand">Mini Shop</Link>
        <nav>
          <Link to="/cart">Sepet ({count})</Link>
          {user ? (
            <>
              <Link to="/orders">Siparişlerim</Link>
              <span className="muted">{user.email}</span>
              <button className="secondary" onClick={logout}>Çıkış</button>
            </>
          ) : (
            <Link to="/login">Giriş</Link>
          )}
        </nav>
      </header>
      <main className="container">
        <Routes>
          <Route path="/" element={<ProductsPage />} />
          <Route path="/cart" element={<CartPage />} />
          <Route path="/orders" element={<OrdersPage />} />
          <Route path="/login" element={<LoginPage />} />
        </Routes>
      </main>
    </>
  );
}
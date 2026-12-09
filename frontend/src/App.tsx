import {
  Link,
  Navigate,
  Route,
  Routes,
} from 'react-router-dom';

import BookingsListPage from './pages/BookingsListPage';
import CreateBookingPage from './pages/CreateBookingPage';
import BookingDetailPage from './pages/BookingDetailPage';

export default function App() {
  return (
      <>
        <header className="app-header">
          <div className="header-content">
            <Link to="/bookings" className="brand">
              Bookings
            </Link>

            <nav aria-label="Navegación principal">
              <Link to="/bookings">
                Reservas
              </Link>
            </nav>
          </div>
        </header>

        <main className="app-container">
          <Routes>
            <Route
                path="/"
                element={<Navigate to="/bookings" replace />}
            />

            <Route
                path="/bookings"
                element={<BookingsListPage />}
            />

            <Route
                path="/bookings/new"
                element={<CreateBookingPage />}
            />

            <Route
                path="/bookings/:id"
                element={<BookingDetailPage />}
            />

            <Route
                path="*"
                element={<Navigate to="/bookings" replace />}
            />
          </Routes>
        </main>
      </>
  );
}
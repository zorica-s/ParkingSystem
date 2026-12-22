import { BrowserRouter, Link, Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider, useAuth } from './AuthContext'
import HomePage from './pages/HomePage'
import LoginPage from './pages/LoginPage'
import MyParkingPage from './pages/MyParkingPage'
import OrderPage from './pages/OrderPage'
import PaymentResultPage from './pages/PaymentResultPage'
import RegisterPage from './pages/RegisterPage'
import SettingsPage from './pages/SettingsPage'
import StartParkingPage from './pages/StartParkingPage'
import VehiclesPage from './pages/VehiclesPage'
import ZonesPage from './pages/ZonesPage'

// Pages that need login send the user to /login if nobody is logged in.
function RequireLogin({ children }) {
  const { user } = useAuth()
  return user ? children : <Navigate to="/login" />
}

function Header() {
  const { user, logout } = useAuth()
  return (
    <header>
      <span>
        <span className="logo">Parking</span>
        {user && (
          <nav>
            <Link to="/">Home</Link>
            <Link to="/start">Start parking</Link>
            <Link to="/parking">My parking</Link>
            <Link to="/zones">Zones</Link>
            <Link to="/vehicles">My vehicles</Link>
            <Link to="/settings">Settings</Link>
          </nav>
        )}
      </span>
      {user && (
        <span>
          {user.fullName} <button className="link" onClick={logout}>Logout</button>
        </span>
      )}
    </header>
  )
}

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Header />
        <main>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/" element={<RequireLogin><HomePage /></RequireLogin>} />
            <Route path="/start" element={<RequireLogin><StartParkingPage /></RequireLogin>} />
            <Route path="/orders/:id" element={<RequireLogin><OrderPage /></RequireLogin>} />
            <Route path="/parking" element={<RequireLogin><MyParkingPage /></RequireLogin>} />
            <Route path="/payment/success" element={<RequireLogin><PaymentResultPage result="success" /></RequireLogin>} />
            <Route path="/payment/failed" element={<RequireLogin><PaymentResultPage result="failed" /></RequireLogin>} />
            <Route path="/payment/error" element={<RequireLogin><PaymentResultPage result="error" /></RequireLogin>} />
            <Route path="/settings" element={<RequireLogin><SettingsPage /></RequireLogin>} />
            <Route path="/zones" element={<RequireLogin><ZonesPage /></RequireLogin>} />
            <Route path="/vehicles" element={<RequireLogin><VehiclesPage /></RequireLogin>} />
            <Route path="*" element={<Navigate to="/" />} />
          </Routes>
        </main>
      </BrowserRouter>
    </AuthProvider>
  )
}

import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider, useAuth } from './AuthContext'
import HomePage from './pages/HomePage'
import LoginPage from './pages/LoginPage'
import RegisterPage from './pages/RegisterPage'

// Pages that need login send the user to /login if nobody is logged in.
function RequireLogin({ children }) {
  const { user } = useAuth()
  return user ? children : <Navigate to="/login" />
}

function Header() {
  const { user, logout } = useAuth()
  return (
    <header>
      <span className="logo">Parking</span>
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
            <Route path="*" element={<Navigate to="/" />} />
          </Routes>
        </main>
      </BrowserRouter>
    </AuthProvider>
  )
}

import { createContext, useContext, useState } from 'react'
import { apiRequest } from './api'

// Keeps the logged-in user (email, name and token) for the whole app.
// The user is also saved in localStorage, so a page refresh doesn't log you out.

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    const saved = localStorage.getItem('user')
    return saved ? JSON.parse(saved) : null
  })

  function saveUser(data) {
    localStorage.setItem('user', JSON.stringify(data))
    setUser(data)
  }

  async function login(email, password) {
    saveUser(await apiRequest('/auth/login', 'POST', { email, password }))
  }

  async function register(email, password, fullName) {
    saveUser(await apiRequest('/auth/register', 'POST', { email, password, fullName }))
  }

  function logout() {
    localStorage.removeItem('user')
    setUser(null)
  }

  return (
    <AuthContext.Provider value={{ user, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  return useContext(AuthContext)
}

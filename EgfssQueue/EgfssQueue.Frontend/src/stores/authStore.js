import { defineStore } from 'pinia'
import { ref, computed } from 'vue'

export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem('token') || '')
  const user = ref(JSON.parse(localStorage.getItem('user') || 'null'))

  const isLoggedIn = computed(() => !!token.value)
  const isAdmin = computed(() => user.value?.role === 'Admin')

  const setAuth = (t, u) => {
    token.value = t
    user.value = u
    localStorage.setItem('token', t)
    localStorage.setItem('user', JSON.stringify(u))
  }

  const logout = () => {
    token.value = ''
    user.value = null
    localStorage.removeItem('token')
    localStorage.removeItem('user')
  }

  const login = async (email, password) => {
    const res = await fetch('/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password })
    })
    if (!res.ok) {
      const err = await res.json()
      throw new Error(err.message || 'Ошибка авторизации')
    }
    const data = await res.json()
    setAuth(data.token, data.user)
    return data.user
  }

  const register = async (fullName, email, phone, password, verificationCode) => {
    const res = await fetch('/api/auth/register', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ fullName, email, phone, password, verificationCode })
    })
    if (!res.ok) {
      const err = await res.json()
      throw new Error(err.message || 'Ошибка регистрации')
    }
    const data = await res.json()
    setAuth(data.token, data.user)
    return data.user
  }

  const updateProfile = async (fullName, phone, password) => {
    const res = await fetch('/api/auth/profile', {
      method: 'PUT',
      headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token.value}`
      },
      body: JSON.stringify({ fullName, phone, password })
    })
    if (!res.ok) {
      const err = await res.json()
      throw new Error(err.message || 'Ошибка обновления профиля')
    }
    const data = await res.json()
    setAuth(data.token, data.user)
    return data.user
  }

  return { token, user, isLoggedIn, isAdmin, login, register, logout, setAuth, updateProfile }
})

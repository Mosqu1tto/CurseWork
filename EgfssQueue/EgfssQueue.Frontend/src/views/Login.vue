<template>
  <div class="auth-container">
    <div class="auth-card">
      <h2>Вход в систему</h2>
      <p class="auth-subtitle">Введите Email и пароль для входа в личный кабинет</p>

      <div v-if="errorMsg" class="error-msg">{{ errorMsg }}</div>

      <form @submit.prevent="handleLogin">
        <div class="form-group">
          <label>Email <span class="req">*</span></label>
          <input type="email" v-model="email" required class="input-control" placeholder="ivanov@mail.ru" />
        </div>
        <div class="form-group">
          <label>Пароль <span class="req">*</span></label>
          <input type="password" v-model="password" required class="input-control" placeholder="Ваш пароль" />
        </div>
        <button type="submit" class="btn-primary full-width" :disabled="loading">
          {{ loading ? 'Входим...' : 'Войти' }}
        </button>
      </form>

      <p class="auth-footer">
        Нет аккаунта? <router-link to="/register">Зарегистрироваться</router-link>
      </p>
    </div>
  </div>
</template>

<script setup>
import { ref } from 'vue'
import { useAuthStore } from '../stores/authStore'
import { useRouter } from 'vue-router'

const authStore = useAuthStore()
const router = useRouter()
const email = ref('')
const password = ref('')
const loading = ref(false)
const errorMsg = ref('')

const handleLogin = async () => {
  loading.value = true
  errorMsg.value = ''
  try {
    const user = await authStore.login(email.value, password.value)
    router.push(user.role === 'Admin' ? '/admin' : '/cabinet')
  } catch (e) {
    errorMsg.value = e.message
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.auth-container { display: flex; justify-content: center; width: 100%; }
.auth-card { max-width: 450px; width: 100%; background: white; padding: 40px; border-radius: 12px; box-shadow: 0 10px 25px rgba(0,0,0,0.05); }
.auth-card h2 { text-align: center; color: var(--dark-blue); margin-bottom: 5px; font-family: var(--font-serif); }
.auth-subtitle { text-align: center; color: var(--text-gray); margin-bottom: 25px; font-size: 14px; }

.form-group { margin-bottom: 18px; }
.form-group label { display: block; margin-bottom: 6px; font-weight: 600; color: var(--text-dark); font-size: 13px; }
.req { color: var(--red-accent); }

.input-control { width: 100%; padding: 12px 15px; border: 1px solid var(--border-color); border-radius: 3px; font-size: 14px; font-family: var(--font-sans); box-sizing: border-box; }
.input-control:focus { outline: none; border-color: var(--dark-blue); box-shadow: 0 0 0 2px rgba(0,75,141,0.1); }

.full-width { width: 100%; }
.auth-footer { text-align: center; margin-top: 20px; font-size: 13px; color: var(--text-gray); }
.auth-footer a { color: var(--link-blue); font-weight: 600; text-decoration: none; }
.auth-footer a:hover { color: var(--red-accent); text-decoration: underline; }

.error-msg { background: #fdecea; color: #721c24; padding: 10px 14px; border-radius: 3px; border: 1px solid #f5c6cb; margin-bottom: 15px; font-size: 13px; text-align: center; }
</style>

<template>
  <div class="auth-container">
    <div class="auth-card">
      <h2>Регистрация</h2>
      <p class="auth-subtitle">Создайте аккаунт для записи на приём и доступа к личному кабинету</p>

      <div v-if="errorMsg" class="error-msg">{{ errorMsg }}</div>
      <div v-if="successMsg" class="success-msg">{{ successMsg }}</div>

      <!-- ШАГ 1: Ввод данных -->
      <form v-if="step === 1" @submit.prevent="sendVerificationCode">
        <div class="form-group">
          <label>ФИО полностью <span class="req">*</span></label>
          <input type="text" v-model="fullName" required class="input-control" placeholder="Иванов Иван Иванович" />
        </div>
        <div class="form-group">
          <label>Email <span class="req">*</span></label>
          <input type="email" v-model="email" required class="input-control" placeholder="ivanov@mail.ru" />
        </div>
        <div class="form-group">
          <label>Телефон <span class="req">*</span></label>
          <input type="tel" v-model="phone" required class="input-control" placeholder="(777) 12-345" />
        </div>
        <div class="form-group">
          <label>Пароль <span class="req">*</span></label>
          <input type="text" v-model="password" required class="input-control" placeholder="Введите пароль" />
          
          <div class="pwd-progress-container" v-if="password.length > 0">
            <div class="pwd-progress-bar" :style="{ width: pwdProgress + '%', backgroundColor: pwdProgressColor }"></div>
          </div>
          
          <ul class="pwd-rules" v-if="password.length > 0">
            <li :class="{ 'rule-valid': ruleLength, 'rule-invalid': !ruleLength }">
              <span class="rule-icon">{{ ruleLength ? '✓' : '✗' }}</span> Минимум 6 символов
            </li>
            <li :class="{ 'rule-valid': ruleDigit, 'rule-invalid': !ruleDigit }">
              <span class="rule-icon">{{ ruleDigit ? '✓' : '✗' }}</span> Хотя бы одна цифра
            </li>
            <li :class="{ 'rule-valid': ruleNoRepeat, 'rule-invalid': !ruleNoRepeat }">
              <span class="rule-icon">{{ ruleNoRepeat ? '✓' : '✗' }}</span> Без 3 одинаковых символов подряд
            </li>
          </ul>
        </div>
        <button type="submit" class="btn-primary full-width" :disabled="loading">
          {{ loading ? 'Отправляем код...' : 'Продолжить' }}
        </button>
      </form>

      <!-- ШАГ 2: Подтверждение кода -->
      <form v-else-if="step === 2" @submit.prevent="handleRegister">
        <div class="notice-block" style="margin-bottom: 20px;">
          На почту <strong>{{ email }}</strong> отправлен 4-значный код подтверждения. Пожалуйста, введите его ниже.
        </div>
        
        <div class="form-group">
          <label style="text-align: center;">Код из письма <span class="req">*</span></label>
          <input type="text" v-model.trim="verificationCode" required maxlength="4" class="input-control text-center code-input" placeholder="0000" />
        </div>
        
        <button type="submit" class="btn-red full-width" :disabled="loading || verificationCode.length !== 4">
          {{ loading ? 'Проверка...' : 'Завершить регистрацию' }}
        </button>
        
        <div style="margin-top: 15px; text-align: center;">
          <a href="#" @click.prevent="step = 1" class="back-link">← Назад к вводу данных</a>
        </div>
      </form>

      <p class="auth-footer" v-if="step === 1">
        Уже есть аккаунт? <router-link to="/login">Войти</router-link>
      </p>
    </div>
  </div>
</template>

<script setup>
import { ref, watch, computed } from 'vue'
import { useAuthStore } from '../stores/authStore'
import { useRouter } from 'vue-router'

const authStore = useAuthStore()
const router = useRouter()

const step = ref(1)
const fullName = ref('')
const email = ref('')
const phone = ref('')
const password = ref('')
const verificationCode = ref('')

const loading = ref(false)
const errorMsg = ref('')
const successMsg = ref('')

const ruleLength = computed(() => password.value.length >= 6)
const ruleDigit = computed(() => /[0-9]/.test(password.value))
const ruleNoRepeat = computed(() => password.value.length > 0 && !/(.)\1{2,}/.test(password.value))

const pwdScore = computed(() => {
  if (password.value.length === 0) return 0
  let score = 0
  if (ruleLength.value) score += 33.33
  if (ruleDigit.value) score += 33.33
  if (ruleNoRepeat.value) score += 33.34
  return score
})

const pwdProgress = computed(() => pwdScore.value)
const pwdProgressColor = computed(() => {
  if (pwdScore.value < 50) return '#d32f2f'
  if (pwdScore.value < 100) return '#f57c00'
  return '#388e3c'
})

watch(phone, (newVal) => {
  let val = newVal.replace(/\D/g, '')
  if (val.length > 8) val = val.substring(0, 8)
  
  let formatted = ''
  if (val.length > 0) {
    formatted = '(' + val.substring(0, 3)
    if (val.length > 3) {
      formatted += ') ' + val.substring(3, 5)
    }
    if (val.length > 5) {
      formatted += '-' + val.substring(5, 8)
    }
  }
  if (phone.value !== formatted) {
    phone.value = formatted
  }
})

const sendVerificationCode = async () => {
  errorMsg.value = ''
  successMsg.value = ''

  const fioRegex = /^[А-Яа-яЁёA-Za-z]{2,}(?:[-'\s][А-Яа-яЁёA-Za-z]{2,})+$/
  if (!fioRegex.test(fullName.value.trim())) {
    errorMsg.value = 'Пожалуйста, введите корректные Фамилию и Имя (минимум два слова, только буквы)'
    return
  }

  if (phone.value.replace(/\D/g, '').length !== 8) {
    errorMsg.value = 'Пожалуйста, введите корректный номер телефона (8 цифр)'
    return
  }

  if (!ruleLength.value || !ruleDigit.value || !ruleNoRepeat.value) {
    errorMsg.value = 'Пожалуйста, убедитесь, что пароль соответствует всем требованиям безопасности'
    return
  }

  loading.value = true
  
  try {
    const res = await fetch('/api/auth/send-code', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email: email.value })
    })
    
    if (!res.ok) {
      const err = await res.json()
      throw new Error(err.message || 'Ошибка отправки кода')
    }
    
    step.value = 2
    successMsg.value = 'Код успешно отправлен!'
    setTimeout(() => successMsg.value = '', 5000)
  } catch (e) {
    errorMsg.value = e.message
  } finally {
    loading.value = false
  }
}

const handleRegister = async () => {
  loading.value = true
  errorMsg.value = ''
  try {
    await authStore.register(fullName.value, email.value, phone.value, password.value, verificationCode.value)
    router.push('/cabinet')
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

.text-center { text-align: center; }
.code-input { font-size: 24px; letter-spacing: 12px; font-weight: bold; color: var(--red-accent); border: 2px dashed var(--dark-blue); background: #f9f9f9; padding: 15px; border-radius: 6px; }
.code-input:focus { border-style: solid; }

.full-width { width: 100%; }
.auth-footer { text-align: center; margin-top: 20px; font-size: 13px; color: var(--text-gray); }
.auth-footer a { color: var(--link-blue); font-weight: 600; }
.auth-footer a:hover { color: var(--red-accent); text-decoration: underline; }

.error-msg { background: #fdecea; color: #721c24; padding: 10px 14px; border-radius: 3px; border: 1px solid #f5c6cb; margin-bottom: 15px; font-size: 13px; text-align: center; }
.success-msg { background: #e8f5e9; color: #2e7d32; padding: 10px 14px; border-radius: 3px; border: 1px solid #c8e6c9; margin-bottom: 15px; font-size: 13px; text-align: center; }

.notice-block { background: #fff8e1; border: 1px solid #ffe082; border-left: 4px solid #f9a825; padding: 11px 14px; font-size: 13px; color: #5d4037; border-radius: 3px; text-align: center; line-height: 1.5; }
.back-link { font-size: 13px; color: var(--text-gray); text-decoration: none; }
.back-link:hover { color: var(--red-accent); }

.pwd-progress-container { height: 4px; background: #e0e0e0; border-radius: 2px; margin-top: 8px; overflow: hidden; }
.pwd-progress-bar { height: 100%; transition: width 0.3s ease, background-color 0.3s ease; }
.pwd-rules { list-style: none; padding: 0; margin: 8px 0 0 0; font-size: 12px; }
.pwd-rules li { margin-bottom: 4px; display: flex; align-items: center; gap: 6px; }
.rule-icon { font-weight: bold; width: 12px; text-align: center; }
.rule-invalid { color: #d32f2f; }
.rule-valid { color: #388e3c; }
</style>

<template>
  <div class="cabinet-container">
   
    <div class="profile-card">
      <div v-if="errorMsg" class="error-msg">{{ errorMsg }}</div>
      <div v-if="successMsg" class="success-msg">{{ successMsg }}</div>

      <form @submit.prevent="handleUpdateProfile">
        <!-- ФИО -->
        <div class="form-group">
          <label>ФИО полностью <span class="req">*</span></label>
          <input type="text" v-model="fullName" required class="input-control" placeholder="Иванов Иван Иванович" />
        </div>
        
        <!-- Email (Disabled) -->
        <div class="form-group">
          <label>Email (только для чтения)</label>
          <input type="email" :value="email" disabled class="input-control disabled-input" title="Email нельзя изменить из соображений безопасности" />
        </div>
        
        <!-- Телефон -->
        <div class="form-group">
          <label>Телефон <span class="req">*</span></label>
          <input type="tel" v-model="phone" required class="input-control" placeholder="(777) 12-345" />
        </div>
                       
        <!-- Пароль (опционально) -->
        <div class="form-group">
          <label>Новый пароль</label>
          <input type="text" v-model="password" class="input-control" placeholder="Введите новый пароль" />
          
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
          {{ loading ? 'Сохранение...' : 'Сохранить изменения' }}
        </button>
      </form>
    </div>
  </div>
</template>

<script setup>
import { ref, watch, computed, onMounted } from 'vue'
import { useAuthStore } from '../stores/authStore'

const authStore = useAuthStore()

const fullName = ref('')
const email = ref('')
const phone = ref('')
const password = ref('')

const loading = ref(false)
const errorMsg = ref('')
const successMsg = ref('')

onMounted(() => {
  if (authStore.user) {
    fullName.value = authStore.user.fullName || ''
    email.value = authStore.user.email || ''
    phone.value = authStore.user.phoneNumber || ''
  }
})

// Validation rules for password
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

// Auto-format phone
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

const handleUpdateProfile = async () => {
  errorMsg.value = ''
  successMsg.value = ''

  // FIO validation
  const fioRegex = /^[А-Яа-яЁёA-Za-z]{2,}(?:[-'\s][А-Яа-яЁёA-Za-z]{2,})+$/
  if (!fioRegex.test(fullName.value.trim())) {
    errorMsg.value = 'Пожалуйста, введите корректные Фамилию и Имя (минимум два слова, только буквы)'
    return
  }

  // Phone validation
  if (phone.value.replace(/\D/g, '').length !== 8) {
    errorMsg.value = 'Пожалуйста, введите корректный номер телефона (8 цифр)'
    return
  }

  // Password validation if not empty
  if (password.value.length > 0) {
    if (!ruleLength.value || !ruleDigit.value || !ruleNoRepeat.value) {
      errorMsg.value = 'Пожалуйста, убедитесь, что новый пароль соответствует всем требованиям безопасности'
      return
    }
  }

  loading.value = true
  
  try {
    await authStore.updateProfile(fullName.value.trim(), phone.value, password.value)
    successMsg.value = 'Профиль успешно обновлен!'
    password.value = '' // Clear password field after update
    setTimeout(() => { successMsg.value = '' }, 5000)
  } catch (e) {
    errorMsg.value = e.message
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.cabinet-container {
  max-width: 800px;
  margin: 0 auto;
  width: 100%;
}
.cabinet-header {
  margin-bottom: 25px;
  border-bottom: 2px solid var(--border-color);
  padding-bottom: 15px;
}
.cabinet-header h2 {
  color: var(--dark-blue);
  font-family: var(--font-serif);
  font-size: 26px;
  margin-bottom: 5px;
}
.cabinet-header p {
  color: var(--text-gray);
  font-size: 14px;
}

.profile-card {
  background: var(--white);
  padding: 30px;
  border-radius: 8px;
  box-shadow: 0 4px 15px rgba(0,0,0,0.05);
  max-width: 500px;
  margin: 0 auto;
}

.form-group { margin-bottom: 18px; }
.form-group label { display: block; margin-bottom: 6px; font-weight: 600; color: var(--text-dark); font-size: 13px; }
.req { color: var(--red-accent); }
.note { font-weight: normal; color: #888; font-size: 11px; margin-left: 5px; }

.input-control { width: 100%; padding: 12px 15px; border: 1px solid var(--border-color); border-radius: 3px; font-size: 14px; font-family: var(--font-sans); box-sizing: border-box; }
.input-control:focus { outline: none; border-color: var(--dark-blue); box-shadow: 0 0 0 2px rgba(0,75,141,0.1); }
.disabled-input { background-color: #f5f5f5; color: #888; cursor: not-allowed; }

.full-width { width: 100%; }

.error-msg { background: #fdecea; color: #721c24; padding: 10px 14px; border-radius: 3px; border: 1px solid #f5c6cb; margin-bottom: 15px; font-size: 13px; text-align: center; }
.success-msg { background: #e8f5e9; color: #2e7d32; padding: 10px 14px; border-radius: 3px; border: 1px solid #c8e6c9; margin-bottom: 15px; font-size: 13px; text-align: center; }

.divider { border: 0; height: 1px; background: #eee; margin: 25px 0; }

.pwd-progress-container { height: 4px; background: #e0e0e0; border-radius: 2px; margin-top: 8px; overflow: hidden; }
.pwd-progress-bar { height: 100%; transition: width 0.3s ease, background-color 0.3s ease; }
.pwd-rules { list-style: none; padding: 0; margin: 8px 0 0 0; font-size: 12px; }
.pwd-rules li { margin-bottom: 4px; display: flex; align-items: center; gap: 6px; }
.rule-icon { font-weight: bold; width: 12px; text-align: center; }
.rule-invalid { color: #d32f2f; }
.rule-valid { color: #388e3c; }
</style>

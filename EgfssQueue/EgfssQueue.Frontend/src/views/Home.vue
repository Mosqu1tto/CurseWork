<template>
  <div>

    <!-- ═══════ ТАЛОН ═══════ -->
    <div class="card" v-if="ticket">
      <h2>Вы успешно записаны!</h2>
      <div class="ticket-block">
        <div class="ticket-number">{{ ticket.ticketNumber }}</div>
        <table class="info-table">
          <tr><td class="label">Дата:</td><td>{{ formatDate(ticket.date) }}</td></tr>
          <tr>
            <td class="label">Время:</td>
            <td><strong>{{ ticket.time }}</strong> (назначено системой)
              <span v-if="ticket.isShortened" class="badge-short">★ Сокращённый день</span>
            </td>
          </tr>
          <tr><td class="label">Услуга:</td><td>{{ selectedService.name }}</td></tr>
          <tr><td class="label">Филиал:</td><td>{{ selectedBranch.name }}, {{ selectedBranch.address }}</td></tr>
        </table>
      </div>
      <div class="docs-warning">
        <strong>📋 Не забудьте взять с собой:</strong>
        <ul><li v-for="doc in getDocsList(selectedService.requiredDocuments)" :key="doc">{{ doc }}</li></ul>
      </div>
      <button class="btn-primary mt-20" @click="resetFlow">Новая запись</button>
    </div>

    <!-- ═══════ ШАГ 1: Филиал ═══════ -->
    <div class="card" v-else-if="step === 1">
      <h2>Запись на приём</h2>
      <p class="subtitle">Выберите территориальное управление ЕГФСС в вашем городе</p>
      <div v-if="queueStore.isLoading" class="loading"><div class="spinner"></div> Загрузка...</div>
      <div v-else-if="queueStore.error" class="error-msg">{{ queueStore.error }}</div>
      <div class="table-responsive" v-else>
        <table class="branch-table">
          <thead><tr><th>Город</th><th>Адрес</th><th>Телефон</th><th>Режим работы</th><th></th></tr></thead>
        <tbody>
          <tr v-for="branch in queueStore.branches" :key="branch.id">
            <td class="branch-name-cell">{{ branch.name }}</td>
            <td>{{ branch.address }}</td>
            <td>{{ branch.contactPhone }}</td>
            <td>{{ branch.workingHours }}</td>
            <td><button class="btn-primary btn-sm" @click="selectBranch(branch)">Выбрать</button></td>
          </tr>
        </tbody>
        </table>
      </div>
    </div>

    <!-- ═══════ ШАГ 2: Услуга ═══════ -->
    <div class="card" v-else-if="step === 2">
      <h2>Выберите услугу</h2>
      <p class="subtitle">Территориальное управление: <strong>{{ selectedBranch.name }}</strong></p>
      <div v-if="queueStore.isLoading" class="loading"><div class="spinner"></div> Загрузка...</div>
      <div v-else v-for="cat in queueStore.categories" :key="cat.id" class="category-block">
        <h3>{{ cat.name }}</h3>
        <p class="cat-desc">{{ cat.description }}</p>
        <ul class="service-list">
          <li v-for="svc in cat.services" :key="svc.id">
            <a href="#" @click.prevent="selectService(svc)">{{ svc.name }}</a>
          </li>
        </ul>
      </div>
    </div>

    <!-- ═══════ ШАГ 3: Оформление ═══════ -->
    <div class="card" v-else-if="step === 3">
      <h2>Оформление записи</h2>
      <p class="subtitle">{{ selectedService.name }}</p>

      <form @submit.prevent="submitBooking">

        <!-- ── Кастомный календарь ── -->
        <label class="cal-label">Дата визита <span class="req">*</span></label>

        <div class="cal-widget">
          <!-- Шапка -->
          <div class="cal-header">
            <button type="button" class="cal-nav" @click="prevMonth" :disabled="isFirstAllowedMonth">&#8249;</button>
            <span class="cal-title">{{ calMonthName }} {{ calYear }}</span>
            <button type="button" class="cal-nav" @click="nextMonth">&#8250;</button>
          </div>

          <!-- Загрузка -->
          <div v-if="calLoading" class="cal-loading"><div class="spinner"></div></div>

          <template v-else>
            <!-- Названия дней -->
            <div class="cal-grid">
              <div class="cal-day-name" v-for="n in dayNames" :key="n">{{ n }}</div>

              <!-- Отступ -->
              <div v-for="i in calStartOffset" :key="'e'+i" class="cal-cell cal-empty"></div>

              <!-- Дни -->
              <div
                v-for="d in daysInCalMonth"
                :key="d"
                class="cal-cell"
                :class="getDayClass(d)"
                :title="getDayTitle(d)"
                @click="selectCalDay(d)"
              >
                <span class="cal-num">{{ d }}</span>
                <span v-if="getDayStatus(d)?.isShortened && !getDayStatus(d)?.isHoliday" class="cal-star">★</span>
              </div>
            </div>
          </template>
        </div>

        <!-- ФИО -->
        <div class="form-group" style="margin-top:18px">
          <label>ФИО полностью <span class="req">*</span></label>
          <input type="text" v-model="formData.fullName" required class="input-control" placeholder="Иванов Иван Иванович" />
        </div>

        <div class="form-row">
          <div class="form-group" style="flex:1">
            <label>Телефон <span class="req">*</span></label>
            <input type="tel" v-model="formData.phone" required class="input-control" placeholder="(777) 12-345" />
          </div>
          <div class="form-group" style="flex:1">
            <label>Email (для получения талона)</label>
            <input type="email" v-model="formData.email" class="input-control" placeholder="ivanov@mail.ru" />
          </div>
        </div>

        <!-- Документы -->
        <div class="docs-section">
          <div class="notice-block">
            Перед визитом убедитесь, что у вас есть все перечисленные документы.
          </div>
          <ul class="docs-checklist">
            <li v-for="(doc, i) in getDocsList(selectedService.requiredDocuments)" :key="i">{{ doc }}</li>
          </ul>
        </div>

        <div v-if="bookingError" class="error-msg">{{ bookingError }}</div>

        <div class="form-actions">
          <a href="#" class="back-link" @click.prevent="step = 2">← Назад к услугам</a>
          <button type="submit" class="btn-red"
            :disabled="isSubmitting || !selectedDate || !formData.fullName || !formData.phone">
            {{ isSubmitting ? 'Оформляем...' : 'Подтвердить запись' }}
          </button>
        </div>
      </form>
    </div>

  </div>
</template>

<script setup>
import { ref, onMounted, computed, reactive, watch } from 'vue'
import { useQueueStore } from '../stores/queueStore'
import { useAuthStore } from '../stores/authStore'

const emit = defineEmits(['city-selected', 'city-reset'])
const queueStore = useQueueStore()
const authStore = useAuthStore()

const savedState = JSON.parse(localStorage.getItem('bookingState') || 'null')

const step            = ref(savedState?.step || 1)
const selectedBranch  = ref(savedState?.branch  || null)
const selectedService = ref(savedState?.service || null)
const selectedDate    = ref(savedState?.date    || '')
const ticket          = ref(null)
const isSubmitting    = ref(false)
const bookingError    = ref('')

const formData = reactive({
  fullName: savedState?.formData?.fullName || authStore.user?.fullName || '',
  phone:    savedState?.formData?.phone    || authStore.user?.phoneNumber || '',
  email:    savedState?.formData?.email    || authStore.user?.email || ''
})

watch(() => formData.phone, (newVal) => {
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
  if (formData.phone !== formatted) {
    formData.phone = formatted
  }
})

// ── Календарь ───────────────────────────────────────────────────────────
const tomorrow = new Date(); tomorrow.setDate(tomorrow.getDate() + 1)

// Инициализируем месяц: если есть сохранённая дата — её месяц, иначе завтра
const initYear  = savedState?.date ? parseInt(savedState.date.slice(0,4))  : tomorrow.getFullYear()
const initMonth = savedState?.date ? parseInt(savedState.date.slice(5,7))  : tomorrow.getMonth() + 1

const calYear   = ref(initYear)
const calMonth  = ref(initMonth)
const monthStatus = ref([])
const calLoading  = ref(false)

const dayNames = ['Пн','Вт','Ср','Чт','Пт','Сб','Вс']

const calMonthName = computed(() => {
  const names = ['Январь','Февраль','Март','Апрель','Май','Июнь',
                 'Июль','Август','Сентябрь','Октябрь','Ноябрь','Декабрь']
  return names[calMonth.value - 1]
})

const daysInCalMonth = computed(() => new Date(calYear.value, calMonth.value, 0).getDate())

// Смещение первого дня (Пн=0)
const calStartOffset = computed(() => {
  const dow = new Date(calYear.value, calMonth.value - 1, 1).getDay()
  return (dow + 6) % 7
})

const dayStatusMap = computed(() => {
  const m = {}
  monthStatus.value.forEach(d => { m[d.day] = d })
  return m
})

const getDayStatus = (d) => dayStatusMap.value[d]

const isDateInPast = (d) => {
  const t = new Date(); t.setHours(0,0,0,0)
  return new Date(calYear.value, calMonth.value - 1, d) <= t
}

const isFirstAllowedMonth = computed(() => {
  return calYear.value === tomorrow.getFullYear() && calMonth.value === tomorrow.getMonth() + 1
})

const fillPct = (d) => {
  const s = getDayStatus(d)
  if (!s || s.totalSlots === 0) return 0
  return Math.round((s.bookedSlots / s.totalSlots) * 100)
}

const getDayClass = (d) => {
  const dateStr = `${calYear.value}-${String(calMonth.value).padStart(2,'0')}-${String(d).padStart(2,'0')}`
  if (selectedDate.value === dateStr)  return 'cal-selected'
  if (isDateInPast(d))                return 'cal-past'
  const s = getDayStatus(d)
  if (!s) return ''
  if (s.isHoliday)   return 'cal-holiday'
  if (s.isFull)      return 'cal-full'
  if (s.isShortened) return 'cal-shortened'
  return 'cal-available'
}

const getDayTitle = (d) => {
  if (isDateInPast(d)) return 'Прошедшая дата'
  const s = getDayStatus(d)
  if (!s) return ''
  if (s.isHoliday)  return 'Нерабочий день'
  if (s.isFull)     return 'Мест нет'
  const free = s.totalSlots - s.bookedSlots
  return `Свободно мест: ${free}${s.isShortened ? ' · Сокращённый день' : ''}`
}

const selectCalDay = (d) => {
  if (isDateInPast(d)) return
  const s = getDayStatus(d)
  if (!s || s.isHoliday || s.isFull) return
  selectedDate.value = `${calYear.value}-${String(calMonth.value).padStart(2,'0')}-${String(d).padStart(2,'0')}`
  saveState()
}

const selectedDayStatus = computed(() => {
  if (!selectedDate.value) return null
  const d = new Date(selectedDate.value + 'T00:00:00')
  if (d.getFullYear() !== calYear.value || d.getMonth() + 1 !== calMonth.value) return null
  return dayStatusMap.value[d.getDate()]
})

const fetchMonthStatus = async () => {
  if (!selectedBranch.value) return
  calLoading.value = true
  try {
    const res = await fetch(
      `/api/appointments/month-status?branchId=${selectedBranch.value.id}&year=${calYear.value}&month=${calMonth.value}`
    )
    if (res.ok) monthStatus.value = await res.json()
  } catch { monthStatus.value = [] }
  finally { calLoading.value = false }
}

const prevMonth = () => {
  if (isFirstAllowedMonth.value) return
  if (calMonth.value === 1) { calMonth.value = 12; calYear.value-- } else calMonth.value--
  fetchMonthStatus()
}
const nextMonth = () => {
  if (calMonth.value === 12) { calMonth.value = 1; calYear.value++ } else calMonth.value++
  fetchMonthStatus()
}

watch(step, (v) => { if (v === 3) fetchMonthStatus() })

// ── Общее ────────────────────────────────────────────────────────────────
const saveState = () => {
  localStorage.setItem('bookingState', JSON.stringify({
    step: step.value, branch: selectedBranch.value, service: selectedService.value,
    date: selectedDate.value, formData: { fullName: formData.fullName, phone: formData.phone, email: formData.email }
  }))
}

onMounted(async () => {
  await queueStore.fetchBranches()
  if (selectedBranch.value) {
    emit('city-selected', selectedBranch.value.name)
    if (!queueStore.categories.length) await queueStore.fetchCategories()
    if (step.value === 3) fetchMonthStatus()
  }
})

const selectBranch = async (branch) => {
  selectedBranch.value = branch; step.value = 2
  emit('city-selected', branch.name); saveState()
  if (!queueStore.categories.length) await queueStore.fetchCategories()
}

const selectService = (svc) => {
  selectedService.value = svc; step.value = 3; selectedDate.value = ''; saveState()
}

const getDocsList = (docs) => docs ? docs.split(';').map(d => d.trim()).filter(Boolean) : []
const formatDate  = (d)    => d ? new Date(d + 'T00:00:00').toLocaleDateString('ru-RU', { day: 'numeric', month: 'long', year: 'numeric' }) : ''

const submitBooking = async () => {
  bookingError.value = ''
  if (formData.phone.replace(/\D/g, '').length !== 8) {
    bookingError.value = 'Пожалуйста, введите корректный номер телефона (8 цифр)'
    return
  }

  isSubmitting.value = true
  try {
    const res = await fetch('/api/appointments', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ branchId: selectedBranch.value.id, serviceId: selectedService.value.id,
        date: selectedDate.value, fullName: formData.fullName, phone: formData.phone, email: formData.email })
    })
    if (!res.ok) { 
      if (res.status === 429) {
        bookingError.value = 'Слишком много попыток. Пожалуйста, подождите минуту и попробуйте снова.'
        return
      }
      try {
        const errData = await res.json()
        bookingError.value = errData.message || 'Ошибка при записи'
      } catch {
        bookingError.value = 'Ошибка при записи'
      }
      return 
    }
    ticket.value = await res.json()
    localStorage.removeItem('bookingState')
  } catch { bookingError.value = 'Ошибка сети. Попробуйте ещё раз.' }
  finally { isSubmitting.value = false }
}

const resetFlow = () => {
  step.value = 1; selectedBranch.value = null; selectedService.value = null
  selectedDate.value = ''; ticket.value = null; bookingError.value = ''
  formData.fullName = ''; formData.phone = ''; formData.email = ''
  emit('city-reset'); localStorage.removeItem('bookingState')
}
</script>

<style scoped>
/* ── Таблица филиалов ── */
.branch-table { width: 100%; border-collapse: collapse; margin-top: 15px; }
.branch-table th { background: var(--dark-blue); color: white; padding: 10px 12px; text-align: left; font-size: 13px; font-weight: 600; }
.branch-table td { padding: 10px 12px; border-bottom: 1px solid #eee; font-size: 14px; }
.branch-table tbody tr:hover { background: #f9f9f9; }
.branch-name-cell { font-weight: 700; color: var(--red-accent); }
.btn-sm { padding: 6px 12px; font-size: 13px; }

/* Responsive tables */
.table-responsive { width: 100%; overflow-x: auto; -webkit-overflow-scrolling: touch; }

/* ── Услуги ── */
.category-block { margin-bottom: 20px; }
.cat-desc { font-size: 13px; color: var(--text-gray); margin-bottom: 8px; }
.service-list { list-style: none; padding: 0; }
.service-list li { padding: 8px 0; border-bottom: 1px dotted #ddd; }
.service-list li:last-child { border-bottom: none; }
.service-list a { font-size: 14px; font-weight: 500; }
.service-list a:hover { color: var(--red-accent); }

/* ── Форма ── */
.form-row { display: flex; gap: 15px; flex-wrap: wrap; }
.cal-label { display: block; font-size: 14px; font-weight: 600; color: #333; margin-bottom: 8px; }

/* ══════════════════════════════════════════
   КАСТОМНЫЙ КАЛЕНДАРЬ
══════════════════════════════════════════ */
.cal-widget {
  background: #fff;
  border: 1px solid #dde3ec;
  border-radius: 0;
  padding: 20px 22px 14px;
  width: 100%;
  box-shadow: 0 4px 16px rgba(0,0,0,0.07);
  user-select: none;
}

/* Шапка */
.cal-header {
  display: flex; align-items: center; justify-content: space-between;
  margin-bottom: 16px;
}
.cal-title {
  font-size: 17px; font-weight: 700;
  color: var(--dark-blue, #1a3a6b);
  letter-spacing: 0.3px;
  text-transform: capitalize;
}
.cal-nav {
  width: 34px; height: 34px;
  border: 1px solid #d0d7e4; border-radius: 0;
  background: #f7f9fc; cursor: pointer;
  font-size: 22px; line-height: 1;
  color: var(--dark-blue, #1a3a6b);
  display: flex; align-items: center; justify-content: center;
  transition: background 0.15s, border-color 0.15s;
}
.cal-nav:hover:not(:disabled) { background: #e8edf5; border-color: #b0bad0; }
.cal-nav:disabled { opacity: 0.3; cursor: not-allowed; }

/* Сетка */
.cal-grid {
  display: grid;
  grid-template-columns: repeat(7, 1fr);
  gap: 5px;
}

/* Названия дней */
.cal-day-name {
  text-align: center; font-size: 12px; font-weight: 700;
  color: #8899b0; padding: 4px 0 8px; letter-spacing: 0.5px;
}

/* Ячейка дня */
.cal-cell {
  position: relative;
  padding: 14px 0;
  display: flex; flex-direction: column;
  align-items: center; justify-content: center;
  border-radius: 0;
  border: 2px solid transparent;
  cursor: pointer;
  transition: all 0.15s ease;
  overflow: hidden;
}
.cal-empty { cursor: default; }

/* Номер дня */
.cal-num {
  font-size: 14px; font-weight: 600; line-height: 1; z-index: 1;
}

/* Звёздочка сокращённого дня */
.cal-star {
  position: absolute; top: 3px; right: 5px;
  font-size: 9px; color: #e65100; z-index: 1;
}

/* Полоска заполненности (внизу ячейки) - удалена */

/* ── Состояния дней ── */
.cal-available {
  background: transparent; color: #333;
}
.cal-available:hover {
  background: #f0f0f0; border-color: #dcdcdc;
}
.cal-shortened {
  background: #fff8ed; color: #bf5600;
}
.cal-shortened:hover {
  background: #fdefd8; border-color: #ffa040;
}

.cal-holiday {
  background: #f5f5f5; color: #bbbec7; cursor: not-allowed;
}
.cal-full {
  background: #ffebee; color: #d32f2f; cursor: not-allowed;
}
.cal-full .cal-num { opacity: 1; }

.cal-past {
  background: transparent; color: #ccc; cursor: not-allowed;
}

.cal-selected {
  background: var(--dark-blue, #1a3a6b) !important;
  color: #fff !important;
  border-color: var(--dark-blue, #1a3a6b) !important;
  box-shadow: 0 3px 10px rgba(26,58,107,0.30);
}
.cal-selected .cal-star { color: #ffd580; }
.cal-selected .cal-bar  { background: rgba(255,255,255,0.5); }

/* Загрузка */
.cal-loading {
  display: flex; justify-content: center; align-items: center;
  height: 180px;
}

/* ── Документы ── */
.docs-section { margin-top: 22px; padding-top: 18px; border-top: 1px solid var(--border-color); }
.notice-block {
  background: #fff8e1; border: 1px solid #ffe082; border-left: 4px solid #f9a825;
  padding: 11px 14px; margin-bottom: 12px; font-size: 13px; color: #5d4037; border-radius: 3px;
}
.docs-checklist { list-style: none; padding: 0; margin: 0; counter-reset: dc; }
.docs-checklist li { counter-increment: dc; padding: 8px 0 8px 10px; border-bottom: 1px solid #eee; font-size: 14px; }
.docs-checklist li:last-child { border-bottom: none; }
.docs-checklist li::before { content: counter(dc) ". "; font-weight: 700; color: var(--red-accent); }

/* ── Талон ── */
.ticket-block { text-align: center; background: var(--bg-gray); padding: 20px; border: 2px dashed #bbb; border-radius: 5px; margin: 15px 0; }
.ticket-number { font-size: 36px; font-weight: 800; color: var(--red-accent); letter-spacing: 3px; margin-bottom: 15px; }
.info-table { border-collapse: collapse; margin: 10px auto; text-align: left; }
.info-table td { padding: 5px 10px 5px 0; font-size: 14px; }
.info-table .label { font-weight: 700; color: var(--text-gray); white-space: nowrap; }
.docs-warning { background: #fff3cd; border: 1px solid #ffeeba; padding: 14px; border-radius: 3px; margin: 14px 0; color: #856404; font-size: 14px; }
.docs-warning ul { margin: 8px 0 0 20px; }
.docs-warning li { margin-bottom: 3px; }

/* ── Навигация формы ── */
.form-actions { display: flex; justify-content: space-between; align-items: center; margin-top: 22px; }
.back-link { font-size: 14px; color: var(--text-gray); }
.back-link:hover { color: var(--red-accent); }

@media (max-width: 768px) {
  .cal-widget { padding: 15px 10px; }
  .cal-grid { gap: 2px; }
  .cal-cell { padding: 10px 0; }
  .cal-num { font-size: 13px; }
  .form-row { flex-direction: column; gap: 10px; }
  .ticket-number { font-size: 28px; }
  .info-table td { display: block; padding: 2px 0; }
  .info-table .label { padding-top: 8px; }
}
</style>

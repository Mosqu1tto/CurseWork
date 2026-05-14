<template>
  <div class="cabinet-container">
    <div class="card">
      <h2>Мои записи</h2>
      <p class="subtitle" v-if="authStore.user">{{ authStore.user.fullName }} — {{ authStore.user.email }}</p>

      <div v-if="loading" class="loading"><div class="spinner"></div> Загрузка...</div>

      <div v-else-if="appointments.length === 0" class="empty-state">
        <p>У вас пока нет записей.</p>
        <router-link to="/" class="btn-primary">Записаться на приём</router-link>
      </div>

      <div v-else class="appointments-list">
        <div
          v-for="apt in appointments"
          :key="apt.id"
          class="appointment-card"
          :class="'status-' + apt.status.toLowerCase()">

          <div class="apt-header">
            <span class="apt-ticket">{{ apt.ticketNumber }}</span>
            <span class="apt-status" :class="'badge-' + apt.status.toLowerCase()">
              {{ statusLabel(apt.status) }}
            </span>
          </div>

          <div class="apt-body">
            <p><span>Услуга:</span> {{ apt.serviceName }}</p>
            <p><span>Филиал:</span> {{ apt.branchName }}</p>
            <p><span>Адрес:</span> {{ apt.branchAddress }}</p>
            <p><span>Дата:</span> {{ formatDate(apt.date) }}</p>
            <p><span>Время:</span> {{ apt.time }}</p>
          </div>

          <div class="apt-actions">
            <a :href="'/api/appointments/' + apt.id + '/pdf'" target="_blank" class="btn-small btn-pdf">📄 Скачать PDF</a>
            <button
              v-if="apt.status === 'Pending'"
              class="btn-small btn-cancel"
              @click="cancelAppointment(apt.id)">
              ✕ Отменить
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useAuthStore } from '../stores/authStore'
import { useRouter } from 'vue-router'

const authStore = useAuthStore()
const router = useRouter()
const appointments = ref([])
const loading = ref(true)

onMounted(async () => {
  if (!authStore.isLoggedIn) {
    router.push('/login')
    return
  }
  await loadAppointments()
})

const loadAppointments = async () => {
  loading.value = true
  try {
    const res = await fetch(`/api/appointments/my?email=${authStore.user.email}`)
    if (res.ok) appointments.value = await res.json()
  } finally {
    loading.value = false
  }
}

const cancelAppointment = async (id) => {
  if (!confirm('Вы уверены, что хотите отменить запись?')) return
  await fetch(`/api/appointments/${id}/cancel`, { method: 'PUT' })
  await loadAppointments()
}

const formatDate = (d) => new Date(d).toLocaleDateString('ru-RU', { day: 'numeric', month: 'long', year: 'numeric' })
const statusLabel = (s) => ({ Pending: 'Ожидает', Completed: 'Обслужен', Cancelled: 'Отменён' }[s] || s)
</script>

<style scoped>
.cabinet-container { display: flex; justify-content: center; width: 100%; }
.card { max-width: 800px; width: 100%; background: white; padding: 40px; border-radius: 12px; box-shadow: 0 10px 25px rgba(0,0,0,0.05); }
.card h2 { text-align: center; color: var(--primary-color); }
.subtitle { text-align: center; color: #777; margin-bottom: 25px; }
.appointments-list { display: flex; flex-direction: column; gap: 15px; }

.appointment-card {
  border: 1px solid #e0e0e0;
  border-radius: 10px;
  overflow: hidden;
  transition: box-shadow 0.2s;
}
.appointment-card:hover { box-shadow: 0 4px 12px rgba(0,0,0,0.06); }

.apt-header {
  display: flex; justify-content: space-between; align-items: center;
  padding: 12px 18px; background: #f8f9fa;
}
.apt-ticket { font-size: 18px; font-weight: 800; color: var(--primary-color); letter-spacing: 1px; }

.apt-status { padding: 4px 12px; border-radius: 20px; font-size: 12px; font-weight: 600; }
.badge-pending { background: #fff3cd; color: #856404; }
.badge-completed { background: #d4edda; color: #155724; }
.badge-cancelled { background: #f8d7da; color: #721c24; }

.apt-body { padding: 15px 18px; }
.apt-body p { margin-bottom: 5px; font-size: 14px; }
.apt-body span { font-weight: 600; color: #555; display: inline-block; min-width: 80px; }

.apt-actions { display: flex; gap: 10px; padding: 12px 18px; border-top: 1px solid #f0f0f0; }

.btn-small {
  padding: 7px 14px; border-radius: 6px; font-size: 13px; font-weight: 600;
  cursor: pointer; text-decoration: none; border: none; font-family: inherit;
}
.btn-pdf { background: var(--secondary-color); color: white; }
.btn-pdf:hover { background: var(--primary-color); }
.btn-cancel { background: white; color: #d32f2f; border: 1px solid #d32f2f !important; }
.btn-cancel:hover { background: #fdecea; }

.empty-state { text-align: center; padding: 40px 0; color: #777; }
.empty-state p { margin-bottom: 20px; font-size: 16px; }

.loading { display: flex; align-items: center; gap: 10px; justify-content: center; color: var(--secondary-color); padding: 40px 0; }
.spinner { width: 20px; height: 20px; border: 3px solid #cce4f7; border-top-color: var(--secondary-color); border-radius: 50%; animation: spin 0.8s linear infinite; }
@keyframes spin { to { transform: rotate(360deg); } }

@media (max-width: 768px) {
  .card { padding: 20px 15px; border-radius: 0; box-shadow: none; margin: 0 -10px; }
  .apt-header { padding: 10px 15px; }
  .apt-body { padding: 12px 15px; }
  .apt-actions { padding: 10px 15px; flex-direction: column; gap: 8px; }
  .btn-small { width: 100%; text-align: center; }
}
</style>

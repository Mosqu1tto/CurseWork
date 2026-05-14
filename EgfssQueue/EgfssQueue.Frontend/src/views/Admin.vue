<template>
  <div>
    <!-- Статистика -->
    <div class="card">
      <h2>Панель администратора</h2>

      <div v-if="loading" class="loading"><div class="spinner"></div> Загрузка статистики...</div>

      <template v-else-if="stats">
        <!-- Карточки показателей -->
        <div class="stats-row">
          <div class="stat-card">
            <div class="stat-val">{{ stats.today.total }}</div>
            <div class="stat-lbl">Записей сегодня</div>
          </div>
          <div class="stat-card stat-green">
            <div class="stat-val">{{ stats.today.completed }}</div>
            <div class="stat-lbl">Обслужено</div>
          </div>
          <div class="stat-card stat-yellow">
            <div class="stat-val">{{ stats.today.pending }}</div>
            <div class="stat-lbl">Ожидают</div>
          </div>
          <div class="stat-card stat-red-card">
            <div class="stat-val">{{ stats.today.cancelled }}</div>
            <div class="stat-lbl">Отменено</div>
          </div>
        </div>

        <div class="period-stats">
          За неделю: <strong>{{ stats.week }}</strong> &nbsp;|&nbsp;
          За месяц: <strong>{{ stats.month }}</strong> &nbsp;|&nbsp;
          За всё время: <strong>{{ stats.total }}</strong>
        </div>

        <div class="admin-two-col">
          <!-- Статистика по филиалам -->
          <div>
            <h3>Статистика по филиалам</h3>
            <table class="adm-table" v-if="stats.branchStats.length > 0">
              <thead>
                <tr><th>Филиал</th><th>Всего</th><th>Ожидает</th><th>Обслужено</th></tr>
              </thead>
              <tbody>
                <tr v-for="b in stats.branchStats" :key="b.branchId">
                  <td class="branch-name-cell">{{ b.branchName }}</td>
                  <td>{{ b.total }}</td>
                  <td>{{ b.pending }}</td>
                  <td>{{ b.completed }}</td>
                </tr>
              </tbody>
            </table>
            <p v-else class="empty-text">Нет данных</p>
          </div>

          <!-- Популярные услуги -->
          <div>
            <h3>Популярные услуги</h3>
            <table class="adm-table" v-if="stats.serviceStats.length > 0">
              <thead>
                <tr><th>Услуга</th><th>Записей</th></tr>
              </thead>
              <tbody>
                <tr v-for="s in stats.serviceStats" :key="s.serviceName">
                  <td>{{ s.serviceName }}</td>
                  <td>{{ s.total }}</td>
                </tr>
              </tbody>
            </table>
            <p v-else class="empty-text">Нет данных</p>
          </div>
        </div>
      </template>
    </div>

    <!-- Управление очередью -->
    <div class="card">
      <h2>Управление очередью</h2>

      <div class="filter-row">
        <div class="form-group" style="flex:1;margin-bottom:0">
          <label>Филиал:</label>
          <select v-model="filterBranch" @change="loadAppointments" class="input-control">
            <option value="">Все филиалы</option>
            <option v-for="b in branches" :key="b.id" :value="b.id">{{ b.name }}</option>
          </select>
        </div>
        <div class="form-group" style="flex:1;margin-bottom:0">
          <label>Дата:</label>
          <input type="date" v-model="filterDate" @change="loadAppointments" class="input-control" />
        </div>
        <div class="form-group" style="flex:1;margin-bottom:0">
          <label>Статус:</label>
          <select v-model="filterStatus" @change="loadAppointments" class="input-control">
            <option value="">Все</option>
            <option value="Pending">Ожидает</option>
            <option value="Completed">Обслужен</option>
            <option value="Cancelled">Отменён</option>
          </select>
        </div>
      </div>

      <div v-if="appointmentsLoading" class="loading"><div class="spinner"></div></div>
      <p v-else-if="appointments.length === 0" class="empty-text">Нет записей по выбранным фильтрам</p>

      <table class="adm-table queue-table" v-else>
        <thead>
          <tr>
            <th>Талон</th>
            <th>Время</th>
            <th>ФИО</th>
            <th>Телефон</th>
            <th>Услуга</th>
            <th>Филиал</th>
            <th>Статус</th>
            <th>Действия</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="apt in appointments" :key="apt.id">
            <td class="ticket-cell">{{ apt.ticketNumber }}</td>
            <td class="time-cell">{{ apt.time }}</td>
            <td>{{ apt.userName }}</td>
            <td>{{ apt.userPhone }}</td>
            <td class="service-cell">{{ apt.serviceName }}</td>
            <td>{{ apt.branchName }}</td>
            <td>
              <span class="status-badge" :class="'st-' + apt.status.toLowerCase()">
                {{ statusLabel(apt.status) }}
              </span>
            </td>
            <td class="actions-cell">
              <template v-if="apt.status === 'Pending'">
                <button class="act-btn act-done" @click="updateStatus(apt.id, 'Completed')" title="Обслужен">✓</button>
                <button class="act-btn act-cancel" @click="updateStatus(apt.id, 'Cancelled')" title="Не явился">✕</button>
              </template>
              <span v-else class="done-mark">—</span>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'

const stats = ref(null)
const appointments = ref([])
const branches = ref([])
const loading = ref(true)
const appointmentsLoading = ref(false)
const filterBranch = ref('')
const filterDate = ref(new Date().toISOString().split('T')[0])
const filterStatus = ref('')

onMounted(async () => {
  await Promise.all([loadStats(), loadBranches(), loadAppointments()])
  loading.value = false
})

const loadStats = async () => {
  const res = await fetch('/api/admin/stats')
  if (res.ok) stats.value = await res.json()
}

const loadBranches = async () => {
  const res = await fetch('/api/branches')
  if (res.ok) branches.value = await res.json()
}

const loadAppointments = async () => {
  appointmentsLoading.value = true
  const params = new URLSearchParams()
  if (filterBranch.value) params.append('branchId', filterBranch.value)
  if (filterDate.value) params.append('date', filterDate.value)
  if (filterStatus.value) params.append('status', filterStatus.value)
  const res = await fetch(`/api/admin/appointments?${params}`)
  if (res.ok) appointments.value = await res.json()
  appointmentsLoading.value = false
}

const updateStatus = async (id, status) => {
  await fetch(`/api/admin/appointments/${id}/status`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ status })
  })
  await Promise.all([loadStats(), loadAppointments()])
}

const statusLabel = (s) => ({ Pending: 'Ожидает', Completed: 'Обслужен', Cancelled: 'Отменён' }[s] || s)
</script>

<style scoped>
/* ══ Карточки статистики ══ */
.stats-row {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 12px;
  margin-bottom: 15px;
}
.stat-card {
  border: 1px solid var(--border-color);
  border-top: 4px solid var(--dark-blue);
  padding: 18px 10px;
  text-align: center;
  background: var(--white);
  border-radius: 3px;
}
.stat-card.stat-green { border-top-color: #2e7d32; }
.stat-card.stat-yellow { border-top-color: #f9a825; }
.stat-card.stat-red-card { border-top-color: var(--red-accent); }

.stat-val {
  font-size: 36px;
  font-weight: 800;
  font-family: var(--font-serif);
  color: var(--text-dark);
  line-height: 1;
}
.stat-lbl {
  font-size: 12px;
  color: var(--text-gray);
  margin-top: 6px;
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

.period-stats {
  text-align: center;
  color: var(--text-gray);
  font-size: 14px;
  padding: 12px 0;
  border-top: 1px solid var(--border-color);
  border-bottom: 1px solid var(--border-color);
  margin-bottom: 5px;
}

/* ══ Two Column Layout ══ */
.admin-two-col {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 25px;
  margin-top: 5px;
}

/* ══ Таблица (стиль ef-pmr) ══ */
.adm-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 13px;
  margin-top: 8px;
}
.adm-table th {
  background: var(--dark-blue);
  color: white;
  padding: 9px 10px;
  text-align: left;
  font-weight: 600;
  font-size: 12px;
  text-transform: uppercase;
  letter-spacing: 0.3px;
}
.adm-table td {
  padding: 9px 10px;
  border-bottom: 1px solid #eee;
  vertical-align: middle;
}
.adm-table tbody tr:hover { background: #f9f9f9; }
.branch-name-cell { font-weight: 700; color: var(--red-accent); }

/* ══ Очередь — таблица ══ */
.queue-table { margin-top: 15px; }
.ticket-cell { font-weight: 800; color: var(--red-accent); letter-spacing: 0.5px; font-size: 14px; }
.time-cell { font-weight: 700; color: var(--dark-blue); font-size: 14px; }
.service-cell { max-width: 200px; font-size: 12px; color: var(--text-gray); }

/* Status badges */
.status-badge {
  display: inline-block;
  padding: 3px 10px;
  border-radius: 3px;
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.3px;
}
.st-pending { background: #fff3cd; color: #856404; border: 1px solid #ffeeba; }
.st-completed { background: #d4edda; color: #155724; border: 1px solid #c3e6cb; }
.st-cancelled { background: #f8d7da; color: #721c24; border: 1px solid #f5c6cb; }

/* Action buttons */
.actions-cell { white-space: nowrap; }
.act-btn {
  width: 28px; height: 28px;
  border: none; border-radius: 3px;
  cursor: pointer; font-size: 14px;
  margin-right: 4px;
  display: inline-flex;
  align-items: center; justify-content: center;
}
.act-done { background: #2e7d32; color: white; }
.act-done:hover { background: #1b5e20; }
.act-cancel { background: var(--red-accent); color: white; }
.act-cancel:hover { background: #8a1015; }
.done-mark { color: #ccc; }

/* ══ Фильтры ══ */
.filter-row {
  display: flex;
  gap: 15px;
  margin-bottom: 15px;
  flex-wrap: wrap;
}

.empty-text { text-align: center; padding: 25px; color: var(--text-gray); font-size: 14px; }

@media (max-width: 900px) {
  .stats-row { grid-template-columns: repeat(2, 1fr); }
  .admin-two-col { grid-template-columns: 1fr; }
  .filter-row { flex-direction: column; }
  .queue-table { font-size: 12px; }
}
</style>

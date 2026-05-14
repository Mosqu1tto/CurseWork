<template>
  <div class="app-container">

    <!-- Основная шапка с логотипом -->
    <header class="header-main">
      <div class="header-main-inner">
        <router-link to="/" class="logo-block">
          <img src="/logo_blue.png" alt="ЕГФСС" class="logo-img" />
          <div class="logo-text">
            <h1>Единый Государственный Фонд<br>Социального Страхования</h1>
            <p>Приднестровской Молдавской Республики</p>
          </div>
        </router-link>
      </div>
    </header>

    <!-- Навигация -->
    <nav class="header-nav">
      <div class="header-nav-inner">
        <a href="#" class="nav-link" :class="{ 'router-link-active': $route.path === '/' }" @click.prevent="goToBooking">
          <svg class="nav-icon" viewBox="0 0 24 24"><path d="M19,4H18V2H16V4H8V2H6V4H5C3.89,4 3.01,4.9 3.01,6L3,20C3,21.1 3.89,22 5,22H19C20.1,22 21,21.1 21,20V6C21,4.9 20.1,4 19,4M19,20H5V10H19V20M19,8H5V6H19V8M9,14H7V12H9V14M13,14H11V12H13V14M17,14H15V12H17V14M9,18H7V16H9V18M13,18H11V16H13V18M17,18H15V16H17V18Z"/></svg>
          <span class="nav-text">Запись</span>
        </a>
        <template v-if="authStore.isLoggedIn">
          <router-link to="/cabinet" class="nav-link">
            <svg class="nav-icon" viewBox="0 0 24 24"><path d="M14,10H2V12H14V10M14,6H2V8H14V6M2,16H10V14H2V16M21.5,11.5L23,13L16,20L11.5,15.5L13,14L16,17L21.5,11.5Z"/></svg>
            <span class="nav-text">Записи</span>
          </router-link>
          <router-link to="/profile" class="nav-link">
            <svg class="nav-icon" viewBox="0 0 24 24"><path d="M12,4A4,4 0 0,1 16,8A4,4 0 0,1 12,12A4,4 0 0,1 8,8A4,4 0 0,1 12,4M12,14C16.42,14 20,15.79 20,18V20H4V18C4,15.79 7.58,14 12,14Z"/></svg>
            <span class="nav-text">Профиль</span>
          </router-link>
          <router-link v-if="authStore.isAdmin" to="/admin" class="nav-link nav-admin desktop-only">Админка</router-link>
        </template>
        <template v-else>
          <router-link to="/login" class="nav-link mobile-only">
            <svg class="nav-icon" viewBox="0 0 24 24"><path d="M10,17V14H3V10H10V7L15,12L10,17M10,2H19A2,2 0 0,1 21,4V20A2,2 0 0,1 19,22H10A2,2 0 0,1 8,20V18H10V20H19V4H10V6H8V4A2,2 0 0,1 10,2Z"/></svg>
            <span class="nav-text">Войти</span>
          </router-link>
        </template>
        
        <div class="nav-right desktop-only">
          <div class="city-selector" v-if="selectedCity">
            <span class="city-name">{{ selectedCity }}</span>
            <button class="city-change" @click="changeCity">(изменить)</button>
          </div>

          <template v-if="authStore.isLoggedIn">
            <span class="nav-user">{{ authStore.user?.fullName }}</span>
            <button class="nav-link nav-btn" @click="handleLogout">Выйти</button>
          </template>
          <template v-else>
            <router-link to="/login" class="nav-link">Войти</router-link>
            <router-link to="/register" class="nav-link">Регистрация</router-link>
          </template>
        </div>
      </div>
    </nav>

    <!-- Город на мобильных -->
    <div class="mobile-city-bar mobile-only" v-if="selectedCity">
      <span class="city-name">{{ selectedCity }}</span>
      <button class="city-change" @click="changeCity">(изменить)</button>
    </div>

    <!-- Контент -->
    <main class="main-content">
      <router-view :key="cityKey" @city-selected="onCitySelected" @city-reset="onCityReset" @go-to-services="goToServices"></router-view>
    </main>

    <!-- Футер -->
    <footer class="footer">
      <p>© 2026 Единый государственный фонд социального страхования ПМР — Электронная очередь</p>
    </footer>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useAuthStore } from './stores/authStore'
import { useRouter } from 'vue-router'

const authStore = useAuthStore()
const router = useRouter()
const cityKey = ref(0)

// Restore city from saved booking state
const savedBooking = JSON.parse(localStorage.getItem('bookingState') || 'null')
const selectedCity = ref(savedBooking?.branch?.name || '')

const handleLogout = () => {
  authStore.logout()
  router.push('/')
}

const onCitySelected = (cityName) => {
  selectedCity.value = cityName
}

const onCityReset = () => {
  selectedCity.value = ''
}

// «Запись на приём» — всегда показывает услуги (шаг 2)
const goToBooking = () => {
  if (router.currentRoute.value.path !== '/') {
    router.push('/')
  }
  // cityKey не меняется → Home.vue сохраняет выбранный город и покажет step 2
}

// Кнопка «(изменить)» — сбрасывает город, показывает шаг 1
const changeCity = () => {
  selectedCity.value = ''
  localStorage.removeItem('bookingState')
  cityKey.value++
  router.push('/')
}

const goToServices = () => {
  // nothing needed — handled by Home.vue internally
}
</script>

<style scoped>
/* ── Шапка ── */
.header-main {
  background: var(--white);
  border-bottom: 1px solid var(--border-color);
  padding: 12px 0;
}
.header-main-inner {
  max-width: 1100px;
  margin: 0 auto;
  padding: 0 20px;
  display: flex;
  align-items: center;
}

.logo-block {
  display: flex;
  align-items: center;
  gap: 15px;
  text-decoration: none;
  color: inherit;
}
.logo-block:hover { text-decoration: none; }
.logo-img {
  height: 65px;
  width: auto;
}
.logo-text h1 {
  font-family: var(--font-serif);
  color: var(--red-accent);
  font-size: 20px;
  font-weight: 700;
  line-height: 1.25;
}
.logo-text p {
  color: var(--text-gray);
  font-size: 13px;
  margin-top: 2px;
}

/* ── Навигация ── */
.header-nav {
  background: var(--bg-nav);
  border-bottom: 2px solid var(--border-color);
}
.header-nav-inner {
  max-width: 1100px;
  margin: 0 auto;
  padding: 0 20px;
  display: flex;
  align-items: center;
}
.nav-link {
  padding: 10px 16px;
  color: var(--text-dark);
  font-size: 14px;
  font-weight: 600;
  text-decoration: none;
  transition: all 0.2s;
  border-bottom: 3px solid transparent;
  display: flex;
  align-items: center;
  gap: 8px;
}
.nav-icon {
  width: 20px;
  height: 20px;
  fill: currentColor;
  display: none; /* Hidden on desktop by default */
}
.nav-link:hover, .nav-link.router-link-active {
  color: var(--red-accent);
  background: rgba(0,0,0,0.03);
  border-bottom-color: var(--red-accent);
  text-decoration: none;
}
.nav-btn {
  background: none;
  border: none;
  cursor: pointer;
  font-family: inherit;
}
.nav-admin {
  color: var(--dark-blue);
}
.nav-right {
  margin-left: auto;
  display: flex;
  align-items: center;
  gap: 4px;
}
.nav-user {
  padding: 10px 8px;
  font-size: 13px;
  color: var(--text-gray);
  font-weight: 500;
}

/* ── Город в навбаре ── */
.city-selector {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 6px 14px;
  background: var(--white);
  border: 1px solid var(--border-color);
  border-radius: 3px;
  margin-right: 10px;
  font-size: 13px;
}
.city-name { font-weight: 700; color: var(--red-accent); }
.city-change {
  background: none;
  border: none;
  color: var(--link-blue);
  cursor: pointer;
  font-size: 12px;
  font-family: inherit;
  padding: 0;
}
.city-change:hover { color: var(--red-accent); text-decoration: underline; }

.mobile-only { display: none !important; }

@media (max-width: 768px) {
  .desktop-only { display: none !important; }
  .mobile-only { display: flex !important; }
  
  .mobile-city-bar {
    background: #fff;
    padding: 10px 15px;
    border-bottom: 1px solid var(--border-color);
    display: flex;
    justify-content: center;
    gap: 8px;
    font-size: 14px;
  }
}
</style>

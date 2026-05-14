import { createRouter, createWebHistory } from 'vue-router'
import Home from '../views/Home.vue'
import Login from '../views/Login.vue'
import Register from '../views/Register.vue'
import Cabinet from '../views/Cabinet.vue'
import Admin from '../views/Admin.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', name: 'home', component: Home },
    { path: '/login', name: 'login', component: Login },
    { path: '/register', name: 'register', component: Register },
    { path: '/cabinet', name: 'cabinet', component: Cabinet },
    { path: '/profile', name: 'profile', component: () => import('../views/Profile.vue') },
    { path: '/admin', name: 'admin', component: Admin }
  ]
})

export default router

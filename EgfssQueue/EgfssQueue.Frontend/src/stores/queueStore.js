import { defineStore } from 'pinia'
import { ref } from 'vue'

export const useQueueStore = defineStore('queue', () => {
  const branches = ref([])
  const categories = ref([])
  const isLoading = ref(false)
  const error = ref(null)

  const fetchBranches = async () => {
    isLoading.value = true
    try {
      const response = await fetch('/api/branches')
      if (!response.ok) throw new Error('Ошибка при загрузке филиалов')
      branches.value = await response.json()
    } catch (err) {
      error.value = err.message
    } finally {
      isLoading.value = false
    }
  }

  const fetchCategories = async () => {
    isLoading.value = true
    try {
      const response = await fetch('/api/categories')
      if (!response.ok) throw new Error('Ошибка при загрузке категорий')
      categories.value = await response.json()
    } catch (err) {
      error.value = err.message
    } finally {
      isLoading.value = false
    }
  }

  const fetchSlots = async (branchId, date) => {
    isLoading.value = true
    try {
      const response = await fetch(`/api/appointments/slots?branchId=${branchId}&date=${date}`)
      if (!response.ok) throw new Error('Ошибка при загрузке времени')
      return await response.json()
    } catch (err) {
      error.value = err.message
      return []
    } finally {
      isLoading.value = false
    }
  }

  const bookAppointment = async (bookingData) => {
    isLoading.value = true
    try {
      const response = await fetch('/api/appointments', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(bookingData)
      })
      if (!response.ok) throw new Error('Ошибка при записи на прием')
      return await response.json() // Возвращает талон
    } catch (err) {
      error.value = err.message
      return null
    } finally {
      isLoading.value = false
    }
  }

  return { branches, categories, isLoading, error, fetchBranches, fetchCategories, fetchSlots, bookAppointment }
})

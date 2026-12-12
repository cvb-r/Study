import axios from 'axios'

// Адрес API (ASP.NET Core Web API). Если API запущен на другом порту - поменяйте здесь.
const api = axios.create({
  baseURL: 'http://localhost:5000/api'
})

// Превращаем ответ с ошибкой в понятный текст:
// либо { message: "..." }, либо ValidationProblemDetails { errors: {...} }.
api.interceptors.response.use(
  (response) => response,
  (error) => {
    const data = error.response?.data
    let message = 'Ошибка запроса. Убедитесь, что API запущен на http://localhost:5000.'

    if (data) {
      if (typeof data.message === 'string') {
        message = data.message
      } else if (data.errors) {
        message = Object.values(data.errors).flat().join(' ')
      } else if (typeof data === 'string') {
        message = data
      }
    }

    error.friendlyMessage = message
    return Promise.reject(error)
  }
)

export default api

<template>
  <div class="wrap">
    <h1>Учет рабочего времени</h1>
    <p class="hint">API: <code>http://localhost:5000</code> &middot; Swagger: <code>http://localhost:5000/swagger</code></p>
    <div v-if="error" class="err">{{ error }}</div>

    <!-- ================= ПРОЕКТЫ ================= -->
    <section>
      <h2>1. Проекты</h2>
      <form class="form" @submit.prevent="saveProject">
        <label>Название <input v-model.trim="projForm.name" type="text" maxlength="200" required /></label>
        <label>Код <input v-model.trim="projForm.code" type="text" maxlength="50" required /></label>
        <label class="chk"><input v-model="projForm.isActive" type="checkbox" /> Активный</label>
        <button type="submit">{{ projForm.id
          ? 'Сохранить'
          : 'Добавить' }}</button>
        <button v-if="projForm.id" type="button" class="gray" @click="cancelProject">Отмена</button>
      </form>
      <table>
        <thead>
          <tr><th>Id</th><th>Название</th><th>Код</th><th>Активный</th><th></th></tr>
        </thead>
        <tbody>
          <tr v-for="p in projects" :key="p.id">
            <td>{{ p.id }}</td>
            <td>{{ p.name }}</td>
            <td>{{ p.code }}</td>
            <td>{{ p.isActive
              ? 'Да'
              : 'Нет' }}</td>
            <td>
              <button @click="editProject(p)">Изменить</button>
              <button class="red" @click="removeProject(p)">Удалить</button>
            </td>
          </tr>
          <tr v-if="!projects.length"><td colspan="5" class="empty">Нет проектов</td></tr>
        </tbody>
      </table>
    </section>

    <!-- ================= ЗАДАЧИ ================= -->
    <section>
      <h2>2. Задачи</h2>
      <form class="form" @submit.prevent="saveTask">
        <label>Название <input v-model.trim="taskForm.name" type="text" maxlength="200" required /></label>
        <label>
          Проект
          <select v-model="taskForm.projectId" required>
            <option value="" disabled>Выберите проект</option>
            <option v-for="p in projects" :key="p.id" :value="p.id">{{ p.name }}</option>
          </select>
        </label>
        <label class="chk"><input v-model="taskForm.isActive" type="checkbox" /> Активная</label>
        <button type="submit">{{ taskForm.id
          ? 'Сохранить'
          : 'Добавить' }}</button>
        <button v-if="taskForm.id" type="button" class="gray" @click="cancelTask">Отмена</button>
      </form>
      <table>
        <thead>
          <tr><th>Id</th><th>Название</th><th>Проект</th><th>Активная</th><th></th></tr>
        </thead>
        <tbody>
          <tr v-for="t in tasks" :key="t.id">
            <td>{{ t.id }}</td>
            <td>{{ t.name }}</td>
            <td>{{ projectName(t.projectId) }}</td>
            <td>{{ t.isActive
              ? 'Да'
              : 'Нет' }}</td>
            <td>
              <button @click="editTask(t)">Изменить</button>
              <button class="red" @click="removeTask(t)">Удалить</button>
            </td>
          </tr>
          <tr v-if="!tasks.length"><td colspan="5" class="empty">Нет задач</td></tr>
        </tbody>
      </table>
    </section>

    <!-- ================= ПРОВОДКИ ================= -->
    <section>
      <h2>3. Проводки (списание времени)</h2>

      <form class="form" @submit.prevent="saveEntry">
        <label>Дата <input v-model="entryForm.date" type="date" required /></label>
        <label>Часы <input v-model.number="entryForm.hours" type="number" min="0.5" max="24" step="0.5" required /></label>
        <label>Описание <input v-model.trim="entryForm.description" type="text" maxlength="500" /></label>
        <label>
          Задача
          <select v-model="entryForm.taskId" :disabled="entryLocked" required>
            <option v-if="entryLocked" :value="entryForm.taskId">{{ lockedTaskName }} - неактивна, поле заблокировано</option>
            <option value="" disabled>Выберите задачу</option>
            <option v-for="t in activeTasks" :key="t.id" :value="t.id">{{ t.name }} ({{ projectName(t.projectId) }})</option>
          </select>
        </label>
        <button type="submit">{{ entryForm.id
          ? 'Сохранить'
          : 'Добавить' }}</button>
        <button v-if="entryForm.id" type="button" class="gray" @click="cancelEntry">Отмена</button>
      </form>

      <div v-if="formSticker" class="sticker" :class="formSticker.status">
        Стикер за {{ formSticker.date.slice(0, 10) }}: {{ formSticker.statusText }}
      </div>

      <div class="filters">
        <span>Показать:</span>
        <label class="chk"><input v-model="filterMode" type="radio" value="all" /> за все время</label>
        <label class="chk"><input v-model="filterMode" type="radio" value="day" /> за день</label>
        <label class="chk"><input v-model="filterMode" type="radio" value="month" /> за месяц</label>
        <input v-if="filterMode === 'day'" v-model="filterDate" type="date" @change="loadAll" />
      </div>

      <!-- Календарь месяца: часы и цвет стикера по каждому дню, клик по дню - фильтр «за день» -->
      <div v-if="filterMode === 'month'" class="calendar">
        <div class="cal-head">
          <button type="button" class="cal-nav" @click="shiftMonth(-1)">&larr;</button>
          <span class="cal-title">{{ monthTitle }}</span>
          <button type="button" class="cal-nav" @click="shiftMonth(1)">&rarr;</button>
        </div>
        <div class="cal-legend">
          <span><span class="dot under"></span>меньше 8 ч</span>
          <span><span class="dot ok"></span>ровно 8 ч</span>
          <span><span class="dot over"></span>больше 8 ч</span>
        </div>
        <div class="cal-grid">
          <div v-for="w in weekDays" :key="w" class="cal-wd">{{ w }}</div>
          <template v-for="(c, i) in monthCalendar" :key="i">
            <div v-if="c" class="cal-day" :class="[c.status, { today: c.today }]" @click="openDay(c.date)">
              <span class="cal-num">{{ c.day }}</span>
              <span v-if="c.total !== null" class="cal-total">{{ c.total }} ч</span>
            </div>
            <div v-else class="cal-day blank"></div>
          </template>
        </div>
      </div>

      <div v-if="daySticker" class="sticker" :class="daySticker.status">
        Стикер за {{ daySticker.date.slice(0, 10) }}: {{ daySticker.statusText }}
      </div>

      <table>
        <thead>
          <tr><th>Id</th><th>Дата</th><th>Часы</th><th>Описание</th><th>Задача</th><th>Проект</th><th></th></tr>
        </thead>
        <tbody>
          <tr v-for="e in entries" :key="e.id">
            <td>{{ e.id }}</td>
            <td>{{ e.date.slice(0, 10) }}</td>
            <td>{{ e.hours }}</td>
            <td>{{ e.description }}</td>
            <td>{{ e.task
              ? e.task.name
              : e.taskId }}<span v-if="e.task && !e.task.isActive"> (неактивна)</span></td>
            <td>{{ e.task && e.task.project
              ? e.task.project.name
              : '' }}</td>
            <td>
              <button @click="editEntry(e)">Изменить</button>
              <button class="red" @click="removeEntry(e)">Удалить</button>
            </td>
          </tr>
          <tr v-if="!entries.length"><td colspan="7" class="empty">Проводок нет</td></tr>
        </tbody>
      </table>
    </section>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted, watch } from 'vue'
import api from './api'

const projects = ref([])
const tasks = ref([])
const entries = ref([])
const error = ref('')

const todayStr = () => new Date().toISOString().slice(0, 10)

// --- формы ---
const projForm = reactive({ id: null, name: '', code: '', isActive: true })
const taskForm = reactive({ id: null, name: '', projectId: '', isActive: true })
const entryForm = reactive({ id: null, date: todayStr(), hours: 1, description: '', taskId: '' })

// --- фильтр проводок ---
const filterMode = ref('all')
const filterDate = ref(todayStr())
const filterMonth = ref(todayStr().slice(0, 7))

// --- стикеры ---
const daySticker = ref(null)
const formSticker = ref(null)

const activeTasks = computed(() => tasks.value.filter((t) => t.isActive))
const entryLocked = computed(() => {
  if (!entryForm.id) return false
  const t = tasks.value.find((x) => x.id === Number(entryForm.taskId))
  return t
    ? !t.isActive
    : false
})
const lockedTaskName = computed(() => {
  const t = tasks.value.find((x) => x.id === Number(entryForm.taskId))
  return t
    ? t.name
    : ''
})

const projectName = (id) => projects.value.find((p) => p.id === id)?.name ?? `#${id}`

async function run(action) {
  error.value = ''
  try {
    await action()
  } catch (e) {
    error.value = e.friendlyMessage || e.message
  }
}

const loadProjects = () => run(async () => (projects.value = (await api.get('/projects')).data))
const loadTasks = () => run(async () => (tasks.value = (await api.get('/tasks')).data))
const loadEntries = () => run(async () => {
  const params =
    filterMode.value === 'day'
      ? { date: filterDate.value }
      : filterMode.value === 'month'
        ? { month: filterMonth.value }
        : {}
  entries.value = (await api.get('/timeentries', { params })).data
})

const loadSticker = (date, target) => run(async () => {
  const { data } = await api.get('/timeentries/summary', { params: { date } })
  if (target === 'day') daySticker.value = data
  if (target === 'form') formSticker.value = data
})

// --- календарь месяца (визуализация по дням, цвета как у стикеров) ---
const weekDays = ['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Вс']
const monthNames = ['Январь', 'Февраль', 'Март', 'Апрель', 'Май', 'Июнь', 'Июль', 'Август', 'Сентябрь', 'Октябрь', 'Ноябрь', 'Декабрь']
// Цвет стикера из API stats -> класс оформления дня в календаре
const statusFromColor = { Yellow: 'under', Green: 'ok', Red: 'over' }
const monthStats = ref([])

const loadStats = () => run(async () => {
  const [y, m] = filterMonth.value.split('-').map(Number)
  monthStats.value = (await api.get('/timeentries/stats', { params: { year: y, month: m } })).data
})

const monthTitle = computed(() => {
  const [y, m] = filterMonth.value.split('-').map(Number)
  return `${monthNames[m - 1]} ${y}`
})

// Сетка календаря: пустые ячейки до 1-го числа, затем дни месяца
const monthCalendar = computed(() => {
  const [y, m] = filterMonth.value.split('-').map(Number)
  const lead = (new Date(y, m - 1, 1).getDay() + 6) % 7 // Пн - первый столбец
  const daysInMonth = new Date(y, m, 0).getDate()
  const cells = []
  for (let i = 0; i < lead; i++) cells.push(null)
  for (let d = 1; d <= daysInMonth; d++) {
    const date = `${y}-${String(m).padStart(2, '0')}-${String(d).padStart(2, '0')}`
    const stat = monthStats.value.find((s) => s.date === date)
    const cell = { date, day: d, today: date === todayStr(), total: null, status: '' }
    if (stat) {
      cell.total = stat.totalHours
      cell.status = statusFromColor[stat.colorStatus]
    }
    cells.push(cell)
  }
  return cells
})

// Перелистнуть месяц стрелками в календаре
function shiftMonth(delta) {
  const [y, m] = filterMonth.value.split('-').map(Number)
  const d = new Date(y, m - 1 + delta, 1)
  filterMonth.value = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`
}

// Клик по дню в календаре - режим «за день» для этой даты
function openDay(date) {
  filterDate.value = date
  filterMode.value = 'day'
}

function loadAll() {
  loadProjects()
  loadTasks()
  loadEntries()
  loadStats()
}

onMounted(loadAll)
watch(filterDate, () => filterMode.value === 'day' && (loadEntries(), loadSticker(filterDate.value, 'day')))
watch(filterMonth, () => filterMode.value === 'month' && (loadEntries(), loadStats()))
watch(filterMode, () => { loadEntries(); if (filterMode.value === 'day') loadSticker(filterDate.value, 'day'); if (filterMode.value === 'month') loadStats(); if (filterMode.value !== 'day') daySticker.value = null })

// --- проекты ---
function editProject(p) {
  Object.assign(projForm, { id: p.id, name: p.name, code: p.code, isActive: p.isActive })
}
function cancelProject() {
  Object.assign(projForm, { id: null, name: '', code: '', isActive: true })
}
function saveProject() {
  run(async () => {
    // При создании id не отправляем: null для не-nullable int API отвергает
    const body = projForm.id
      ? { id: projForm.id, name: projForm.name, code: projForm.code, isActive: projForm.isActive }
      : { name: projForm.name, code: projForm.code, isActive: projForm.isActive }
    if (projForm.id) await api.put(`/projects/${projForm.id}`, body)
    else await api.post('/projects', body)
    cancelProject()
    loadProjects()
  })
}
function removeProject(p) {
  run(async () => {
    await api.delete(`/projects/${p.id}`)
    loadProjects()
    loadTasks()
    loadEntries()
  })
}

// --- задачи ---
function editTask(t) {
  Object.assign(taskForm, { id: t.id, name: t.name, projectId: t.projectId, isActive: t.isActive })
}
function cancelTask() {
  Object.assign(taskForm, { id: null, name: '', projectId: '', isActive: true })
}
function saveTask() {
  run(async () => {
    const body = taskForm.id
      ? { id: taskForm.id, name: taskForm.name, projectId: Number(taskForm.projectId), isActive: taskForm.isActive }
      : { name: taskForm.name, projectId: Number(taskForm.projectId), isActive: taskForm.isActive }
    if (taskForm.id) await api.put(`/tasks/${taskForm.id}`, body)
    else await api.post('/tasks', body)
    cancelTask()
    loadTasks()
  })
}
function removeTask(t) {
  run(async () => {
    await api.delete(`/tasks/${t.id}`)
    loadTasks()
    loadEntries()
  })
}

// --- проводки ---
function editEntry(e) {
  Object.assign(entryForm, { id: e.id, date: e.date.slice(0, 10), hours: e.hours, description: e.description, taskId: e.taskId })
  loadSticker(entryForm.date, 'form')
}
function cancelEntry() {
  Object.assign(entryForm, { id: null, date: todayStr(), hours: 1, description: '', taskId: '' })
  formSticker.value = null
}
function saveEntry() {
  run(async () => {
    const body = {
      id: entryForm.id ?? 0,
      date: entryForm.date,
      hours: Number(entryForm.hours),
      description: entryForm.description,
      taskId: Number(entryForm.taskId)
    }
    if (entryForm.id) await api.put(`/timeentries/${entryForm.id}`, body)
    else await api.post('/timeentries', body)
    cancelEntry()
    loadEntries()
    if (filterMode.value === 'day') loadSticker(filterDate.value, 'day')
    if (filterMode.value === 'month') loadStats()
  })
}
function removeEntry(e) {
  run(async () => {
    await api.delete(`/timeentries/${e.id}`)
    loadEntries()
    if (filterMode.value === 'day') loadSticker(filterDate.value, 'day')
    if (filterMode.value === 'month') loadStats()
  })
}

// Стикер в форме обновляется при смене даты проводки
watch(() => entryForm.date, (d) => { if (d) loadSticker(d, 'form') })
</script>

<style>
* { box-sizing: border-box; }
body { margin: 0; font-family: Arial, sans-serif; background: #f5f5f5; color: #222; }
.wrap { max-width: 900px; margin: 0 auto; padding: 16px; }
h1 { font-size: 22px; margin: 8px 0; }
h2 { font-size: 18px; margin: 8px 0; }
.hint { color: #777; font-size: 13px; margin-top: 0; }
code { background: #eee; padding: 1px 4px; }
section { background: #fff; border: 1px solid #ddd; border-radius: 6px; padding: 12px; margin-bottom: 16px; }
.form { display: flex; flex-wrap: wrap; gap: 10px; align-items: flex-end; margin-bottom: 12px; }
.form label { display: flex; flex-direction: column; font-size: 13px; gap: 3px; }
.form input[type='text'], .form input[type='number'], .form input[type='date'], .form select { padding: 5px 7px; border: 1px solid #bbb; border-radius: 4px; font-size: 14px; min-width: 140px; }
/* Ширина выпадающих списков: чтобы форма проводок помещалась в одну строку, как в секциях 1 и 2 */
.form select { width: 210px; }
.chk { flex-direction: row !important; align-items: center !important; gap: 5px !important; }
button { padding: 6px 12px; border: 1px solid #2b7de9; background: #2b7de9; color: #fff; border-radius: 4px; cursor: pointer; font-size: 14px; }
button.gray { background: #888; border-color: #888; }
button.red { background: #d9534f; border-color: #d9534f; }
table { width: 100%; border-collapse: collapse; font-size: 14px; }
th, td { border: 1px solid #ddd; padding: 6px 8px; text-align: left; }
th { background: #f0f0f0; }
td button { padding: 3px 8px; font-size: 13px; margin: 3px 10px 3px 0; }
/* Кнопки «Изменить» и «Удалить» всегда в одну горизонтальную строку, как в секциях 1 и 2 */
td:last-child { white-space: nowrap; }
.empty { color: #999; text-align: center; }
.err { background: #fdecea; border: 1px solid #d9534f; color: #a94442; padding: 8px 10px; border-radius: 4px; margin-bottom: 12px; }
.filters { display: flex; flex-wrap: wrap; gap: 10px; align-items: center; margin: 10px 0; font-size: 14px; }
.filters input[type='date'] { padding: 4px 6px; border: 1px solid #bbb; border-radius: 4px; }
/* Календарь месяца: сетка 7 колонок (Пн-Вс), дни подкрашены цветами стикеров */
.calendar { margin: 10px 0 4px; }
.cal-head { display: flex; align-items: center; justify-content: center; gap: 14px; margin-bottom: 6px; }
.cal-title { font-weight: bold; font-size: 15px; min-width: 140px; text-align: center; }
.cal-nav { padding: 2px 10px; }
.cal-legend { display: flex; flex-wrap: wrap; gap: 6px 16px; align-items: center; justify-content: center; font-size: 13px; color: #555; margin-bottom: 8px; }
.cal-legend .dot { display: inline-block; width: 13px; height: 13px; border-radius: 3px; margin-right: 5px; vertical-align: -2px; }
.cal-grid { display: grid; grid-template-columns: repeat(7, 1fr); gap: 4px; }
.cal-wd { text-align: center; font-size: 12px; color: #777; padding: 2px 0; }
.cal-day { min-height: 54px; border: 1px solid #ddd; border-radius: 6px; padding: 5px 7px; font-size: 13px; background: #fafafa; }
.cal-day:not(.blank) { cursor: pointer; }
.cal-day:not(.blank):hover { border-color: #2b7de9; }
.cal-day.today { outline: 2px solid #2b7de9; outline-offset: -2px; }
.cal-day.blank { visibility: hidden; }
.cal-num { font-weight: bold; }
.cal-total { display: block; margin-top: 8px; font-weight: bold; font-size: 14px; }
.sticker { display: inline-block; padding: 8px 14px; border-radius: 6px; font-weight: bold; margin: 4px 0 10px; }
/* Цвета стикеров и дней календаря - по статусу из API /summary и /stats: under/Yellow - желтый (< 8 ч), ok/Green - зеленый (= 8 ч), over/Red - красный (> 8 ч) */
.sticker.under, .cal-day.under, .dot.under { background: #ffe58f; border: 1px solid #d4b106; }
.sticker.ok, .cal-day.ok, .dot.ok { background: #b7eb8f; border: 1px solid #389e0d; }
.sticker.over, .cal-day.over, .dot.over { background: #ffccc7; border: 1px solid #cf1322; }
</style>

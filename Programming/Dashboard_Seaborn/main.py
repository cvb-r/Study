import tkinter as tk
from tkinter import ttk, messagebox, filedialog, colorchooser
from matplotlib.backends.backend_tkagg import FigureCanvasTkAgg, NavigationToolbar2Tk
import matplotlib.pyplot as plt
import matplotlib.dates as mdates
import seaborn as sea
import pandas as pd
import numpy as np
import os

# Настройка шрифтов для поддержки кириллицы
plt.rcParams['font.sans-serif'] = ['Arial', 'DejaVu Sans', 'Liberation Sans']
plt.rcParams['axes.unicode_minus'] = False
sea.set_theme(style="whitegrid", palette="muted")

# Глобальные переменные состояния
df_raw   = None      # Исходный датасет
df_work  = None      # Рабочая копия после фильтрации
fig      = plt.Figure(figsize=(10, 5.5), dpi=100)
canvas   = None
current_chart = "line" # Текущий тип графика

# Цвета линий по умолчанию
glu_color = "#e05c5c"
smooth_color = "#3498db"


def load_and_extend_data(path: str, nrows: int = 100000) -> pd.DataFrame:
    """Чтение CSV и добавление колонки с датой."""
    df = pd.read_csv(path, nrows=nrows)
    # Преобразование секунд в формат даты/времени
    df['datetime'] = pd.to_datetime(df['ts'], unit='s')
    return df


def preprocess_data() -> pd.DataFrame:
    """Очистка данных, создание категорий и применение фильтров."""
    global glu_cat_var, hgb_stat_var, wbc_cat_var
    
    df = df_raw.copy()

    # 1. Ограничение значений по заданию
    df['glu'] = df['glu'].clip(lower=20, upper=500)
    df.loc[df['wbc'] < 0, 'wbc'] = 0
    df['wbc'] = df['wbc'].clip(lower=0, upper=50)
    
    # Обрезка гемоглобина по 95-му процентилю
    hgb_95 = df['hgb'].quantile(0.95)
    df['hgb'] = df['hgb'].clip(upper=hgb_95, lower=50)

    # Удаление строк, где нет значения глюкозы
    df = df.dropna(subset=['glu']).copy()

    # 2. Разбивка на категории (Низкий, Норма, Высокий)
    df['glu_category'] = pd.cut(df['glu'], bins=[-np.inf, 150, 300, np.inf], 
                                labels=['Низкий', 'Норма', 'Высокий']).astype(str)
    df['hgb_status']   = pd.cut(df['hgb'], bins=[-np.inf, 120, 160, np.inf], 
                                labels=['Низкий', 'Норма', 'Высокий']).astype(str)
    df['wbc_category'] = pd.cut(df['wbc'], bins=[-np.inf, 4, 9, np.inf], 
                                labels=['Низкий', 'Норма', 'Высокий']).astype(str)

    # 3. Расчет дополнительного признака
    df['risk_score'] = (df['glu'] * df['wbc']) / (df['plt'] + 1)

    # 4. Фильтрация по выбранным в интерфейсе значениям
    if glu_cat_var and glu_cat_var.get() != 'Все':
        df = df[df['glu_category'] == glu_cat_var.get()].copy()
    if hgb_stat_var and hgb_stat_var.get() != 'Все':
        df = df[df['hgb_status'] == hgb_stat_var.get()].copy()
    if wbc_cat_var and wbc_cat_var.get() != 'Все':
        df = df[df['wbc_category'] == wbc_cat_var.get()].copy()

    return df


def clear_figure():
    """Очистка холста перед новой отрисовкой."""
    fig.clear()


def choose_line_color():
    """Диалог выбора цвета для сырых данных глюкозы."""
    global glu_color
    color = colorchooser.askcolor(title="Цвет линии глюкозы", initialcolor=glu_color)
    if color[1]:
        glu_color = color[1]
        line_color_preview.config(bg=glu_color)
        if current_chart == "line": redraw_current()


def choose_smooth_color():
    """Диалог выбора цвета для сглаженной линии."""
    global smooth_color
    color = colorchooser.askcolor(title="Цвет сглаженной линии", initialcolor=smooth_color)
    if color[1]:
        smooth_color = color[1]
        smooth_color_preview.config(bg=smooth_color)
        if current_chart == "line": redraw_current()


def plot_line():
    """Линейный график: тренд глюкозы и изменение гемоглобина."""
    global current_chart, glu_color, smooth_color
    current_chart = "line"
    clear_figure()

    df = df_work.copy().dropna(subset=['glu', 'hgb', 'datetime']).sort_values('datetime').head(5000)
    if len(df) == 0:
        ax = fig.add_subplot(111)
        ax.text(0.5, 0.5, 'Нет данных', ha='center', va='center')
        canvas.draw_idle()
        return

    # Скользящее среднее и разница значений
    df['glu_ma']   = df['glu'].rolling(window=30, min_periods=1).mean()
    df['hgb_diff'] = df['hgb'].diff().fillna(0)

    # Верхний график: глюкоза
    ax1 = fig.add_subplot(211)
    ax1.plot(df['datetime'], df['glu'], color=glu_color, linewidth=0.6, alpha=0.5, label='Глюкоза (raw)')
    ax1.plot(df['datetime'], df['glu_ma'], color=smooth_color, linewidth=2.0, label='Скользящее среднее (k=30)')
    ax1.set_title('Тренд глюкозы и динамика гемоглобина', fontsize=13, fontweight='bold')
    ax1.set_ylabel('Глюкоза')
    ax1.legend(loc='upper right')
    ax1.tick_params(axis='x', labelbottom=False)

    # Нижний график: динамика гемоглобина
    ax2 = fig.add_subplot(212, sharex=ax1)
    ax2.plot(df['datetime'], df['hgb_diff'], color='#2ecc71', linewidth=1.0, alpha=0.8, label='Изменение Hgb (diff)')
    ax2.set_xlabel('Дата')
    ax2.set_ylabel('Динамика гемоглобина')
    ax2.legend(loc='upper right')
    
    # Формат оси X: ДД.ММ.ГГГГ
    ax1.xaxis.set_major_formatter(mdates.DateFormatter('%d.%m.%Y'))
    ax2.xaxis.set_major_formatter(mdates.DateFormatter('%d.%m.%Y'))
    ax2.tick_params(axis='x', rotation=30)

    fig.tight_layout()
    canvas.draw_idle()


def plot_bar():
    """Столбчатый график: среднее glu и макс plt по лабораториям."""
    global current_chart
    current_chart = "bar"
    clear_figure()

    df = df_work.copy().dropna(subset=['lab_id', 'glu', 'plt'])
    if len(df) == 0:
        ax = fig.add_subplot(111)
        ax.text(0.5, 0.5, 'Нет данных', ha='center', va='center')
        canvas.draw_idle()
        return

    # Группировка по ID лаборатории
    agg_df = (df.groupby('lab_id', observed=True)
                .agg(mean_glu=('glu', 'mean'), max_plt=('plt', 'max'), count=('lab_id', 'count'))
                .reset_index())
    agg_df = agg_df.sort_values('count', ascending=False).head(10)
    agg_df['lab_id'] = agg_df['lab_id'].astype(str)

    # Левая часть: средняя глюкоза
    ax1 = fig.add_subplot(121)
    sea.barplot(data=agg_df, x='lab_id', y='mean_glu', hue='lab_id', palette='Oranges', ax=ax1, legend=False)
    ax1.set_title('Средняя глюкоза по лабораториям', fontsize=11, fontweight='bold')
    ax1.set_ylabel('Глюкоза')
    ax1.tick_params(axis='x', rotation=45)

    # Правая часть: максимальные тромбоциты
    ax2 = fig.add_subplot(122)
    sea.barplot(data=agg_df, x='lab_id', y='max_plt', hue='lab_id', palette='Purples', ax=ax2, legend=False)
    ax2.set_title('Макс. тромбоциты по лабораториям', fontsize=11, fontweight='bold')
    ax2.set_ylabel('Тромбоциты')
    ax2.tick_params(axis='x', rotation=45)

    fig.tight_layout()
    canvas.draw_idle()


def plot_scatter():
    """Точечный график: hgb против wbc, цвет по уровню глюкозы."""
    global current_chart
    current_chart = "scatter"
    clear_figure()

    df = df_work.copy().dropna(subset=['hgb', 'wbc', 'glu_category'])
    if len(df) == 0:
        ax = fig.add_subplot(111)
        ax.text(0.5, 0.5, 'Нет данных', ha='center', va='center')
        canvas.draw_idle()
        return
        
    # Ограничение выборки для скорости отрисовки
    df = df.sample(min(2000, len(df)), random_state=42)

    ax = fig.add_subplot(111)
    palette = {'Низкий': '#3498db', 'Норма': '#2ecc71', 'Высокий': '#e74c3c'}
    
    for cat, grp in df.groupby('glu_category', observed=True):
        ax.scatter(grp['wbc'], grp['hgb'],
                   c=palette.get(cat, '#999'),
                   label=cat, alpha=0.5, s=15, edgecolors='w', linewidths=0.5)

    ax.set_title('Гемоглобин vs Лейкоциты (цвет = уровень глюкозы)', fontsize=13, fontweight='bold')
    ax.set_xlabel('Лейкоциты (wbc)')
    ax.set_ylabel('Гемоглобин (hgb)')
    ax.legend(title='Категория глюкозы')

    fig.tight_layout()
    canvas.draw_idle()


def plot_heatmap():
    """Тепловая карта: средняя глюкоза по статусу hgb и категории wbc."""
    global current_chart
    current_chart = "heatmap"
    clear_figure()

    df = df_work.copy().dropna(subset=['wbc_category', 'hgb_status', 'glu'])
    order_wbc = ['Низкий', 'Норма', 'Высокий']
    order_hgb = ['Низкий', 'Норма', 'Высокий']
    
    # Создание сводной таблицы
    pivot = df.pivot_table(
        values='glu', index='hgb_status', columns='wbc_category',
        aggfunc='mean', observed=True
    ).reindex(index=order_hgb, columns=order_wbc).fillna(0)

    if pivot.empty:
        ax = fig.add_subplot(111)
        ax.text(0.5, 0.5, 'Нет данных', ha='center', va='center')
        canvas.draw_idle()
        return

    ax = fig.add_subplot(111)
    sea.heatmap(pivot, annot=True, fmt='.1f', cmap='YlOrRd',
                linewidths=0.5, linecolor='white',
                cbar_kws={'label': 'Средняя глюкоза'}, ax=ax)
    ax.set_title('Средняя глюкоза: статус гемоглобина x категория лейкоцитов',
                 fontsize=13, fontweight='bold')
    ax.set_xlabel('Категория лейкоцитов')
    ax.set_ylabel('Статус гемоглобина')

    fig.tight_layout()
    canvas.draw_idle()


def refresh_data():
    """Пересчет данных и перерисовка графика."""
    global df_work
    df_work = preprocess_data()
    if status_var:
        status_var.set(f"Записей после фильтрации: {len(df_work):,}")
    redraw_current()


def redraw_current():
    """Вызов функции отрисовки текущего графика."""
    if current_chart == "line":    plot_line()
    elif current_chart == "bar":   plot_bar()
    elif current_chart == "scatter": plot_scatter()
    elif current_chart == "heatmap": plot_heatmap()


def export_plot():
    """Сохранение графика в файл PNG."""
    filepath = filedialog.asksaveasfilename(
        defaultextension=".png",
        filetypes=[("PNG image", "*.png")],
        title="Экспорт графика"
    )
    if filepath:
        fig.savefig(filepath, dpi=300, bbox_inches='tight')
        messagebox.showinfo("Экспорт", f"График сохранён:\n{filepath}")


def reset_filters():
    """Возврат всех фильтров в состояние 'Все'."""
    if glu_cat_var: glu_cat_var.set('Все')
    if hgb_stat_var: hgb_stat_var.set('Все')
    if wbc_cat_var: wbc_cat_var.set('Все')
    refresh_data()


def build_gui():
    """Создание основного окна и элементов интерфейса."""
    global canvas, glu_cat_var, hgb_stat_var, wbc_cat_var, status_var
    global line_color_preview, smooth_color_preview

    window = tk.Tk()
    window.title("Дашборд: Анализ крови (Вариант 32)")
    window.geometry("1610x900")
    window.configure(bg="#f0f2f5")

    # Верхняя панель
    header = tk.Frame(window, bg="#2c3e50", pady=8)
    header.pack(fill=tk.X)

    # Кнопки управления графиками
    btn_frame = tk.Frame(window, bg="#dfe6e9", pady=5)
    btn_frame.pack(fill=tk.X, padx=10, pady=(6, 0))
    style = {"font": ("Arial", 10), "width": 16, "relief": tk.FLAT, "cursor": "hand2", "padx": 6, "pady": 4}

    tk.Button(btn_frame, text="Линейный", command=plot_line, bg="#3498db", fg="white", **style).pack(side=tk.LEFT, padx=3)
    tk.Button(btn_frame, text="Столбчатый", command=plot_bar, bg="#2ecc71", fg="white", **style).pack(side=tk.LEFT, padx=3)
    tk.Button(btn_frame, text="Точечный", command=plot_scatter, bg="#9b59b6", fg="white", **style).pack(side=tk.LEFT, padx=3)
    tk.Button(btn_frame, text="Тепловая карта", command=plot_heatmap, bg="#e67e22", fg="white", **style).pack(side=tk.LEFT, padx=3)

    tk.Button(btn_frame, text="Обновить", command=refresh_data, bg="#7f8c8d", fg="white", **style).pack(side=tk.RIGHT, padx=3)
    tk.Button(btn_frame, text="Экспорт", command=export_plot, bg="#c0392b", fg="white", **style).pack(side=tk.RIGHT, padx=3)
    tk.Button(btn_frame, text="Сброс фильтров", command=reset_filters, bg="#1c34ea", fg="white", **style).pack(side=tk.RIGHT, padx=3)
    
    # Основная область
    main_frame = tk.Frame(window, bg="#f0f2f5")
    main_frame.pack(fill=tk.BOTH, expand=True, padx=10, pady=6)

    # Область для графика
    plot_frame = tk.Frame(main_frame, bg="white", relief=tk.SUNKEN, bd=1)
    plot_frame.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)

    canvas_widget = FigureCanvasTkAgg(fig, master=plot_frame)
    canvas_widget.get_tk_widget().pack(fill=tk.BOTH, expand=True)
    canvas = canvas_widget

    toolbar = NavigationToolbar2Tk(canvas_widget, plot_frame)
    toolbar.update()
    toolbar.pack(side=tk.TOP, fill=tk.X)

    # Боковая панель
    sidebar = tk.Frame(main_frame, bg="#ecf0f1", width=500, relief=tk.RIDGE, bd=1, padx=12, pady=12)
    sidebar.pack(side=tk.RIGHT, fill=tk.Y, padx=(6, 0))
    sidebar.pack_propagate(False)

    tk.Label(sidebar, text="ФИЛЬТРЫ", font=("Arial", 16, "bold"), bg="#ecf0f1", fg="#2c3e50").pack(anchor=tk.W, pady=(0, 8))
    
    # Выпадающие списки для фильтрации
    tk.Label(sidebar, text="Категория глюкозы:", font=("Arial", 12, "bold"), bg="#ecf0f1").pack(anchor=tk.W)
    glu_cat_var = tk.StringVar(value='Все')
    ttk.Combobox(sidebar, textvariable=glu_cat_var, values=['Все', 'Низкий', 'Норма', 'Высокий'],
                 state='readonly', width=22).pack(pady=(2, 10))
                 
    tk.Label(sidebar, text="Статус гемоглобина:", font=("Arial", 12, "bold"), bg="#ecf0f1").pack(anchor=tk.W)
    hgb_stat_var = tk.StringVar(value='Все')
    ttk.Combobox(sidebar, textvariable=hgb_stat_var, values=['Все', 'Низкий', 'Норма', 'Высокий'],
                 state='readonly', width=22).pack(pady=(2, 10))
                 
    tk.Label(sidebar, text="Категория лейкоцитов:", font=("Arial", 12, "bold"), bg="#ecf0f1").pack(anchor=tk.W)
    wbc_cat_var = tk.StringVar(value='Все')
    ttk.Combobox(sidebar, textvariable=wbc_cat_var, values=['Все', 'Низкий', 'Норма', 'Высокий'],
                 state='readonly', width=22).pack(pady=(2, 10))

    # Кнопка применения
    tk.Button(sidebar, text="Применить фильтры", command=refresh_data, bg="#3498db", fg="white",
              font=("Arial", 12), relief=tk.FLAT, cursor="hand2", padx=6, pady=4).pack(fill=tk.X, pady=(10, 10))
              
    tk.Label(sidebar, text="─" * 24, bg="#ecf0f1", fg="#bdc3c7").pack(pady=(5, 4))

    # Настройка цветов линий
    tk.Label(sidebar, text="НАСТРОЙКА ЦВЕТОВ", font=("Arial", 14, "bold"), 
             bg="#ecf0f1", fg="#2c3e50").pack(anchor=tk.W, pady=(0, 8))
    
    color_frame1 = tk.Frame(sidebar, bg="#ecf0f1")
    color_frame1.pack(fill=tk.X, pady=5)
    tk.Label(color_frame1, text="Цвет линии глюкозы:", font=("Arial", 11), bg="#ecf0f1").pack(side=tk.LEFT, padx=5)
    line_color_preview = tk.Label(color_frame1, text="  ", bg=glu_color, width=3, height=1, relief=tk.RAISED)
    line_color_preview.pack(side=tk.LEFT, padx=5)
    tk.Button(color_frame1, text="Выбрать", command=choose_line_color, 
              bg="#3498db", fg="white", font=("Arial", 9), width=8).pack(side=tk.LEFT, padx=5)
    
    color_frame2 = tk.Frame(sidebar, bg="#ecf0f1")
    color_frame2.pack(fill=tk.X, pady=5)
    tk.Label(color_frame2, text="Цвет сглаженной линии:", font=("Arial", 11), bg="#ecf0f1").pack(side=tk.LEFT, padx=5)
    smooth_color_preview = tk.Label(color_frame2, text="  ", bg=smooth_color, width=3, height=1, relief=tk.RAISED)
    smooth_color_preview.pack(side=tk.LEFT, padx=5)
    tk.Button(color_frame2, text="Выбрать", command=choose_smooth_color, 
              bg="#9b59b6", fg="white", font=("Arial", 9), width=8).pack(side=tk.LEFT, padx=5)

    tk.Label(sidebar, text="─" * 24, bg="#ecf0f1", fg="#bdc3c7").pack(pady=(14, 4))
    
    # Описание колонок
    tk.Label(sidebar, text="Описание полей:", font=("Arial", 16, "bold"), bg="#ecf0f1").pack(anchor=tk.W)
    info_text = ("ts - время анализа\n"
                 "lab_id - ID лаборатории\n"
                 "hgb - гемоглобин, г/л\n"
                 "glu - глюкоза\n"
                 "wbc - лейкоциты, 10/л\n"
                 "plt - тромбоциты, 10⁹/л\n"
                 "### Новые признаки ###\n"
                 "datetime - дата/время\n"
                 "risk_score - индекс риска")
                 
    tk.Label(sidebar, text=info_text, font=("Arial", 12), bg="#ecf0f1", fg="#555", justify=tk.LEFT).pack(anchor=tk.W, pady=4)
    
    # Строка статуса внизу
    status_bar = tk.Frame(window, bg="#bdc3c7", pady=3)
    status_bar.pack(fill=tk.X, side=tk.BOTTOM)
    status_var = tk.StringVar(value="Инициализация...")
    tk.Label(status_bar, textvariable=status_var, font=("Arial", 9), bg="#bdc3c7", fg="#2c3e50").pack(side=tk.LEFT, padx=8)

    return window, canvas_widget


if __name__ == "__main__":
    print("Загрузка данных...")
    CSV_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'data.csv')
    
    if not os.path.exists(CSV_PATH):
        print(f"Ошибка: Файл {CSV_PATH} не найден.")
    else:
        df_raw = load_and_extend_data(CSV_PATH, nrows=200_000)
        print(f"Загружено строк: {len(df_raw):,}")

        glu_cat_var = hgb_stat_var = wbc_cat_var = status_var = None
        window, canvas = build_gui()

        df_work = preprocess_data()
        if status_var:
            status_var.set(f"Записей после фильтрации: {len(df_work):,}")
        plot_line()

        window.mainloop()

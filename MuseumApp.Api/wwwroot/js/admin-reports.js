// Модуль для звідних таблиць та статистики
class ReportsManager {
    constructor() {
        this.initializeElements();
        this.attachEventListeners();
        this.initializeCharts();
    }

    initializeElements() {
        // Контейнери для таблиць
        this.categoryTable = document.getElementById('category-stats-table');
        this.periodTable = document.getElementById('period-stats-table');
        this.topExhibitsTable = document.getElementById('top-exhibits-table');
        this.ratingDistributionTable = document.getElementById('rating-distribution-table');
        this.valuableExhibitsTable = document.getElementById('valuable-exhibits-table');

        // Статистичні картки
        this.overallStatsCards = document.getElementById('overall-stats-cards');

        // Кнопки експорту
        this.exportCategoryCsv = document.getElementById('export-category-csv');
        this.exportPeriodCsv = document.getElementById('export-period-csv');
        this.exportTopExhibitsCsv = document.getElementById('export-top-exhibits-csv');

        // Фільтри для звітів
        this.reportPeriodSelect = document.getElementById('report-period');
        this.dateRangeStart = document.getElementById('date-range-start');
        this.dateRangeEnd = document.getElementById('date-range-end');

        // Графіки
        this.categoryChart = null;
        this.periodChart = null;
        this.ratingChart = null;
    }

    attachEventListeners() {
        // Експорт таблиць
        this.exportCategoryCsv?.addEventListener('click', () => this.exportTable('category', 'csv'));
        this.exportPeriodCsv?.addEventListener('click', () => this.exportTable('period', 'csv'));
        this.exportTopExhibitsCsv?.addEventListener('click', () => this.exportTable('top-exhibits', 'csv'));

        // Фільтри періоду
        this.reportPeriodSelect?.addEventListener('change', () => this.filterReports());
        this.dateRangeStart?.addEventListener('change', () => this.filterReports());
        this.dateRangeEnd?.addEventListener('change', () => this.filterReports());

        // Динамічне оновлення даних
        this.setupAutoRefresh();

        // Інтерактивні елементи таблиць
        this.attachTableInteractions();
    }

    async initializeCharts() {
        try {
            // Чекаємо на завантаження Chart.js, якщо він потрібен
            if (typeof Chart !== 'undefined') {
                this.createCategoryChart();
                this.createPeriodChart();
                this.createRatingChart();
            }
        } catch (error) {
            console.warn('Chart.js не завантажено, графіки не будуть відображені');
        }
    }

    createCategoryChart() {
        const ctx = document.getElementById('category-chart');
        if (!ctx) return;

        const categoryData = this.extractTableData(this.categoryTable);

        this.categoryChart = new Chart(ctx, {
            type: 'doughnut',
            data: {
                labels: categoryData.labels,
                datasets: [{
                    data: categoryData.values,
                    backgroundColor: [
                        '#FF6384', '#36A2EB', '#FFCE56', '#4BC0C0',
                        '#9966FF', '#FF9F40', '#FF6384', '#C9CBCF'
                    ],
                    borderWidth: 2
                }]
            },
            options: {
                responsive: true,
                plugins: {
                    legend: {
                        position: 'right'
                    },
                    tooltip: {
                        callbacks: {
                            label: function(context) {
                                return context.label + ': ' + context.parsed + ' експонатів';
                            }
                        }
                    }
                }
            }
        });
    }

    createPeriodChart() {
        const ctx = document.getElementById('period-chart');
        if (!ctx) return;

        const periodData = this.extractTableData(this.periodTable);

        this.periodChart = new Chart(ctx, {
            type: 'bar',
            data: {
                labels: periodData.labels,
                datasets: [{
                    label: 'Кількість переглядів',
                    data: periodData.views,
                    backgroundColor: '#36A2EB',
                    borderColor: '#36A2EB',
                    borderWidth: 1
                }, {
                    label: 'Кількість лайків',
                    data: periodData.likes,
                    backgroundColor: '#FF6384',
                    borderColor: '#FF6384',
                    borderWidth: 1
                }]
            },
            options: {
                responsive: true,
                scales: {
                    y: {
                        beginAtZero: true
                    }
                }
            }
        });
    }

    createRatingChart() {
        const ctx = document.getElementById('rating-chart');
        if (!ctx) return;

        const ratingData = this.extractTableData(this.ratingDistributionTable);

        this.ratingChart = new Chart(ctx, {
            type: 'pie',
            data: {
                labels: ratingData.labels.map(label => `Рейтинг ${label}`),
                datasets: [{
                    data: ratingData.values,
                    backgroundColor: [
                        '#FF6384', '#36A2EB', '#FFCE56', '#4BC0C0',
                        '#9966FF', '#FF9F40', '#FF6384', '#C9CBCF'
                    ],
                    borderWidth: 2
                }]
            },
            options: {
                responsive: true,
                plugins: {
                    legend: {
                        position: 'bottom'
                    },
                    tooltip: {
                        callbacks: {
                            label: function(context) {
                                const data = context.raw;
                                return context.label + ': ' + data.count + ' експонатів (' + data.percentage.toFixed(1) + '%)';
                            }
                        }
                    }
                }
            }
        });
    }

    extractTableData(table) {
        if (!table) return { labels: [], values: [], views: [], likes: [] };

        const rows = table.querySelectorAll('tbody tr');
        const labels = [];
        const values = [];
        const views = [];
        const likes = [];

        rows.forEach(row => {
            const cells = row.querySelectorAll('td');
            if (cells.length >= 2) {
                labels.push(cells[0].textContent.trim());
                values.push(parseInt(cells[1].textContent) || 0);

                if (cells.length >= 4) {
                    views.push(parseInt(cells[2].textContent) || 0);
                    likes.push(parseInt(cells[3].textContent) || 0);
                }
            }
        });

        return { labels, values, views, likes };
    }

    attachTableInteractions() {
        // Сортування таблиць при кліку на заголовки
        document.querySelectorAll('th[data-sortable]').forEach(header => {
            header.style.cursor = 'pointer';
            header.addEventListener('click', () => this.sortTable(header));
        });

        // Виділення рядків при наведенні
        document.querySelectorAll('table tbody tr').forEach(row => {
            row.addEventListener('mouseenter', () => {
                row.style.backgroundColor = '#f8f9fa';
            });
            row.addEventListener('mouseleave', () => {
                row.style.backgroundColor = '';
            });
        });

        // Обробники для посилань на експонати
        document.querySelectorAll('[data-exhibit-id]').forEach(element => {
            element.addEventListener('click', (e) => {
                const id = e.currentTarget.dataset.exhibitId;
                this.showExhibitDetails(id);
            });
        });
    }

    sortTable(header) {
        const table = header.closest('table');
        const tbody = table.querySelector('tbody');
        const rows = Array.from(tbody.querySelectorAll('tr'));
        const columnIndex = Array.from(header.parentNode.children).indexOf(header);
        const isAscending = !header.classList.contains('sort-asc');

        rows.sort((a, b) => {
            const aValue = a.children[columnIndex].textContent.trim();
            const bValue = b.children[columnIndex].textContent.trim();

            // Числове сортування
            if (!isNaN(aValue) && !isNaN(bValue)) {
                return isAscending ?
                    parseFloat(aValue) - parseFloat(bValue) :
                    parseFloat(bValue) - parseFloat(aValue);
            }

            // Текстове сортування
            return isAscending ?
                aValue.localeCompare(bValue) :
                bValue.localeCompare(aValue);
        });

        // Оновлення класів сортування
        header.parentNode.querySelectorAll('th').forEach(th => {
            th.classList.remove('sort-asc', 'sort-desc');
        });
        header.classList.add(isAscending ? 'sort-asc' : 'sort-desc');

        // Перемальовка рядків
        rows.forEach(row => tbody.appendChild(row));
    }

    async showExhibitDetails(exhibitId) {
        try {
            const response = await fetch(`/api/exhibits/${exhibitId}`);
            const exhibit = await response.json();

            // Модальне вікно з деталями експоната
            this.showExhibitModal(exhibit);
        } catch (error) {
            console.error('Помилка завантаження деталей експоната:', error);
        }
    }

    showExhibitModal(exhibit) {
        // Створення модального вікна (можна використовувати Bootstrap Modal)
        const modal = document.createElement('div');
        modal.className = 'modal fade';
        modal.innerHTML = `
            <div class="modal-dialog modal-lg">
                <div class="modal-content">
                    <div class="modal-header">
                        <h5 class="modal-title">${exhibit.title}</h5>
                        <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row">
                            <div class="col-md-4">
                                ${exhibit.imageUrl ?
                                    `<img src="${exhibit.imageUrl}" class="img-fluid" alt="${exhibit.title}">` :
                                    '<div class="bg-light d-flex align-items-center justify-content-center" style="height: 200px;">Немає зображення</div>'
                                }
                            </div>
                            <div class="col-md-8">
                                <p><strong>Категорія:</strong> ${exhibit.category}</p>
                                <p><strong>Період:</strong> ${exhibit.period}</p>
                                <p><strong>Рік:</strong> ${exhibit.year}</p>
                                <p><strong>Розташування:</strong> ${exhibit.location}</p>
                                <p><strong>Рейтинг:</strong> ${this.formatRating(exhibit.rating)}</p>
                                <p><strong>Перегляди:</strong> ${exhibit.views}</p>
                                <p><strong>Лайки:</strong> ${exhibit.likes}</p>
                                <p><strong>Доступність:</strong> ${exhibit.available ? 'Доступний' : 'Недоступний'}</p>
                                <p><strong>Відзначений:</strong> ${exhibit.featured ? 'Так' : 'Ні'}</p>
                                <p><strong>Ціна:</strong> ${this.formatPrice(exhibit.price)}</p>
                                <p><strong>Опис:</strong> ${exhibit.description}</p>
                            </div>
                        </div>
                    </div>
                    <div class="modal-footer">
                        <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Закрити</button>
                        <a href="/admin/edit/${exhibit.id}" class="btn btn-primary">Редагувати</a>
                    </div>
                </div>
            </div>
        `;

        document.body.appendChild(modal);
        const bsModal = new bootstrap.Modal(modal);
        bsModal.show();

        modal.addEventListener('hidden.bs.modal', () => {
            document.body.removeChild(modal);
        });
    }

    async filterReports() {
        const period = this.reportPeriodSelect?.value;
        const startDate = this.dateRangeStart?.value;
        const endDate = this.dateRangeEnd?.value;

        // Тут можна додати логіку фільтрації даних
        console.log('Фільтрація звітів:', { period, startDate, endDate });

        // Перезавантаження сторінки з фільтрами
        const params = new URLSearchParams();
        if (period) params.set('period', period);
        if (startDate) params.set('startDate', startDate);
        if (endDate) params.set('endDate', endDate);

        if (params.toString()) {
            window.location.href = `/admin/reports?${params.toString()}`;
        }
    }

    async exportTable(tableType, format) {
        try {
            let data = [];
            let filename = '';

            switch (tableType) {
                case 'category':
                    data = this.extractTableDataForExport(this.categoryTable);
                    filename = `category_stats_${new Date().toISOString().split('T')[0]}`;
                    break;
                case 'period':
                    data = this.extractTableDataForExport(this.periodTable);
                    filename = `period_stats_${new Date().toISOString().split('T')[0]}`;
                    break;
                case 'top-exhibits':
                    data = this.extractTableDataForExport(this.topExhibitsTable);
                    filename = `top_exhibits_${new Date().toISOString().split('T')[0]}`;
                    break;
            }

            if (format === 'csv') {
                this.downloadCSV(data, filename);
            } else {
                this.downloadJSON(data, filename);
            }

        } catch (error) {
            console.error('Помилка експорту:', error);
            this.showError('Помилка при експорті таблиці');
        }
    }

    extractTableDataForExport(table) {
        if (!table) return [];

        const headers = Array.from(table.querySelectorAll('thead th')).map(th => th.textContent.trim());
        const rows = table.querySelectorAll('tbody tr');
        const data = [headers];

        rows.forEach(row => {
            const cells = Array.from(row.querySelectorAll('td')).map(td => td.textContent.trim());
            data.push(cells);
        });

        return data;
    }

    downloadCSV(data, filename) {
        const csv = data.map(row => row.map(cell => `"${cell}"`).join(',')).join('\n');
        const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
        this.downloadFile(blob, `${filename}.csv`);
    }

    downloadJSON(data, filename) {
        const json = JSON.stringify(data, null, 2);
        const blob = new Blob([json], { type: 'application/json;charset=utf-8;' });
        this.downloadFile(blob, `${filename}.json`);
    }

    downloadFile(blob, filename) {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        URL.revokeObjectURL(url);
        document.body.removeChild(a);
    }

    setupAutoRefresh() {
        // Автоматичне оновлення кожні 5 хвилин
        setInterval(() => {
            console.log('Автоматичне оновлення статистики...');
            // Тут можна додати логіку автоматичного оновлення
        }, 5 * 60 * 1000);
    }

    formatPrice(price) {
        if (!price) return 'Безкоштовно';
        return new Intl.NumberFormat('uk-UA', {
            style: 'currency',
            currency: 'UAH',
            minimumFractionDigits: 0
        }).format(price);
    }

    formatRating(rating) {
        if (!rating) return '0.0';
        return parseFloat(rating).toFixed(1);
    }

    showError(message) {
        const alert = document.createElement('div');
        alert.className = 'alert alert-danger alert-dismissible fade show';
        alert.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;

        const container = document.querySelector('.container');
        if (container) {
            container.insertBefore(alert, container.firstChild);

            setTimeout(() => {
                if (alert.parentNode) {
                    alert.parentNode.removeChild(alert);
                }
            }, 5000);
        }
    }
}

// Ініціалізація при завантаженні сторінки
document.addEventListener('DOMContentLoaded', () => {
    window.reportsManager = new ReportsManager();
});

// Допоміжні функції для форматування чисел
window.formatNumber = (num) => {
    return new Intl.NumberFormat('uk-UA').format(num);
};

window.formatCurrency = (amount) => {
    if (!amount) return '0 ₴';
    return new Intl.NumberFormat('uk-UA', {
        style: 'currency',
        currency: 'UAH',
        minimumFractionDigits: 0
    }).format(amount);
};
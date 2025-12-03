// Модуль розширеного пошуку для адміністративної панелі
class AdminSearchManager {
    constructor() {
        this.initializeElements();
        this.attachEventListeners();
        this.loadFiltersFromUrl();
    }

    initializeElements() {
        // Форма пошуку
        this.searchForm = document.getElementById('admin-search-form');
        this.searchInput = document.getElementById('search-text');
        this.clearButton = document.getElementById('clear-filters');

        // Фільтри
        this.categorySelect = document.getElementById('category-filter');
        this.periodSelect = document.getElementById('period-filter');
        this.availableFilter = document.getElementById('available-filter');
        this.featuredFilter = document.getElementById('featured-filter');
        this.minPriceInput = document.getElementById('min-price');
        this.maxPriceInput = document.getElementById('max-price');
        this.minRatingInput = document.getElementById('min-rating');
        this.maxRatingInput = document.getElementById('max-rating');

        // Таблиця результатів
        this.resultsTable = document.getElementById('exhibits-table');
        this.tableBody = document.getElementById('exhibits-tbody');
        this.loadingIndicator = document.getElementById('loading-indicator');

        // Експорт
        this.exportCsvButton = document.getElementById('export-csv');
        this.exportJsonButton = document.getElementById('export-json');

        // Пагінація
        this.pagination = document.getElementById('pagination');

        // Статистика
        this.statsContainer = document.getElementById('search-stats');
    }

    attachEventListeners() {
        // Пошук при вводі тексту (debounce)
        let searchTimeout;
        this.searchInput?.addEventListener('input', () => {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(() => this.performSearch(), 500);
        });

        // Зміни фільтрів
        this.categorySelect?.addEventListener('change', () => this.performSearch());
        this.periodSelect?.addEventListener('change', () => this.performSearch());
        this.availableFilter?.addEventListener('change', () => this.performSearch());
        this.featuredFilter?.addEventListener('change', () => this.performSearch());

        // Цінові фільтри (debounce)
        this.minPriceInput?.addEventListener('input', () => {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(() => this.performSearch(), 300);
        });

        this.maxPriceInput?.addEventListener('input', () => {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(() => this.performSearch(), 300);
        });

        // Фільтри рейтингу (debounce)
        this.minRatingInput?.addEventListener('input', () => {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(() => this.performSearch(), 300);
        });

        this.maxRatingInput?.addEventListener('input', () => {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(() => this.performSearch(), 300);
        });

        // Очищення фільтрів
        this.clearButton?.addEventListener('click', () => this.clearFilters());

        // Експорт
        this.exportCsvButton?.addEventListener('click', () => this.exportData('csv'));
        this.exportJsonButton?.addEventListener('click', () => this.exportData('json'));

        // Історія браузера
        window.addEventListener('popstate', (e) => {
            if (e.state) {
                this.applyFilters(e.state);
                this.performSearch(false);
            }
        });
    }

    loadFiltersFromUrl() {
        const params = new URLSearchParams(window.location.search);

        if (params.has('searchText')) {
            this.searchInput.value = params.get('searchText');
        }
        if (params.has('category')) {
            this.categorySelect.value = params.get('category');
        }
        if (params.has('period')) {
            this.periodSelect.value = params.get('period');
        }
        if (params.has('available')) {
            this.availableFilter.value = params.get('available');
        }
        if (params.has('featured')) {
            this.featuredFilter.value = params.get('featured');
        }
        if (params.has('minPrice')) {
            this.minPriceInput.value = params.get('minPrice');
        }
        if (params.has('maxPrice')) {
            this.maxPriceInput.value = params.get('maxPrice');
        }
        if (params.has('minRating')) {
            this.minRatingInput.value = params.get('minRating');
        }
        if (params.has('maxRating')) {
            this.maxRatingInput.value = params.get('maxRating');
        }
    }

    getCurrentFilters() {
        return {
            searchText: this.searchInput?.value || '',
            category: this.categorySelect?.value || '',
            period: this.periodSelect?.value || '',
            available: this.availableFilter?.value || '',
            featured: this.featuredFilter?.value || '',
            minPrice: this.minPriceInput?.value || '',
            maxPrice: this.maxPriceInput?.value || '',
            minRating: this.minRatingInput?.value || '',
            maxRating: this.maxRatingInput?.value || ''
        };
    }

    updateUrl(filters) {
        const params = new URLSearchParams();

        Object.entries(filters).forEach(([key, value]) => {
            if (value) {
                params.set(key, value);
            }
        });

        const newUrl = `${window.location.pathname}?${params.toString()}`;
        window.history.pushState(filters, '', newUrl);
    }

    async performSearch(updateUrl = true) {
        this.showLoading();

        const filters = this.getCurrentFilters();

        if (updateUrl) {
            this.updateUrl(filters);
        }

        try {
            const params = new URLSearchParams();
            Object.entries(filters).forEach(([key, value]) => {
                if (value) {
                    params.set(key, value);
                }
            });

            const response = await fetch(`/admin?${params.toString()}`);
            const html = await response.text();

            // Оновлюємо таблицю без перезавантаження сторінки
            const parser = new DOMParser();
            const doc = parser.parseFromString(html, 'text/html');
            const newTableBody = doc.getElementById('exhibits-tbody');

            if (newTableBody && this.tableBody) {
                this.tableBody.innerHTML = newTableBody.innerHTML;
                this.attachRowEventListeners();
                this.updateStats(doc);
            }

        } catch (error) {
            console.error('Помилка пошуку:', error);
            this.showError('Помилка при виконанні пошуку');
        } finally {
            this.hideLoading();
        }
    }

    attachRowEventListeners() {
        // Обробники для кнопок дій в таблиці
        document.querySelectorAll('[data-action="edit"]').forEach(button => {
            button.addEventListener('click', (e) => {
                const id = e.target.closest('button').dataset.id;
                window.location.href = `/admin/edit/${id}`;
            });
        });

        document.querySelectorAll('[data-action="delete"]').forEach(button => {
            button.addEventListener('click', async (e) => {
                const id = e.target.closest('button').dataset.id;
                if (confirm('Ви впевнені, що хочете видалити цей експонат?')) {
                    await this.deleteExhibit(id);
                }
            });
        });
    }

    async deleteExhibit(id) {
        try {
            const response = await fetch(`/admin/delete/${id}`, {
                method: 'POST',
                headers: {
                    'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
                }
            });

            if (response.ok) {
                this.performSearch();
            } else {
                throw new Error('Помилка видалення');
            }
        } catch (error) {
            console.error('Помилка видалення:', error);
            this.showError('Помилка при видаленні експоната');
        }
    }

    clearFilters() {
        this.searchInput.value = '';
        this.categorySelect.value = '';
        this.periodSelect.value = '';
        this.availableFilter.value = '';
        this.featuredFilter.value = '';
        this.minPriceInput.value = '';
        this.maxPriceInput.value = '';
        this.minRatingInput.value = '';
        this.maxRatingInput.value = '';

        this.performSearch();
    }

    async exportData(format) {
        const filters = this.getCurrentFilters();
        const params = new URLSearchParams({ ...filters, format });

        try {
            const response = await fetch(`/admin/api/export-exhibits?${params.toString()}`);

            if (response.ok) {
                const blob = await response.blob();
                const url = window.URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = url;
                a.download = `exhibits_export_${new Date().toISOString().split('T')[0]}.${format}`;
                document.body.appendChild(a);
                a.click();
                window.URL.revokeObjectURL(url);
                document.body.removeChild(a);
            } else {
                throw new Error('Помилка експорту');
            }
        } catch (error) {
            console.error('Помилка експорту:', error);
            this.showError('Помилка при експорті даних');
        }
    }

    updateStats(doc) {
        const statsElement = doc.getElementById('results-count');
        if (statsElement && this.statsContainer) {
            this.statsContainer.innerHTML = statsElement.innerHTML;
        }
    }

    showLoading() {
        if (this.loadingIndicator) {
            this.loadingIndicator.style.display = 'block';
        }
        if (this.tableBody) {
            this.tableBody.style.opacity = '0.5';
        }
    }

    hideLoading() {
        if (this.loadingIndicator) {
            this.loadingIndicator.style.display = 'none';
        }
        if (this.tableBody) {
            this.tableBody.style.opacity = '1';
        }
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

            // Автоматичне приховання через 5 секунд
            setTimeout(() => {
                if (alert.parentNode) {
                    alert.parentNode.removeChild(alert);
                }
            }, 5000);
        }
    }

    applyFilters(filters) {
        this.searchInput.value = filters.searchText || '';
        this.categorySelect.value = filters.category || '';
        this.periodSelect.value = filters.period || '';
        this.availableFilter.value = filters.available || '';
        this.featuredFilter.value = filters.featured || '';
        this.minPriceInput.value = filters.minPrice || '';
        this.maxPriceInput.value = filters.maxPrice || '';
        this.minRatingInput.value = filters.minRating || '';
        this.maxRatingInput.value = filters.maxRating || '';
    }
}

// Ініціалізація при завантаженні сторінки
document.addEventListener('DOMContentLoaded', () => {
    window.adminSearchManager = new AdminSearchManager();
});

// Допоміжні функції для форматування
window.formatPrice = (price) => {
    if (!price) return 'Безкоштовно';
    return new Intl.NumberFormat('uk-UA', {
        style: 'currency',
        currency: 'UAH',
        minimumFractionDigits: 0
    }).format(price);
};

window.formatDate = (dateString) => {
    if (!dateString) return '';
    const date = new Date(dateString);
    return date.toLocaleDateString('uk-UA');
};

window.formatRating = (rating) => {
    if (!rating) return '0.0';
    return parseFloat(rating).toFixed(1);
};

// Функція для швидкого фільтрування по категоріях
window.quickFilter = (category) => {
    if (window.adminSearchManager) {
        window.adminSearchManager.categorySelect.value = category;
        window.adminSearchManager.performSearch();
    }
};
(function () {
    if (!document.getElementById('adminCharts')) return;

    fetch('/Admin/Dashboard/ChartData')
        .then(r => r.json())
        .then(data => {
            const revCtx = document.getElementById('revenueChart');
            if (revCtx) {
                new Chart(revCtx, {
                    type: 'line',
                    data: {
                        labels: data.labels,
                        datasets: [{
                            label: 'Doanh thu (đ)',
                            data: data.revenueSeries,
                            borderColor: '#2563eb',
                            backgroundColor: 'rgba(37,99,235,0.1)',
                            fill: true,
                            tension: 0.3
                        }]
                    },
                    options: { responsive: true, maintainAspectRatio: false }
                });
            }

            const statusCtx = document.getElementById('statusChart');
            if (statusCtx) {
                new Chart(statusCtx, {
                    type: 'doughnut',
                    data: {
                        labels: data.statusLabels,
                        datasets: [{ data: data.statusCounts, backgroundColor: ['#f59e0b','#3b82f6','#22c55e','#94a3b8'] }]
                    },
                    options: { responsive: true, maintainAspectRatio: false }
                });
            }

            const topCtx = document.getElementById('topProductsChart');
            if (topCtx) {
                new Chart(topCtx, {
                    type: 'bar',
                    data: {
                        labels: data.topProductLabels,
                        datasets: [{ label: 'Số lượng bán', data: data.topProductQty, backgroundColor: '#2563eb' }]
                    },
                    options: { indexAxis: 'y', responsive: true, maintainAspectRatio: false }
                });
            }

            const catCtx = document.getElementById('categoryChart');
            if (catCtx) {
                new Chart(catCtx, {
                    type: 'pie',
                    data: {
                        labels: data.categoryLabels,
                        datasets: [{ data: data.categoryRevenue, backgroundColor: ['#2563eb','#7c3aed','#0891b2','#ea580c','#16a34a','#db2777','#ca8a04','#64748b'] }]
                    },
                    options: { responsive: true, maintainAspectRatio: false }
                });
            }
        })
        .catch(console.error);
})();
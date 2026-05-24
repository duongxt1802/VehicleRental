// Navbar scroll effect
window.addEventListener('scroll', () => {
    const nav = document.getElementById('mainNav');
    if (nav) nav.classList.toggle('scrolled', window.scrollY > 50);
});

// Auto-dismiss alerts
document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('.alert.fade.show').forEach(alert => {
        setTimeout(() => {
            const bsAlert = new bootstrap.Alert(alert);
            bsAlert.close();
        }, 4000);
    });
});

// Price calculator
function calcBookingPrice() {
    const start = document.getElementById('StartDate')?.value;
    const end = document.getElementById('EndDate')?.value;
    const pricePerDay = parseFloat(document.getElementById('pricePerDay')?.value || 0);
    
    if (start && end && pricePerDay) {
        const days = Math.max(1, Math.ceil((new Date(end) - new Date(start)) / 86400000));
        const base = days * pricePerDay;
        
        if (document.getElementById('calcDays')) document.getElementById('calcDays').textContent = days;
        if (document.getElementById('calcBase')) document.getElementById('calcBase').textContent = formatVND(base);
        if (document.getElementById('totalDays')) document.getElementById('totalDays').value = days;
    }
}

function formatVND(n) {
    return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(n);
}

document.getElementById('StartDate')?.addEventListener('change', calcBookingPrice);
document.getElementById('EndDate')?.addEventListener('change', calcBookingPrice);

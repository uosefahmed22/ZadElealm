document.addEventListener('DOMContentLoaded', function() {
    const searchInput = document.getElementById('searchUsers');
    const roleFilter = document.getElementById('roleFilter');
    const statusFilter = document.getElementById('statusFilter');
    const confirmedFilter = document.getElementById('confirmedFilter');

    function applyFilters() {
        const searchTerm = searchInput.value.trim().toLocaleLowerCase('ar');
        const selectedRole = roleFilter.value.toLowerCase();
        const selectedStatus = statusFilter.value.toLowerCase();
        const selectedConfirmed = confirmedFilter.value.toLowerCase();
        const rows = document.querySelectorAll('[data-user-row]');

        rows.forEach(row => {
            const searchMatch = !searchTerm || row.textContent.toLocaleLowerCase('ar').includes(searchTerm);
            const roleMatch = !selectedRole || row.dataset.roles.includes(selectedRole);
            const statusMatch = !selectedStatus || row.dataset.status === selectedStatus;
            const confirmedMatch = !selectedConfirmed || row.dataset.confirmed === selectedConfirmed;

            row.hidden = !(searchMatch && roleMatch && statusMatch && confirmedMatch);
        });
    }

    searchInput.addEventListener('input', applyFilters);
    roleFilter.addEventListener('change', applyFilters);
    statusFilter.addEventListener('change', applyFilters);
    confirmedFilter.addEventListener('change', applyFilters);
});

function editUser(userId) {
    window.location.href = `/User/Edit/${userId}`;
}

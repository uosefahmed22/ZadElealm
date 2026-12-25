$(document).ready(function () {
    // Initialize tooltips
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'))
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl)
    });

    function filterTable() {
        const searchText = $('#searchInput').val().toLowerCase();
        let visibleRows = 0;

        $('#categoriesTable tbody tr').each(function () {
            const $row = $(this);
            const name = $row.find('td:eq(1)').text().toLowerCase();
            const description = $row.find('td:eq(2)').text().toLowerCase();

            if (name.includes(searchText) || description.includes(searchText)) {
                $row.show();
                visibleRows++;
            } else {
                $row.hide();
            }
        });

        // Toggle visibility of table and no results message
        if (visibleRows === 0) {
            $('#categoriesTable').hide();
            $('#noResults').show();
        } else {
            $('#categoriesTable').show();
            $('#noResults').hide();
        }
    }

    // Search input event handler
    $('#searchInput').on('keyup', filterTable);

    // Reset search
    $('#resetSearch').click(function() {
        $('#searchInput').val('');
        filterTable();
    });
});

// Image preview function
function showImagePreview(imageUrl) {
    $('#previewImage').attr('src', imageUrl);
    $('#imagePreviewModal').modal('show');
}

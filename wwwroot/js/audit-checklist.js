$(function () {
    let answeredCount = $('.status-select').filter(function () {
        return $(this).val() !== 'Unknown';
    }).length;

    function updateProgress() {
        const pct = totalItems > 0 ? Math.round(answeredCount / totalItems * 100 * 10) / 10 : 0;
        $('#main-progress-bar').css('width', pct + '%').text(pct + '%');
        $('#progress-text').text(answeredCount + ' / ' + totalItems + ' items answered');
    }

    let saveTimer = null;

    function saveResult(resultId, status, notes) {
        return $.ajax({
            url: '/api/auditapi/update-result',
            method: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ resultId: resultId, status: status, notes: notes }),
            headers: { 'RequestVerificationToken': typeof antiforgeryToken !== 'undefined' ? antiforgeryToken : '' }
        });
    }

    $(document).on('change', '.status-select', function () {
        const $select = $(this);
        const resultId = parseInt($select.data('result-id'));
        const status = $select.val();
        const $item = $select.closest('.audit-item');
        const notes = $item.find('.notes-input').val();
        const prevStatus = $item.data('status');

        $select.removeClass('status-unknown status-valid status-notvalid status-notapplicable');
        $select.addClass('status-' + status.toLowerCase());
        $item.attr('data-status', status);

        if (prevStatus === 'Unknown' && status !== 'Unknown') answeredCount++;
        else if (prevStatus !== 'Unknown' && status === 'Unknown') answeredCount--;

        updateProgress();

        saveResult(resultId, status, notes).then(() => {
            showToast('Saved', 'success');
        }).catch(() => {
            showToast('Save failed', 'error');
        });
    });

    $(document).on('input', '.notes-input', function () {
        const $input = $(this);
        const resultId = parseInt($input.data('result-id'));
        const $item = $input.closest('.audit-item');
        const status = $item.find('.status-select').val();

        clearTimeout(saveTimer);
        saveTimer = setTimeout(() => {
            saveResult(resultId, status, $input.val()).then(() => {
                showToast('Notes saved', 'success');
            });
        }, 1200);
    });

    // Filtering
    function applyFilters() {
        const search = $('#search-input').val().toLowerCase().trim();
        const catId = $('#filter-category').val();
        const status = $('#filter-status').val();
        let visibleCount = 0;

        $('.audit-item').each(function () {
            const $item = $(this);
            const code = $item.data('code') || '';
            const desc = $item.data('desc') || '';
            const itemStatus = $item.data('status') || '';
            const itemCat = String($item.data('category') || '');

            const matchSearch = !search || code.includes(search) || desc.includes(search);
            const matchCat = !catId || itemCat === catId;
            const matchStatus = !status || itemStatus === status;

            const visible = matchSearch && matchCat && matchStatus;
            $item.toggle(visible);
            if (visible) visibleCount++;
        });

        // Show/hide category/subcategory headers if all items hidden
        $('.category-group').each(function () {
            const visible = $(this).find('.audit-item:visible').length > 0;
            $(this).toggle(visible);
        });

        $('.subcategory-group').each(function () {
            const visible = $(this).find('.audit-item:visible').length > 0;
            $(this).toggle(visible);
        });

        $('#no-results').toggleClass('d-none', visibleCount > 0);
    }

    $('#search-input').on('input', applyFilters);
    $('#filter-category, #filter-status').on('change', applyFilters);

    $('#clear-filters').on('click', function () {
        $('#search-input').val('');
        $('#filter-category').val('');
        $('#filter-status').val('');
        applyFilters();
    });
});

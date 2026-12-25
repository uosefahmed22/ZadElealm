document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('quizForm');
    const list = document.getElementById('questions');
    const template = document.getElementById('questionTemplate');
    const count = document.getElementById('questionCount');
    const addButton = document.getElementById('addQuestion');
    const target = Number(form.dataset.target);
    let nextIndex = list.children.length;
    const courseForm = document.getElementById('courseForm');
    let hasUnsavedChanges = false;
    let hasUnsavedCourse = false;

    const refresh = () => {
        count.textContent = list.children.length.toLocaleString('ar-EG');
        addButton.hidden = list.children.length >= target;
    };

    addButton.addEventListener('click', () => {
        // Each card has its own number. The server reads the cards in page order, so gaps do not matter.
        list.insertAdjacentHTML('beforeend', template.innerHTML.replaceAll('NEW', String(nextIndex++)));
        hasUnsavedChanges = true;
        refresh();
        list.lastElementChild.querySelector('textarea').focus();
    });

    list.addEventListener('click', event => {
        const card = event.target.closest('[data-remove-question]')?.closest('li');
        if (!card) return;
        if (card.querySelector('textarea').value.trim() && !confirm('هل تريد حذف هذا السؤال؟')) return;
        card.remove();
        hasUnsavedChanges = true;
        refresh();
    });

    form.addEventListener('input', () => { hasUnsavedChanges = true; });
    courseForm.addEventListener('input', () => { hasUnsavedCourse = true; });

    // The page holds two forms, and sending one drops what was typed in the other.
    const mayDrop = (isUnsaved, name) => !isUnsaved || confirm(`لم تحفظ تعديلاتك في ${name}، وستضيع إذا تابعت. هل تريد المتابعة؟`);

    // Heard at the document, after the course form's own validation had its say.
    document.addEventListener('submit', event => {
        if (event.target !== courseForm || event.defaultPrevented) return;
        if (mayDrop(hasUnsavedChanges, 'الاختبار')) hasUnsavedChanges = hasUnsavedCourse = false;
        else event.preventDefault();
    });

    form.addEventListener('submit', event => {
        const button = event.submitter;
        if (!mayDrop(hasUnsavedCourse, 'بيانات الكورس')) {
            event.preventDefault();
            return;
        }
        if (button?.dataset.confirm && !confirm(button.dataset.confirm)) {
            event.preventDefault();
            return;
        }

        hasUnsavedChanges = hasUnsavedCourse = false;
        // A second click would ask the AI, or publish, twice.
        form.querySelectorAll('button').forEach(item => { item.disabled = true; });
        if (button?.dataset.busy) button.textContent = button.dataset.busy;
    });

    window.addEventListener('beforeunload', event => {
        if (hasUnsavedChanges || hasUnsavedCourse) event.preventDefault();
    });

    // Going back shows the page as it was left, with its buttons still off.
    window.addEventListener('pageshow', event => { if (event.persisted) location.reload(); });

    refresh();

    // The browser's own smooth scroll to the quiz is cut short on phones while the page is still loading.
    if (location.hash === '#quiz')
        window.addEventListener('load', () => document.getElementById('quiz').scrollIntoView({ behavior: 'instant' }));

    const firstStep = form.querySelector('[data-start="now"]');
    if (firstStep) form.requestSubmit(firstStep);
});

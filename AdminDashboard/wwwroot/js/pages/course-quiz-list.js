document.getElementById('removeQuizzes')?.addEventListener('submit', event => {
    const count = event.target.querySelectorAll('[name="quizIds"]:checked').length;
    if (count && !confirm(`ستختفي الاختبارات المحددة من الموقع، وعددها ${count.toLocaleString('ar-EG')}. هل تريد المتابعة؟`))
        event.preventDefault();
});

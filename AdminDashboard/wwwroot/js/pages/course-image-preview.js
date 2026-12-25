document.getElementById('courseImageInput')?.addEventListener('change', event => {
    const file = event.target.files?.[0];
    if (!file) return;
    const preview = document.getElementById('courseImagePreview');
    preview.innerHTML = `<img src="${URL.createObjectURL(file)}" alt="معاينة الصورة الجديدة" />`;
});

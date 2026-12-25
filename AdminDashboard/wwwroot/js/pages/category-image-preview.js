function previewImage(event) {
    var preview = document.getElementById('preview');
    var previewDiv = document.getElementById('imagePreview');
    var file = event.target.files[0];
    var reader = new FileReader();

    reader.onload = function() {
        preview.src = reader.result;
        previewDiv.classList.remove('d-none');
    }

    if (file) {
        reader.readAsDataURL(file);
    }
}

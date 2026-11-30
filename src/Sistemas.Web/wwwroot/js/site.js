// Filtro rápido de filas: <input data-filtro="#idTabla"> oculta las filas que no contienen el texto.
document.addEventListener('input', e => {
    const sel = e.target.dataset?.filtro;
    if (!sel) return;
    const q = e.target.value.trim().toLowerCase();
    document.querySelectorAll(`${sel} tbody tr`).forEach(tr => {
        tr.hidden = q.length > 0 && !tr.textContent.toLowerCase().includes(q);
    });
});

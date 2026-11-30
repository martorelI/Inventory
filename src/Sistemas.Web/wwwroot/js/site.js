// Minúsculas y sin acentos, igual que la búsqueda del servidor: "lopez" encuentra "López".
function normalizar(texto) {
    return (texto || '').normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().trim();
}

// Filtro rápido de filas: <input data-filtro="#idTabla"> oculta las filas que no contienen el texto.
document.addEventListener('input', e => {
    const sel = e.target.dataset?.filtro;
    if (!sel) return;
    const q = normalizar(e.target.value);
    document.querySelectorAll(`${sel} tbody tr`).forEach(tr => {
        tr.hidden = q.length > 0 && !normalizar(tr.textContent).includes(q);
    });
});

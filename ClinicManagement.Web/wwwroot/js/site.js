// Keep Razor's indexed collection names continuous as new medicine lines are added.
document.querySelector("#add-medicine")?.addEventListener("click", () => {
    const lines = document.querySelector("#medicines");
    const next = lines.children.length;
    const row = lines.firstElementChild.cloneNode(true);
    row.querySelectorAll("input").forEach(field => {
        field.name = field.name.replace(/\[\d+\]/, "[" + next + "]");
        field.id = field.id.replace(/_\d+__/, "_" + next + "__");
        field.value = "";
        field.removeAttribute("value");
    });
    lines.append(row);
    row.querySelector("input").focus();
});


// Reuse the table headings as mobile labels, including rows with merged action cells.
for (const table of document.querySelectorAll(".table-responsive table")) {
    const headings = Array.from(table.tHead.rows[0].cells, cell => cell.textContent.trim());
    for (const row of table.tBodies[0].rows) {
        let index = 0;
        for (const cell of row.cells) {
            const label = headings[index];
            if (label) cell.dataset.label = label;
            index += cell.colSpan;
        }
    }
    table.classList.add("stacked");
}

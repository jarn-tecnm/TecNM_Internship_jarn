# Finanzas y productos

Contrato: [10. Finanzas y productos](../../../TecNM_Research_Backend_v1/Docs/Specs/10-Finanzas-productos.md).

## Finanzas del proyecto

En `/proyectos/:id/finanzas`, mostrar resumen GET `/projects/{id}/financial-summary` y las colecciones de partidas y fuentes. Separar presupuesto, montos solicitados, aprobados, recibidos y gastos. Mostrar importes junto con la moneda del proyecto devuelta por la API. Las listas aplican los filtros que acepte cada colección, incluidos tipo de producto y rango de producción en la sección de productos.

- **Partidas:** administrar `/projects/{projectId}/budget-items`. Capturar rubro, descripción y campos de importe/cantidad definidos por el contrato.
- **Financiamiento:** administrar `/projects/{projectId}/funding`. Mostrar fuente e importes como valores independientes. Aplicar D07 y la validación del servidor para diferencias entre montos.
- **Gastos:** abrir gastos desde su partida mediante `/budget-items/{budgetItemId}/expenses`. Seleccionar financiamiento únicamente entre referencias del mismo proyecto admitidas. Registrar un importe positivo. Tras una mutación, recargar colección y resumen.
- **Soportes, convenios y comprobantes:** cargar y asociar mediante el contrato V a su propietario. Las colecciones se consultan y modifican dentro del proyecto autorizado.

## Productos y autorías

En `/proyectos/:id/productos`, usar `/projects/{projectId}/outputs` para listar y registrar productos del proyecto y antecedentes conforme al contrato. En detalle mostrar tipo, datos bibliográficos, documentos y autorías en el orden devuelto. Administrar autores desde `/outputs/{outputId}/authors` con referencias admitidas por el contrato y validación de duplicados. La consulta pública de un producto se realiza desde su proyección publicada.

## Aceptación

- Registrar partida, fuente y gasto del mismo proyecto y comprobar que los totales se actualizan sin duplicarse. Rechazar monto inválido y referencia cruzada conservando el formulario.
- Adjuntar comprobante y descargarlo con el ámbito correcto. No mostrar finanzas ni comprobantes a quien solo tiene derecho a consultar la ficha pública.
- Registrar producto y autorías, recargar y verificar su orden, documentos e historial según contrato. Un producto que no cumpla las reglas de publicación permanece fuera de la consulta pública.

# Plan de calidad del punto de venta

## Atributos y metas

| Atributo | Medición | Meta |
| --- | --- | --- |
| Adecuación funcional | Casos de registro, catálogo, validación y pago aprobados | Todos los casos funcionales definidos |
| Seguridad | Acceso a ventas sin sesión, gestión de productos como vendedor y consulta de ventas ajenas | Cero accesos indebidos en los casos probados |
| Usabilidad | Inspección de formularios a 1280 y 390 píxeles de ancho y evaluación de una venta con dos personas | Formularios utilizables en ambos tamaños y dos personas completan la tarea |
| Mantenibilidad | Compilación y ejecución de los casos de regresión después de los cambios | Compilación correcta y todos los casos aprobados |

## Controles por etapa

| Etapa | Control | Evidencia |
| --- | --- | --- |
| Requisitos | Revisar que el alcance cubra catálogo, venta y perfiles | Alcance y reglas descritos en el README. Validación con la organización pendiente |
| Diseño | Revisar relaciones y permisos para conservar historial y separar funciones | Modelo en el README y relaciones declaradas en `Data/VentasDb.cs`. Prototipo aprobado pendiente |
| Codificación | Compilar el proyecto y separar controladores, vistas y reglas de venta | Comando `dotnet build` y código fuente |
| Pruebas | Ejecutar casos funcionales y de permisos con SQLite independiente | `Pruebas/Program.cs` y resultados en `Evidencias/` al completar la ejecución |
| Puesta en marcha | Abrir la aplicación y comprobar el flujo de venta en el servidor local | Capturas de la aplicación. Verificación de publicación pendiente |
| Mantenimiento | Volver a ejecutar los casos con una base nueva tras cada cambio | Instrucciones de repetición en el README |

Las capturas a 390 píxeles documentan la vista móvil. La evaluación con personas y el registro de sus observaciones requieren una sesión real con usuarios.

## Defecto corregido

| Código | Caso | Resultado inicial | Causa | Corrección y nueva prueba |
| --- | --- | --- | --- | --- |
| D-01 | CP-05 | Error HTTP 500 al abrir el formulario de producto | La cultura del sistema interpretaba de otro modo el separador decimal del rango de precios | Se configuró la cultura de los campos numéricos para el formato HTML. CP-05 aprobó el alta con precio de Bs 4.50 y la edición del stock |
| D-02 | CP-07 | Aparecía un error en inglés al añadir un producto antes de elegir el cliente | El formulario intentaba convertir la opción vacía del cliente a un entero obligatorio | El cliente puede quedar vacío mientras se arma el carrito. Se exige al registrar la venta. CP-07 confirma que añadir antes de elegirlo no muestra un error |

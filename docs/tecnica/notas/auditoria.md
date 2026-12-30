---
id: nota-auditoria
tipo: nota
orden: 1
titulo: Alcance de la primera auditoría
fecha: 2026-12-29
---
Base de la versión 1.0 de esta documentación.

- Se leyó todo el código de producción, la escena, los niveles, la paleta, los tiempos, las acciones de entrada y los paquetes.
- De los tests se revisaron los nombres, la cantidad y qué clases mencionan, no cada comprobación.
- De `docs/specs/` se leyeron las decisiones y los índices. Las specs siguen siendo la fuente para las reglas numeradas.
- No se abrió Unity, no se corrieron los tests ni se jugó. Lo que depende de verlo en marcha no está afirmado, o lleva la etiqueta {D}.

---
id: nota-divergencias
tipo: nota
orden: 2
titulo: Diferencias entre docs/mapa.md y el código
fecha: 2026-12-29
---
Encontradas durante la auditoría. No se corrigió `docs/mapa.md`.

- Dice que confirmar es una acción del mapa `Player`. La ayuda del campo {{InputSystemReader._confirmAction}} pide `UI/Submit`.
- La sección de rendimiento conserva cifras de la reserva de texto anterior (9.072). El código actual reserva 96 × 27 × {{AsciiRenderer.ReservedPerCharacter|4}} = 10.368, como dice el propio mapa más abajo.

---
id: nota-diseno
tipo: nota
orden: 3
titulo: Por qué esta documentación está hecha así
fecha: 2026-12-29
---
- **Un solo HTML con todo adentro.** Un navegador no deja leer archivos vecinos al abrir con doble clic, así que los datos van incluidos. Funciona sin servidor ni conexión.
- **Referencias por nombre y no por línea.** Una explicación cita `GameLoop.Step`; la línea se busca al generar. Agregar código arriba no rompe nada.
- **Revisión pendiente en lugar de reescritura.** El generador puede saber que cambió el código citado, no si la explicación sigue siendo cierta. Por eso marca y espera a una persona.
- **Sin dependencias.** Solo Node. No hay `npm install`, ni librerías que mantener.
- **Un lector propio de C#.** Alcanza con el estilo de este proyecto. Un compilador real daría más precisión, a cambio de sumar una dependencia pesada.

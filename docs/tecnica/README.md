# Documentación técnica de ViboraASCII

Abrí [`index.html`](index.html) con doble clic. Es un solo archivo: no necesita servidor, conexión ni instalar nada.

Para regenerarla hace falta [Node.js](https://nodejs.org) (probada con la versión 24). No tiene dependencias ni `npm install`.

## Las tres partes

| Parte | Dónde | Qué es |
|---|---|---|
| Código del juego | `Assets/`, `Packages/`, `ProjectSettings/` | La fuente de verdad. El generador solo lo lee |
| Base de documentación | `conocimiento/` y `notas/` | Lo que escribe una persona: explicaciones, diagramas, decisiones |
| Presentación | `index.html` | Se genera. No se edita a mano |

`herramientas/` tiene el generador, `plantilla/` el diseño, y `estado.json` recuerda qué código tenía a la vista cada explicación cuando se la revisó.

## Actualizar después de cambiar el código

Es manual: nada corre solo. Los comandos se ejecutan desde la raíz del repositorio.

1. **Mirar qué cambió.** No escribe nada.

   ```
   node docs/tecnica/herramientas/doc.mjs revisar
   ```

   Lista archivos, clases, métodos y dependencias nuevos, quitados o modificados; las explicaciones que citan código que cambió; las clases sin explicar; y las referencias rotas. Termina con código 1 si hay algo pendiente.

2. **Corregir las explicaciones** marcadas, en `conocimiento/`. Si al leerlas siguen siendo ciertas, no hay nada que editar.

3. **Regenerar el HTML.**

   ```
   node docs/tecnica/herramientas/doc.mjs generar
   ```

4. **Confirmar lo que revisaste**, con el id que mostró el paso 1. Hasta entonces esas páginas llevan un aviso.

   ```
   node docs/tecnica/herramientas/doc.mjs confirmar partida flujo-paso
   ```

   `--todo` confirma todas. Usalo solo si las leíste todas.

5. **Validar.**

   ```
   node docs/tecnica/herramientas/doc.mjs validar
   ```

Si cambiaste las herramientas, corré además `doc.mjs probar`: ensaya la actualización completa sobre una copia temporal.

Si escribiste algo nuevo, subí `version` en `conocimiento/meta.json`. La revisión se cuenta sola.

### Qué puede perderse

Nada de lo escrito a mano: el generador solo escribe `index.html` y `estado.json`. Si una explicación que existía desaparece, `generar` se niega a seguir. Si la borraste a propósito, repetí con `--aceptar-bajas`.

### Con Claude Code

> Actualizá la documentación técnica siguiendo docs/tecnica/README.md. Corré `revisar`, leé el código de cada explicación marcada, corregí solo lo que dejó de ser cierto en `conocimiento/`, explicá las clases nuevas, generá, confirmá únicamente lo que verificaste y validá. No toques el código del juego ni `notas/`.

## Escribir

Cada explicación es un bloque con encabezado dentro de un `.md` de `conocimiento/`. Un archivo puede tener varios.

```
---
id: comida
tipo: sistema
orden: 6
titulo: Aparición de manzanas
capa: Core
clases: IFoodSpawner, FoodSpawner
palabras: azar semilla
resumen: Una oración.
recibe: Qué le llega.
entrega: Qué produce.
---
## Qué es
...
```

`tipo` puede ser `sistema`, `patron` (con `clase`: patron, principio, convencion o mejora), `flujo`, `seccion` o `nota` (con `fecha`, en `notas/`). Toda clase de producción tiene que figurar en el campo `clases` de un sistema: si no, sale en «Sin explicar».

| Se escribe | Resultado |
|---|---|
| `{{GameLoop.Step}}` | Enlace al método, con su línea actual. **Queda vigilado**: si cambia, se marca la explicación |
| `{{GameLoop.Step\|un paso}}` | Lo mismo, con otro texto |
| `{{archivo:docs/bugs.md#B01}}` | Enlace a un archivo y a la línea donde aparece ese texto |
| `[[niveles]]`, `[[datos#los-estados-de-la-sesion]]` | Enlace a otra explicación |
| `{C}` `{D}` `{I}` `{R}` | Confirmado, declarado por el proyecto, inferido, recomendación |
| `::codigo GameLoop.Step` | El código del método. Acepta `desde="..."` y `hasta="..."` |
| `::auto niveles` | Una tabla generada |
| `::secuencia Título` … `::fin` | Diagrama. Cada paso es `A.metodo -> B.metodo : texto`, y se comprueba que A nombre a B. `~>` es una llamada por evento, sin comprobar |
| `::grafo Título` … `::fin` | Nodos y flechas. Hay ejemplos en `sistemas/presentacion.md` |

No escribas números de línea: se calculan. Nombrá las clases y los métodos.

## Límites

- El lector de C# es léxico. No distingue sobrecargas ni sabe qué clase concreta hay detrás de una interfaz.
- Se vigila el código **citado**. Si cambia el comportamiento de algo que la explicación no nombra, no se entera.
- `validar` comprueba que las referencias existan, no que lo escrito sea cierto. Eso lo revisa una persona.
- Los flujos comprueban que un método nombre al otro, no el orden en que ocurre en ejecución.

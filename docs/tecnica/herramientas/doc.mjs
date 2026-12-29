#!/usr/bin/env node
// Documentación técnica de ViboraASCII. Uso: node docs/tecnica/herramientas/doc.mjs <comando>
//
//   generar              escanea el código y rehace index.html y estado.json
//   revisar              compara sin escribir nada; sale con 1 si hay algo desactualizado
//   confirmar <id...>    da por revisadas esas explicaciones (o --todo)
//   validar              comprueba referencias, enlaces, diagramas y que no haya nada externo
//   probar               prueba el mecanismo completo sobre una copia temporal
//
// Nunca escribe en conocimiento/, en notas/ ni fuera de docs/tecnica/.

import { readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join, resolve, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { escanear } from './escaner.mjs';
import { cargarUnidades, rutaDe } from './conocimiento.mjs';
import { armar } from './paginas.mjs';
import { inventariar, compararInventarios, pendientesDe, guardarUnidades } from './estado.mjs';
import { hash } from './csharp.mjs';
import { esc } from './markdown.mjs';

const AQUI = dirname(fileURLToPath(import.meta.url));
const MAX_HISTORIAL = 30;

const hoyLocal = () => { const d = new Date(); return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; };
const leerJson = (p, si) => (existsSync(p) ? JSON.parse(readFileSync(p, 'utf8')) : si);

function listaCambios(c) {
  return Object.entries(c).map(([k, l]) => `<details ${l.length <= 12 ? 'open' : ''}><summary>${esc(k)} <span class="cuenta">${l.length}</span></summary><ul class="cambios">${l.map((x) => `<li><code>${esc(x)}</code></li>`).join('')}</ul></details>`).join('');
}

function paginaSincronia({ e, estado, pendientes, errores, avisos, unidades }) {
  const p = Object.entries(pendientes), g = e.git, porId = new Map(unidades.map((u) => [u.id, u]));
  const al = !p.length && !errores.length && !avisos.length;
  const fila = (a, b) => `<tr><td>${a}</td><td>${b}</td></tr>`;
  let h = `<div class="aviso ${al ? 'bien' : ''}"><b>${al ? 'Sin pendientes al generar.' : 'Hay cosas para revisar.'}</b> ${al ? 'Todas las explicaciones coinciden con el código que se revisó.' : `${p.length} explicaciones con código que cambió, ${avisos.length} clases sin explicar y ${errores.length} referencias rotas.`} Esta página es una foto del ${estado.generado.fecha}: para saber si el código cambió después, corré <code>node docs/tecnica/herramientas/doc.mjs revisar</code>.</div>`;
  h += `<div class="tabla"><table><tbody>${fila('Versión de la documentación', `${esc(estado.version)}, revisión ${estado.revision}`)}${fila('Última actualización', estado.generado.fecha)}${fila('Versión del juego', esc(e.proyecto.version))}${fila('Commit del juego', g.disponible ? `<code>${g.corto}</code> del ${g.fecha}: ${esc(g.asunto)}${g.sucios.length ? `<br><span class="aviso-t">Con ${g.sucios.length} archivos del juego sin commitear al generar</span>` : ''}` : 'sin datos de git')}${fila('Archivos analizados', `${Object.keys(e.archivos).length} (${Object.keys(e.fuentes).length} scripts de producción, ${e.tests.length} de tests)`)}${fila('Explicaciones escritas', String(unidades.filter((u) => u.tipo !== 'nota').length))}${fila('Notas manuales', String(unidades.filter((u) => u.tipo === 'nota').length))}</tbody></table></div>`;
  if (p.length) h += `<h3>Explicaciones para revisar</h3><ul>${p.map(([id, l]) => `<li><a href="${rutaDe(porId.get(id))}">${esc(porId.get(id).titulo)}</a>: ${l.map((x) => `<code>${esc(x)}</code>`).join(', ')}</li>`).join('')}</ul>`;
  if (avisos.length) h += `<h3>Sin explicar</h3><ul>${avisos.map((a) => `<li>${esc(a)}</li>`).join('')}</ul>`;
  if (errores.length) h += `<h3>Referencias rotas</h3><ul>${errores.map((a) => `<li>${esc(a)}</li>`).join('')}</ul>`;
  h += '<h3>Cambios detectados en cada actualización</h3>';
  h += estado.historial.length ? estado.historial.map((x, i) => `<details class="hist" ${i === 0 ? 'open' : ''}><summary>Revisión ${x.revision} · ${x.fecha}${x.commit ? ` · <code>${esc(x.commit)}</code>` : ''} · ${esc(x.resumen)}</summary>${x.cambios ? listaCambios(x.cambios) : ''}</details>`).join('') : '';
  return h;
}

/** Hace todo el trabajo en memoria. Quien llama decide si escribe. */
export function construir(raiz, { hoy = hoyLocal(), confirmar } = {}) {
  const dir = join(raiz, 'docs/tecnica');
  const e = escanear(raiz);
  const { unidades, errores: erroresCarga } = cargarUnidades(dir);
  const carpetas = leerJson(join(dir, 'conocimiento/carpetas.json'), { carpetas: {}, archivos: {} });
  const metaDoc = leerJson(join(dir, 'conocimiento/meta.json'), { version: '0' });
  const previo = leerJson(join(dir, 'estado.json'), null);
  const errores = [...erroresCarga];
  for (const r of Object.keys(carpetas.archivos)) if (!e.archivos[r]) errores.push(`conocimiento/carpetas.json: "${r}" no existe`);
  const rutas = Object.keys(e.archivos);
  for (const r of Object.keys(carpetas.carpetas)) if (!rutas.some((x) => x.startsWith(`${r}/`))) errores.push(`conocimiento/carpetas.json: la carpeta "${r}" no existe`);

  const inventario = inventariar(e);
  const bajas = previo ? Object.keys(previo.unidades).filter((id) => !unidades.some((u) => u.id === id)) : [];
  const cambios = previo ? compararInventarios(previo.inventario, inventario) : null;
  const plantilla = ['index.html', 'app.css', 'app.js'].map((f) => readFileSync(join(AQUI, '../plantilla', f), 'utf8').replace(/\r\n/g, '\n'));
  const motor = ['csharp', 'escaner', 'markdown', 'diagramas', 'conocimiento', 'paginas', 'doc'].map((f) => readFileSync(join(AQUI, `${f}.mjs`), 'utf8').replace(/\r\n/g, '\n'));

  let estado, pendientes, avisos;
  const res = armar({
    e, unidades, carpetas,
    entrePasadas(k) {
      errores.push(...k.errores);
      avisos = k.avisos;
      const commit = e.git.disponible ? e.git.corto : null;
      const guardadas = guardarUnidades(unidades, previo?.unidades ?? {}, hoy, commit, confirmar);
      pendientes = pendientesDe(unidades, guardadas);
      const huella = hash(JSON.stringify([inventario, unidades.map((u) => [u.id, u.huella]), guardadas, carpetas, metaDoc, plantilla.map(hash), motor.map(hash), e.git.commit, e.git.sucios?.length, avisos, errores]));
      if (previo && previo.huella === huella) estado = previo;
      else {
        const revision = (previo?.revision ?? 0) + 1;
        const nuevas = unidades.filter((u) => previo && !previo.unidades[u.id]).length;
        const editadas = unidades.filter((u) => previo?.unidades[u.id] && previo.unidades[u.id].huella !== u.huella).length;
        const partes = [];
        if (!previo) partes.push('primera versión');
        if (cambios) partes.push('cambió el código');
        if (nuevas) partes.push(`${nuevas} explicaciones nuevas`);
        if (editadas) partes.push(`${editadas} explicaciones editadas`);
        if (bajas.length) partes.push(`${bajas.length} explicaciones quitadas (${bajas.join(', ')})`);
        const revisadas = previo ? unidades.filter((u) => previo.unidades[u.id] && JSON.stringify(previo.unidades[u.id].refs) !== JSON.stringify(guardadas[u.id].refs) && confirmar?.(u.id)).map((u) => u.id) : [];
        if (revisadas.length) partes.push(`revisadas: ${revisadas.join(', ')}`);
        const entrada = { revision, fecha: hoy, commit, resumen: partes.join(', ') || 'cambios de formato o de commit' };
        if (cambios) entrada.cambios = cambios;
        // Las pasadas sin novedades de contenido no llenan el historial.
        const historial = partes.length ? [entrada, ...(previo?.historial ?? [])].slice(0, MAX_HISTORIAL) : previo.historial;
        estado = { formato: 1, version: metaDoc.version, revision, huella, generado: { fecha: hoy, commit: e.git.commit ?? null, version: e.proyecto.version }, unidades: guardadas, historial, inventario };
      }
      const sincronia = paginaSincronia({ e, estado, pendientes, errores, avisos, unidades });
      const meta = {
        titulo: `${e.proyecto.nombre}: documentación técnica`, juego: e.proyecto.nombre, version: estado.version, revision: estado.revision, fecha: estado.generado.fecha,
        commit: e.git.disponible ? e.git.corto : null, sucio: Boolean(e.git.sucios?.length), pendientes: Object.keys(pendientes).length + avisos.length + errores.length, versionJuego: e.proyecto.version,
      };
      return { pendientes, sincronia, meta };
    },
  });

  // Los datos van dentro del HTML: con file:// el navegador no deja leer archivos vecinos.
  const datos = JSON.stringify(res.contenido).replace(/</g, '\\u003c').replace(/\u2028|\u2029/g, ' ');
  const [shell, css, js] = plantilla;
  const html = shell.replace('/*CSS*/', () => css).replace('/*DATOS*/', () => datos).replace('/*JS*/', () => js).replaceAll('<!--TITULO-->', () => esc(res.contenido.meta.titulo));
  return { dir, e, unidades, errores, avisos, bajas, cambios, pendientes, estado, previo, html, contenido: res.contenido };
}

const textoEstado = (s) => {
  const { inventario, unidades, ...r } = s;
  // Una línea por archivo, clase y explicación: los diffs de git quedan legibles.
  const obj = (o) => `{\n${Object.entries(o).map(([k, v]) => `    ${JSON.stringify(k)}: ${JSON.stringify(v)}`).join(',\n')}\n   }`;
  const cab = JSON.stringify(r, null, 1).replace(/\n\}$/, '');
  return `${cab},\n "unidades": ${obj(unidades)},\n "inventario": {\n  "archivos": ${obj(inventario.archivos)},\n  "tipos": ${obj(inventario.tipos)},\n  "relaciones": [\n${inventario.relaciones.map((x) => `    ${JSON.stringify(x)}`).join(',\n')}\n   ],\n  "asambleas": ${JSON.stringify(inventario.asambleas)},\n  "paquetes": ${JSON.stringify(inventario.paquetes)}\n }\n}\n`;
};

export function escribir(r) {
  writeFileSync(join(r.dir, 'index.html'), r.html);
  if (r.estado !== r.previo) writeFileSync(join(r.dir, 'estado.json'), textoEstado(r.estado));
}

/** Enlaces internos, anclas y ausencia de recursos externos en el HTML final. */
export function validarSalida(r) {
  const fallos = [], P = r.contenido.paginas, D = r.contenido.datos;
  const ids = {};
  const idsDe = (p) => (ids[p] ??= new Set([...P[p].h.matchAll(/\bid="([^"]+)"/g)].map((m) => m[1])));
  const sis = new Set(D.sistemas.map((s) => s.id));
  let total = 0;
  const probarRuta = (href, desde) => {
    total++;
    const [ruta, ancla] = decodeURI(href.slice(2)).split('~');
    if (ruta.startsWith('mapa/')) { if (!r.e.archivos[ruta.slice(5)]) fallos.push(`${desde}: ${href} no lleva a un archivo`); return; }
    if (ruta.startsWith('impacto/')) { const x = ruta.slice(8); if (!sis.has(x) && !D.tipos[x]) fallos.push(`${desde}: ${href} no existe`); return; }
    if (!P[ruta]) { fallos.push(`${desde}: ${href} no existe`); return; }
    if (ancla && !idsDe(ruta).has(ancla)) fallos.push(`${desde}: ${href} no tiene ese apartado`);
  };
  for (const [p, x] of Object.entries(P)) {
    for (const m of x.h.matchAll(/href="([^"]*)"/g)) {
      if (m[1].startsWith('#/')) probarRuta(m[1], p); else fallos.push(`${p}: enlace que sale de la documentación: ${m[1]}`);
    }
    for (const [id] of x.i) if (!idsDe(p).has(id)) fallos.push(`${p}: el índice nombra "${id}" y no está`);
    for (const m of x.m) probarRuta(m[1], p);
  }
  for (const b of r.contenido.busqueda) probarRuta(b[2], `búsqueda "${b[0]}"`);
  for (const l of Object.values(r.contenido.nav)) for (const n of l) probarRuta(n[1], 'navegación');
  // El esquema de SVG es un identificador, no una descarga.
  const sinDatos = r.html.replace(/<script type="application\/json"[\s\S]*?<\/script>/, '');
  for (const [que, re] of [['script o imagen externa', /\bsrc=/], ['hoja de estilo externa', /<link\b/], ['url() en CSS', /url\((?!#)/], ['@import', /@import/], ['pedido de red', /\bfetch\(|XMLHttpRequest|WebSocket|importScripts/], ['dirección http', /https?:\/\/(?!www\.w3\.org\/)/]]) if (re.test(sinDatos)) fallos.push(`index.html tiene ${que}`);
  return { fallos, total };
}

function informar(r) {
  if (r.cambios) {
    console.log('\nCambios en el código desde la última generación:');
    for (const [k, l] of Object.entries(r.cambios)) console.log(`  ${k} (${l.length}): ${l.slice(0, 6).join(', ')}${l.length > 6 ? ', …' : ''}`);
  }
  const p = Object.entries(r.pendientes);
  if (p.length) {
    console.log('\nExplicaciones para revisar:');
    for (const [id, l] of p) console.log(`  ${id}: ${l.join(', ')}`);
  }
  if (r.avisos.length) console.log(`\nSin explicar:\n  ${r.avisos.join('\n  ')}`);
  if (r.errores.length) console.log(`\nReferencias rotas:\n  ${r.errores.join('\n  ')}`);
}

async function principal(args) {
  const iR = args.indexOf('--raiz');
  const raiz = resolve(iR >= 0 ? args.splice(iR, 2)[1] : join(AQUI, '../../..'));
  const [comando, ...resto] = args;

  if (comando === 'generar') {
    const r = construir(raiz);
    if (r.bajas.length && !resto.includes('--aceptar-bajas')) {
      console.error(`No se generó nada: faltan explicaciones que antes existían: ${r.bajas.join(', ')}.`);
      console.error('Si las borraste a propósito, repetí con --aceptar-bajas. Si no, recuperalas de git.');
      return 2;
    }
    escribir(r);
    informar(r);
    console.log(`\n${r.estado === r.previo ? 'Sin novedades' : `Revisión ${r.estado.revision}`}: docs/tecnica/index.html (${(r.html.length / 1024).toFixed(0)} KB).`);
    return 0;
  }
  if (comando === 'revisar') {
    const r = construir(raiz);
    informar(r);
    const viejo = r.estado !== r.previo;
    if (r.bajas.length) console.log(`\nExplicaciones que desaparecieron: ${r.bajas.join(', ')}`);
    const mal = viejo || Object.keys(r.pendientes).length || r.avisos.length || r.errores.length || r.bajas.length;
    console.log(mal ? `\nDesactualizada.${viejo ? ' El HTML no refleja el estado actual: corré "generar".' : ''}` : 'Al día: el HTML coincide con el código y no hay explicaciones pendientes.');
    return mal ? 1 : 0;
  }
  if (comando === 'confirmar') {
    const todo = resto.includes('--todo'), ids = new Set(resto.filter((x) => !x.startsWith('--')));
    if (!todo && !ids.size) { console.error('Decí qué explicaciones revisaste (sus id) o usá --todo.'); return 2; }
    const antes = construir(raiz);
    const desconocidas = [...ids].filter((x) => !antes.unidades.some((u) => u.id === x));
    if (desconocidas.length) { console.error(`No existen: ${desconocidas.join(', ')}`); return 2; }
    if (antes.bajas.length) { console.error('Primero resolvé las explicaciones que faltan (ver "generar").'); return 2; }
    const r = construir(raiz, { confirmar: (id) => todo || ids.has(id) });
    escribir(r);
    console.log(`Confirmadas: ${todo ? 'todas' : [...ids].join(', ')}. Quedan ${Object.keys(r.pendientes).length} para revisar.`);
    return 0;
  }
  if (comando === 'validar') {
    const r = construir(raiz);
    const v = validarSalida(r);
    const pasos = r.unidades.reduce((s, u) => s + u.pasos.length, 0), refs = r.unidades.reduce((s, u) => s + Object.keys(u.refs).length, 0);
    const todos = [...r.errores, ...v.fallos];
    console.log(`${r.unidades.length} explicaciones, ${refs} referencias al código, ${pasos} pasos de diagramas, ${v.total} enlaces internos, ${r.contenido.busqueda.length} entradas de búsqueda.`);
    if (r.avisos.length) console.log(`Avisos:\n  ${r.avisos.join('\n  ')}`);
    console.log(todos.length ? `Errores (${todos.length}):\n  ${todos.join('\n  ')}` : 'Sin errores.');
    return todos.length ? 1 : 0;
  }
  if (comando === 'probar') return (await import('./probar.mjs')).probar(raiz);
  console.log(readFileSync(fileURLToPath(import.meta.url), 'utf8').split('\n').slice(1, 11).map((l) => l.replace(/^\/\/ ?/, '')).join('\n'));
  return comando ? 2 : 0;
}

if (import.meta.url === pathToFileURL(process.argv[1] ?? '').href) process.exitCode = await principal(process.argv.slice(2));

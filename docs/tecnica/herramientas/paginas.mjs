// Arma las páginas y los datos que consume la interfaz: páginas de clase, tablas
// automáticas, navegación, índice de búsqueda y grafo de impacto.

import { esc, slug, resaltar } from './markdown.mjs';
import { renderizar, rutaDe, rutaTipo, rutaArchivo, fragmento } from './conocimiento.mjs';
import { grafo, mapaDeSistemas } from './diagramas.mjs';

const tabla = (cab, filas) => `<div class="tabla"><table><thead><tr>${cab.map((c) => `<th>${c}</th>`).join('')}</tr></thead><tbody>${filas.map((f) => `<tr>${f.map((c) => `<td>${c}</td>`).join('')}</tr>`).join('')}</tbody></table></div>`;
const aTipo = (t) => `<a class="cod-l" href="${rutaTipo(t)}"><code>${esc(t)}</code></a>`;
const DIRECCIONES = ['arriba', 'derecha', 'abajo', 'izquierda'];
const NOMBRE_CLASE = { class: 'clase', struct: 'struct', interface: 'interfaz', enum: 'enum', record: 'record' };
const MODO = { implementa: 'implementa o hereda', guarda: 'lo guarda en un campo', crea: 'lo crea con new', usa: 'lo usa' };

/** Qué asamblea trae cada paquete. Solo los que alguna asamblea propia referencia. */
const PAQUETE_DE = { 'Unity.InputSystem': 'com.unity.inputsystem', 'Unity.TextMeshPro': 'com.unity.ugui', 'UnityEngine.UI': 'com.unity.ugui', 'UnityEngine.TestRunner': 'com.unity.test-framework', 'UnityEditor.TestRunner': 'com.unity.test-framework' };

const BANDAS = [['Infrastructure', 'Unity, disco\ny armado'], ['Presentation', 'dibujo,\nmenús, sonido'], ['Core', 'reglas,\nsin Unity']];

/** Relaciones entre sistemas distintos, sumando las de sus clases. */
function entreSistemas(e, sistemaDe) {
  const entre = new Map();
  for (const r of e.relaciones) {
    const a = sistemaDe[r.de], b = sistemaDe[r.a];
    if (!a || !b || a === b) continue;
    const c = `${a}>${b}`;
    if (!entre.has(c)) entre.set(c, { de: a, a: b, pares: [] });
    entre.get(c).pares.push([r.de, r.a, r.modos]);
  }
  return [...entre.values()];
}

function crearAutos(e, unidades, sincronia, sistemaDe = {}) {
  const rel = e.relaciones;
  const montar = (que) => {
    let dentro = '';
    if (que === 'arquitectura') {
      const sis = unidades.filter((u) => u.tipo === 'sistema');
      const bandas = BANDAS.map(([nombre, nota]) => ({ nombre, nota, nodos: sis.filter((u) => u.meta.capa === nombre).map((u) => ({ id: u.id, texto: u.titulo })) }));
      dentro = `<p class="leyenda"><span class="c-sale"><i></i>lo que usa</span><span class="c-entra"><i></i>quién lo usa</span><span class="gris">Un sistema figura en la capa donde está su clase principal; puede tener piezas en otra.</span></p>${mapaDeSistemas(bandas, entreSistemas(e, sistemaDe))}<div class="panel" aria-live="polite"></div>`;
    }
    return `<div class="montaje" data-montar="${que}">${dentro}</div>`;
  };
  const tarjetas = (tipo) => `<div class="tarjetas">${unidades.filter((u) => u.tipo === tipo).map((u) => `<a class="tarjeta" href="${rutaDe(u)}"><b>${esc(u.titulo)}</b><span>${(u.resumen ?? '').replace(/<a [^>]*>|<\/a>/g, '')}</span>${u.meta.capa || u.meta.clase ? `<small>${esc(u.meta.capa ?? u.meta.clase)}</small>` : ''}</a>`).join('')}</div>`;
  return {
    montar,
    sistemas: () => tarjetas('sistema'),
    notas: () => tarjetas('nota'),
    flujos: () => tarjetas('flujo'),
    patrones: (clase) => `<div class="tarjetas">${unidades.filter((u) => u.tipo === 'patron' && u.meta.clase === clase).map((u) => `<a class="tarjeta" href="${rutaDe(u)}"><b>${esc(u.titulo)}</b><span>${(u.resumen ?? '').replace(/<a [^>]*>|<\/a>/g, '')}</span></a>`).join('')}</div>`,
    ficha: () => {
      const p = e.proyecto, prod = Object.entries(e.archivos).filter(([, a]) => a.tipo === 'script'), test = Object.entries(e.archivos).filter(([r, a]) => a.tipo === 'test' && r.endsWith('.cs'));
      const suma = (l) => l.reduce((s, [, a]) => s + (a.lineas ?? 0), 0).toLocaleString('es');
      return tabla(['Dato', 'Valor'], [
        ['Versión del juego', esc(p.version)], ['Motor', `Unity ${esc(p.unity)}`],
        ['Código de producción', `${prod.length} archivos, ${suma(prod)} líneas, ${Object.keys(e.tipos).length} tipos`],
        ['Tests', `${test.length} archivos, ${suma(test)} líneas, ${e.tests.reduce((s, t) => s + t.casos, 0)} casos declarados`],
        ['Asambleas propias', String(e.asambleas.length)], ['Niveles', String(e.niveles.length)],
      ]);
    },
    niveles: () => tabla(['#', 'Nivel', 'Celdas libres', 'Objetivo', 'Largo inicial', 'Arranca hacia', 'Velocidad (pasos/s)'], e.niveles.map((n) => [n.numero, `<a href="${rutaArchivo(n.ruta)}">${esc(n.nombre)}</a>`, n.transitables, `${n.objetivo} manzanas`, n.largo, DIRECCIONES[n.direccion], `${n.base} + ${n.porManzana} por manzana, tope ${n.maxima}`]))
      + `<details class="mapas"><summary>Ver los ${e.niveles.length} mapas</summary><div class="mapas-g">${e.niveles.map((n) => `<figure><pre>${esc(n.mapa)}</pre><figcaption>${n.numero}. ${esc(n.nombre)}</figcaption></figure>`).join('')}</div></details>`,
    asambleas: () => {
      const pos = { 'Vibora.Core': [1, 2], 'Vibora.Presentation': [1, 1], 'Vibora.Infrastructure': [1, 0], 'Vibora.Editor': [2.1, 0.5], 'Vibora.Core.Tests': [-0.1, 0.5], 'Vibora.Presentation.Tests': [-0.1, 1.5] };
      let extra = 0;
      const propias = new Set(e.asambleas.map((a) => a.nombre));
      const nodos = e.asambleas.map((a) => { const [col, fila] = pos[a.nombre] ?? [2.1, 1.5 + extra++]; return { id: a.nombre, col, fila, texto: a.nombre, sub: a.esTest ? 'solo tests' : a.soloEditor ? 'solo editor' : a.sinMotor ? 'sin UnityEngine' : 'juego', url: rutaArchivo(a.ruta), clase: a.esTest ? 'tenue' : '' }; });
      const ar = e.asambleas.flatMap((a) => a.referencias.filter((x) => propias.has(x)).map((x) => ({ de: a.nombre, a: x, curva: a.nombre === 'Vibora.Infrastructure' && x === 'Vibora.Core' ? -115 : 0 })));
      return grafo('Asambleas propias. La flecha va de quien referencia a lo referenciado (leído de los .asmdef)', nodos, ar)
        + tabla(['Asamblea', 'Carpeta', 'Referencias propias', 'Referencias externas'], e.asambleas.map((a) => [`<a href="${rutaArchivo(a.ruta)}">${esc(a.nombre)}</a>`, `<code>${esc(a.carpeta)}</code>`, a.referencias.filter((x) => propias.has(x)).join(', ') || 'ninguna', a.referencias.filter((x) => !propias.has(x)).join(', ') || 'ninguna']));
    },
    paquetes: () => {
      const usados = {};
      for (const a of e.asambleas) for (const r of a.referencias) if (PAQUETE_DE[r]) (usados[PAQUETE_DE[r]] ??= new Set()).add(a.nombre);
      const todos = Object.entries(e.paquetes), mods = todos.filter(([n]) => n.startsWith('com.unity.modules.')), pk = todos.filter(([n]) => !n.startsWith('com.unity.modules.'));
      return tabla(['Paquete', 'Versión', 'Lo referencian'], pk.sort((a, b) => Boolean(usados[b[0]]) - Boolean(usados[a[0]])).map(([n, v]) => [`<code>${esc(n)}</code>`, esc(v), usados[n] ? [...usados[n]].join(', ') : '<span class="gris">ninguna asamblea propia</span>'])) + `<p class="gris">Además hay ${mods.length} módulos integrados de Unity (<code>com.unity.modules.*</code>).</p>`;
    },
    acoplamiento: () => {
      const ent = {}, sal = {};
      for (const r of rel) { (ent[r.a] ??= new Set()).add(r.de); (sal[r.de] ??= new Set()).add(r.a); }
      const top = (m) => Object.entries(m).sort((a, b) => b[1].size - a[1].size || (a[0] < b[0] ? -1 : 1)).slice(0, 10);
      const a = top(sal), b = top(ent);
      return tabla(['Más dependencias salientes', 'Tipos que usa', 'Más usados', 'Tipos que lo usan'], a.map((x, i) => [aTipo(x[0]), x[1].size, aTipo(b[i][0]), b[i][1].size]));
    },
    contratos: () => tabla(['Interfaz', 'Quién la implementa', 'Quién la usa'], Object.values(e.tipos).filter((t) => t.clase === 'interface').map((t) => [aTipo(t.nombre), rel.filter((r) => r.a === t.nombre && r.modos.includes('implementa')).map((r) => aTipo(r.de)).join(' ') || 'nadie', rel.filter((r) => r.a === t.nombre && !r.modos.includes('implementa')).map((r) => aTipo(r.de)).join(' ') || '<span class="gris">nadie</span>'])),
    escena: () => e.escena.objetos.map((o) => `<h4>${esc(o.nombre)}</h4><ul class="escena">${o.componentes.map((c) => `<li>${c.propio ? aTipo(c.tipo) : `<code>${esc(c.tipo)}</code>`}${c.campos.length ? `<details><summary>${c.campos.length} campos del Inspector</summary>${tabla(['Campo', 'Valor'], c.campos.map((f) => [`<code>${esc(f.nombre)}</code>`, e.archivos[f.valor] ? `<a href="${rutaArchivo(f.valor)}">${esc(f.valor)}</a>` : esc(f.valor)]))}</details>` : ''}</li>`).join('')}</ul>`).join(''),
    acciones: (cuales) => tabla(['Acción', 'Tipo', 'Teclas y botones'], (cuales ? cuales.split(' ') : []).map((n) => { const [m, a] = n.split('/'); const x = e.acciones.find((y) => y.mapa === m && y.nombre === a); return x ? [`<code>${esc(n)}</code>`, x.tipo, x.teclas.map((t) => `<code>${esc(t)}</code>`).join(' ')] : [`<span class="rota">${esc(n)} no existe</span>`, '', '']; })),
    ajustes: (r) => (e.settings[r] ? `<details><summary>${e.settings[r].length} valores de ${esc(r.split('/').pop())}</summary>${tabla(['Campo', 'Valor'], e.settings[r].map(([k, v]) => [`<code>${esc(k)}</code>`, esc(v)]))}</details>` : ''),
    paleta: () => tabla(['Campo', 'Glifo', 'Color'], (e.settings['Assets/Settings/AsciiPalette.asset'] ?? []).map(([k, g, c]) => [`<code>${esc(k)}</code>`, `<span class="glifo" style="color:${c}">${esc(g) || '&nbsp;'}</span>`, `<code>${c}</code>`])),
    tests: () => tabla(['Archivo', 'Casos', 'Clases que menciona'], e.tests.filter((t) => t.casos).map((t) => [`<a href="${rutaArchivo(t.ruta)}">${esc(t.nombre)}</a>`, t.casos, `<details><summary>${t.menciona.length}</summary>${t.menciona.map(aTipo).join(' ')}</details>`])),
    sincronia: () => sincronia,
  };
}

function lineaRel(r, cual) {
  const usos = r.en.filter((x) => x.miembro).map((x) => `<a href="${rutaTipo(r.de)}~m-${slug(x.miembro)}">${esc(x.miembro)}<span class="ln">:${x.linea}</span></a>`);
  const visibles = usos.slice(0, 4).join(' '), resto = usos.slice(4);
  return `<li>${aTipo(r[cual])} <span class="gris">${r.modos.map((m) => MODO[m]).join(', ')}</span><div class="usos">${visibles}${resto.length ? ` <details><summary>+${resto.length}</summary>${resto.join(' ')}</details>` : ''}</div></li>`;
}

function paginaTipo(t, e, k, unidades) {
  const usa = e.relaciones.filter((r) => r.de === t.nombre), usado = e.relaciones.filter((r) => r.a === t.nombre);
  const tests = e.tests.filter((x) => x.menciona.includes(t.nombre.split('.')[0]));
  const docs = unidades.filter((u) => u.menciona.has(t.nombre));
  const sis = unidades.find((u) => u.id === k.sistemaDe[t.nombre]);
  const vis = (m) => (t.clase === 'enum' || t.clase === 'interface' ? 'public' : m.mods.find((x) => /public|protected|internal/.test(x)) ?? 'private');
  const publicos = t.miembros.filter((m) => vis(m) !== 'private'), privados = t.miembros.filter((m) => vis(m) === 'private');
  const metPriv = privados.filter((m) => !/campo|constante/.test(m.clase)), datos = privados.filter((m) => /campo|constante/.test(m.clase));
  const vistos = new Set();
  const filas = (ms) => ms.map((m) => {
    const id = `m-${slug(m.nombre)}`;
    const primero = !vistos.has(id);
    vistos.add(id);
    const clave = `${t.nombre}.${m.nombre}`;
    const frag = k.citados.has(clave) && m.hasta > m.desde ? `<details class="vercod"><summary>Ver código</summary>${fragmento(t.archivo, m.desde, m.hasta, e.fuentes[t.archivo])}</details>` : '';
    return `<div class="miembro"${primero ? ` id="${id}"` : ''}><div class="m-c"><code>${resaltar(m.firma)}</code><span class="m-l">${m.clase}${m.serializado ? ' · Inspector' : ''} · línea ${m.linea}</span></div>${m.resumen ? `<p>${esc(m.resumen).replace(/`([^`]+)`/g, '<code>$1</code>')}</p>` : ''}${frag}</div>`;
  }).join('');
  const grupo = (titulo, ms, abierto) => (ms.length ? `<details class="sec" ${abierto ? 'open' : ''}><summary><h2>${titulo} <span class="cuenta">${ms.length}</span></h2></summary><div class="sec-c">${filas(ms)}</div></details>` : '');
  const lista = (rs, cual) => (rs.length ? `<ul class="rels">${rs.map((r) => lineaRel(r, cual)).join('')}</ul>` : '<p class="gris">Ninguno dentro del proyecto.</p>');
  return {
    html: `<p class="ficha"><span>${NOMBRE_CLASE[t.clase]}</span><span>${esc(t.asamblea)}</span>${sis ? `<span>Sistema: <a href="${rutaDe(sis)}">${esc(sis.titulo)}</a></span>` : '<span class="aviso-t">Sin sistema asignado</span>'}<span><a href="${rutaArchivo(t.archivo)}">${esc(t.archivo)}</a>:${t.linea}</span></p>
${t.bases.length ? `<p>Implementa o hereda de ${t.bases.map((b) => (e.tipos[b] ? aTipo(b) : `<code>${esc(b)}</code>`)).join(', ')}.</p>` : ''}
${t.resumen ? `<p class="resumen">${esc(t.resumen).replace(/`([^`]+)`/g, '<code>$1</code>')}</p><p class="gris chico">Texto del comentario <code>&lt;summary&gt;</code> del código.</p>` : '<p class="gris">El código no trae un resumen para este tipo.</p>'}
<p><a class="boton" href="#/impacto/${t.nombre}">Ver impacto de un cambio</a></p>
<div class="dos"><section><h2 id="usa">Usa <span class="cuenta">${usa.length}</span></h2>${lista(usa, 'a')}</section><section><h2 id="usado-por">Lo usan <span class="cuenta">${usado.length}</span></h2>${lista(usado, 'de')}</section></div>
${docs.length ? `<h2 id="explicaciones">Dónde se explica</h2><p>${docs.map((u) => `<a href="${rutaDe(u)}">${esc(u.titulo)}</a>`).join(' · ')}</p>` : ''}
${tests.length ? `<h2 id="tests">Tests que lo mencionan</h2><p>${tests.map((x) => `<a href="${rutaArchivo(x.ruta)}">${esc(x.nombre)}</a>`).join(' · ')}</p>` : '<h2 id="tests">Tests que lo mencionan</h2><p class="gris">Ninguno lo nombra.</p>'}
${grupo(t.clase === 'enum' ? 'Valores' : 'Miembros públicos', publicos, true)}${grupo('Métodos y propiedades privados', metPriv, publicos.length < 6)}${grupo('Campos y constantes privados', datos, false)}`,
    toc: [['usa', 'Usa', 2], ['usado-por', 'Lo usan', 2], ...(docs.length ? [['explicaciones', 'Dónde se explica', 2]] : []), ['tests', 'Tests que lo mencionan', 2]],
  };
}

/** entrePasadas recibe las referencias ya resueltas y devuelve { pendientes, sincronia, meta }. */
export function armar({ e, unidades, carpetas, entrePasadas }) {
  // Primera pasada: las tarjetas y la página de estado necesitan los resúmenes y las
  // referencias de todas las unidades ya resueltos.
  const previo = renderizar(unidades, e, { ...crearAutos(e, unidades, ''), sistemas: () => '', flujos: () => '', patrones: () => '', notas: () => '', montar: () => '', sincronia: () => '' });
  const { pendientes, sincronia, meta } = entrePasadas(previo);
  const autos = crearAutos(e, unidades, sincronia, previo.sistemaDe);
  for (const u of unidades) { delete u.rotas; delete u.enlaces; }
  const k = renderizar(unidades, e, autos);

  const paginas = {}, busqueda = [];
  const entre = entreSistemas(e, k.sistemaDe), porId = new Map(unidades.map((u) => [u.id, u]));
  const aviso = (u) => {
    let h = '';
    if (u.rotas?.length) h += `<div class="aviso roto"><b>Referencias rotas.</b> El código cambió y esta explicación nombra cosas que ya no existen: ${u.rotas.map(esc).join('; ')}.</div>`;
    const p = pendientes[u.id];
    if (p?.length) h += `<div class="aviso"><b>Para revisar.</b> El código que explica esta página cambió desde la última revisión: ${p.map((x) => `<code>${esc(x)}</code>`).join(', ')}. El texto puede estar desactualizado.</div>`;
    return h;
  };
  const SECC = { sistema: ['sistemas', 'Sistemas'], patron: ['patrones', 'Patrones'], flujo: ['flujos', 'Flujos'], nota: ['notas', 'Notas manuales'] };
  for (const u of unidades) {
    let cab = '';
    if (u.resumen) cab += `<p class="resumen">${u.resumen}</p>`;
    if (u.tipo === 'nota') cab += `<p class="ficha"><span>Nota manual</span>${u.meta.fecha ? `<span>${esc(u.meta.fecha)}</span>` : ''}<span>El generador no la modifica</span></p>`;
    if (u.tipo === 'sistema') {
      cab += `<p class="ficha"><span>${esc(u.meta.capa)}</span><span>${u.clases.length} tipos</span><span><a href="#/impacto/${u.id}">Ver impacto</a></span></p>`;
      const arch = [...new Set([...u.clases.map((c) => e.tipos[c]?.archivo).filter(Boolean), ...u.recursos.filter((r) => e.archivos[r])])];
      u.html += `<details class="sec" id="archivos-y-clases" open><summary><h2>Archivos y clases</h2></summary><div class="sec-c"><div class="auto"><span class="auto-e">Generado del código</span>${tabla(['Archivo', 'Tipos'], arch.map((r) => [`<a href="${rutaArchivo(r)}">${esc(r.replace('Assets/', ''))}</a>`, (e.archivos[r].tipos ?? []).filter((x) => u.clases.includes(x)).map(aTipo).join(' ') || '<span class="gris">recurso</span>']))}</div></div></details>`;
      const vec = (sale) => { const l = entre.filter((x) => (sale ? x.de : x.a) === u.id); return l.length ? tabla(['Sistema', 'Por medio de'], l.map((x) => [`<a href="${rutaDe(porId.get(sale ? x.a : x.de))}">${esc(porId.get(sale ? x.a : x.de).titulo)}</a>`, x.pares.map(([a, b]) => `<code>${esc(a)}</code> → <code>${esc(b)}</code>`).slice(0, 6).join('<br>') + (x.pares.length > 6 ? `<br><span class="gris">y ${x.pares.length - 6} más</span>` : '')])) : '<p class="gris">Ninguno.</p>'; };
      u.html += `<details class="sec" id="dependencias" open><summary><h2>Dependencias e interacciones</h2></summary><div class="sec-c"><div class="auto"><span class="auto-e">Generado del código</span><h3>Usa</h3>${vec(true)}<h3>Lo usan</h3>${vec(false)}</div></div></details>`;
      u.toc.push(['dependencias', 'Dependencias e interacciones', 2], ['archivos-y-clases', 'Archivos y clases', 2]);
    }
    if (u.tipo === 'patron') cab += `<p class="ficha"><span>${esc({ patron: 'Patrón implementado', principio: 'Principio de diseño', convencion: 'Convención del proyecto', mejora: 'Oportunidad de mejora' }[u.meta.clase] ?? u.meta.clase)}</span></p>`;
    const s = SECC[u.tipo];
    paginas[rutaDe(u).slice(2)] = { t: u.titulo, m: s ? [[s[1], `#/${s[0]}`]] : [], h: aviso(u) + cab + u.html, i: u.toc, f: u.archivo, k: u.tipo };
    const clase = { seccion: 'Sección', sistema: 'Sistema', patron: 'Patrón', flujo: 'Flujo', nota: 'Nota' }[u.tipo];
    busqueda.push([u.titulo, clase, rutaDe(u), u.meta.palabras ?? '', `${(u.meta.resumen ?? '').replace(/`/g, '')} ${u.texto}`]);
    for (const [id, t] of u.toc) if (!/^(archivos-y-clases|dependencias|que-es|responsabilidades|como-funciona|flujo-de-ejecucion|decisiones|puntos-de-extension)$/.test(id)) busqueda.push([t, 'Apartado', `${rutaDe(u)}~${id}`, u.titulo, '']);
  }
  for (const t of Object.values(e.tipos)) {
    const p = paginaTipo(t, e, k, unidades);
    paginas[`codigo/${t.nombre}`] = { t: t.nombre, m: [['Código', '#/codigo']], h: p.html, i: p.toc, k: 'tipo' };
    busqueda.push([t.nombre, NOMBRE_CLASE[t.clase], rutaTipo(t.nombre), t.archivo.split('/').pop(), t.resumen]);
    const v = new Set();
    for (const m of t.miembros) if (m.clase !== 'constructor' && !v.has(m.nombre)) { v.add(m.nombre); busqueda.push([`${t.nombre}.${m.nombre}`, m.clase, `${rutaTipo(t.nombre)}~m-${slug(m.nombre)}`, '', m.resumen.slice(0, 140)]); }
  }
  for (const [r, a] of Object.entries(e.archivos)) if (!(r.startsWith('ProjectSettings/') && !carpetas.archivos[r])) busqueda.push([r.split('/').pop(), 'archivo', rutaArchivo(r), r, carpetas.archivos[r] ?? '']);

  // Datos crudos para los exploradores interactivos.
  const sistemas = unidades.filter((u) => u.tipo === 'sistema');
  const datos = {
    sistemas: sistemas.map((u) => ({ id: u.id, t: u.titulo, capa: u.meta.capa, r: u.resumen, recibe: u.recibe, entrega: u.entrega, clases: u.clases.filter((c) => e.tipos[c]), arch: [...new Set(u.clases.map((c) => e.tipos[c]?.archivo).filter(Boolean))] })),
    entre,
    tipos: Object.fromEntries(Object.values(e.tipos).map((t) => [t.nombre, { c: NOMBRE_CLASE[t.clase], s: k.sistemaDe[t.nombre] ?? null, a: t.archivo, l: t.linea, as: t.asamblea, r: t.resumen.slice(0, 260) }])),
    rel: e.relaciones.map((r) => [r.de, r.a, r.modos, r.en.filter((x) => x.miembro).map((x) => [x.miembro, x.linea])]),
    tests: e.tests.filter((t) => t.casos).map((t) => [t.ruta, t.casos, t.menciona]),
    docs: unidades.filter((u) => u.tipo !== 'nota').map((u) => [u.titulo, rutaDe(u), u.tipo, [...u.menciona]]),
    escena: e.escena.objetos.flatMap((o) => o.componentes.filter((c) => c.propio).map((c) => [c.tipo, o.nombre])),
    archivos: Object.entries(e.archivos).map(([r, a]) => [r, a.tipo, a.lineas ?? 0, a.tipos ?? [], carpetas.archivos[r] ?? '', a.asamblea ?? '']),
    carpetas: carpetas.carpetas,
  };
  const nav = {
    secciones: unidades.filter((u) => u.tipo === 'seccion').map((u) => [u.titulo, rutaDe(u), u.id]),
    sistemas: sistemas.map((u) => [u.titulo, rutaDe(u)]),
    patrones: unidades.filter((u) => u.tipo === 'patron').map((u) => [u.titulo, rutaDe(u), u.meta.clase]),
    flujos: unidades.filter((u) => u.tipo === 'flujo').map((u) => [u.titulo, rutaDe(u)]),
    notas: unidades.filter((u) => u.tipo === 'nota').map((u) => [u.titulo, rutaDe(u)]),
  };
  return { ...k, contenido: { meta, paginas, nav, busqueda, datos } };
}


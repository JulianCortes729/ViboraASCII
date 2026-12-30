// Compara lo escaneado hoy con lo que quedó anotado en estado.json: qué cambió en el
// código y qué explicaciones hay que volver a mirar.

const claveMiembro = (m) => (m.clase === 'método' || m.clase === 'constructor' ? `${m.nombre}(${(m.firma.match(/\(([\s\S]*)\)/)?.[1] ?? '').split(',').filter((x) => x.trim()).length})` : m.nombre);

export function inventariar(e) {
  const tipos = {};
  for (const t of Object.values(e.tipos)) {
    const m = {};
    for (const x of t.miembros) { let c = claveMiembro(x); while (m[c]) c += '′'; m[c] = x.hash; }
    tipos[t.nombre] = { a: t.archivo, h: t.hash, m };
  }
  return {
    archivos: Object.fromEntries(Object.entries(e.archivos).map(([r, a]) => [r, a.hash])),
    tipos,
    relaciones: e.relaciones.map((r) => `${r.de} > ${r.a}`),
    asambleas: Object.fromEntries(e.asambleas.map((a) => [a.nombre, [...a.referencias].sort().join(', ')])),
    paquetes: e.paquetes,
  };
}

function difMapa(a, b, igual = (x, y) => x === y) {
  return {
    nuevos: Object.keys(b).filter((k) => !(k in a)).sort(),
    eliminados: Object.keys(a).filter((k) => !(k in b)).sort(),
    modificados: Object.keys(b).filter((k) => k in a && !igual(a[k], b[k])).sort(),
  };
}

/** Qué cambió en el código entre dos inventarios. Devuelve null si nada cambió. */
export function compararInventarios(antes, ahora) {
  const c = {};
  const poner = (k, l) => { if (l.length) c[k] = l; };
  const ar = difMapa(antes.archivos, ahora.archivos);
  poner('Archivos nuevos', ar.nuevos);
  poner('Archivos eliminados', ar.eliminados);
  poner('Archivos modificados', ar.modificados);
  const ti = difMapa(antes.tipos, ahora.tipos, (x, y) => x.h === y.h && x.a === y.a);
  poner('Clases nuevas', ti.nuevos);
  poner('Clases eliminadas', ti.eliminados);
  poner('Clases movidas de archivo', ti.modificados.filter((t) => antes.tipos[t].a !== ahora.tipos[t].a));
  const nu = [], el = [], mo = [];
  for (const t of ti.modificados) {
    const m = difMapa(antes.tipos[t].m, ahora.tipos[t].m);
    nu.push(...m.nuevos.map((x) => `${t}.${x}`));
    el.push(...m.eliminados.map((x) => `${t}.${x}`));
    mo.push(...m.modificados.map((x) => `${t}.${x}`));
  }
  poner('Miembros nuevos', nu);
  poner('Miembros eliminados', el);
  poner('Miembros modificados', mo);
  const ra = new Set(antes.relaciones), rb = new Set(ahora.relaciones);
  poner('Dependencias nuevas entre clases', [...rb].filter((x) => !ra.has(x)).sort());
  poner('Dependencias eliminadas entre clases', [...ra].filter((x) => !rb.has(x)).sort());
  const as = difMapa(antes.asambleas, ahora.asambleas);
  poner('Cambios de arquitectura (asambleas)', [
    ...as.nuevos.map((x) => `nueva: ${x}`), ...as.eliminados.map((x) => `eliminada: ${x}`),
    ...as.modificados.map((x) => `${x}: [${antes.asambleas[x]}] → [${ahora.asambleas[x]}]`),
  ]);
  const pa = difMapa(antes.paquetes, ahora.paquetes);
  poner('Paquetes', [
    ...pa.nuevos.map((x) => `nuevo: ${x} ${ahora.paquetes[x]}`), ...pa.eliminados.map((x) => `eliminado: ${x}`),
    ...pa.modificados.map((x) => `${x}: ${antes.paquetes[x]} → ${ahora.paquetes[x]}`),
  ]);
  return Object.keys(c).length ? c : null;
}

const NOMBRE = { T: '', M: '', E: '', A: '', X: '' };

/**
 * Qué referencias de cada explicación cambiaron desde que alguien la revisó.
 * Una referencia nueva en el texto se da por revisada: la acaba de escribir una persona.
 */
export function pendientesDe(unidades, guardadas) {
  const p = {};
  for (const u of unidades) {
    const g = guardadas[u.id];
    const cambios = [];
    for (const [k, h] of Object.entries(u.refs)) {
      const n = NOMBRE[k[0]] + k.slice(2);
      if (h === null) cambios.push(`${n} (ya no existe)`);
      else if (g && k in g.refs && g.refs[k] !== h) cambios.push(n);
    }
    // Si cambió el miembro citado, no hace falta repetir que cambió su clase.
    const fin = cambios.filter((x) => !cambios.some((y) => y !== x && y.startsWith(`${x}.`)));
    if (fin.length) p[u.id] = fin;
  }
  return p;
}

/** Lo que se guarda de cada unidad: conserva el hash viejo de lo que sigue sin revisar. */
export function guardarUnidades(unidades, guardadas, hoy, commit, confirmar = () => false) {
  const s = {};
  for (const u of unidades) {
    const g = guardadas[u.id], ok = !g || confirmar(u.id);
    const refs = {};
    for (const [k, h] of Object.entries(u.refs)) refs[k] = !ok && k in g.refs ? g.refs[k] : h;
    s[u.id] = { archivo: u.archivo, huella: u.huella, revisado: ok ? { fecha: hoy, commit } : g.revisado, refs };
  }
  return s;
}

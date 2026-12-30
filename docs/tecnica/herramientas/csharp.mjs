// Lector léxico de C#: encuentra tipos, miembros y menciones entre tipos.
//
// No es un compilador. Tapa comentarios y cadenas, sigue las llaves y clasifica cada
// declaración por su encabezado. Alcanza para este proyecto (sin clases parciales ni
// generadores de código); lo que no puede saber es a qué sobrecarga apunta una llamada.

import { createHash } from 'node:crypto';

export const hash = (texto) => createHash('sha1').update(texto).digest('hex').slice(0, 12);

/**
 * Devuelve el texto con comentarios y contenido de cadenas en blanco, del mismo largo
 * y con los mismos saltos de línea: las posiciones valen en los dos.
 */
export function tapar(src, { soloComentarios = false } = {}) {
  const out = src.split('');
  const borrar = (a, b) => {
    for (let k = a; k < b; k++) if (out[k] !== '\n') out[k] = ' ';
  };
  const cadena = (a, b) => { if (!soloComentarios) borrar(a, b); };

  // Salta una cadena que empieza en i (con sus prefijos $ y @) y devuelve la posición siguiente.
  function saltarCadena(i) {
    let interpolada = false, literal = false, j = i;
    while (src[j] === '$' || src[j] === '@') {
      if (src[j] === '$') interpolada = true; else literal = true;
      j++;
    }
    j++; // la comilla
    let tramo = j;
    while (j < src.length) {
      const c = src[j];
      if (!literal && c === '\\') { j += 2; continue; }
      if (c === '"') {
        if (literal && src[j + 1] === '"') { j += 2; continue; }
        cadena(tramo, j);
        return j + 1;
      }
      if (interpolada && c === '{') {
        if (src[j + 1] === '{') { j += 2; continue; }
        cadena(tramo, j + 1);
        // Lo interpolado es código: se deja, salvo las llaves.
        let prof = 1;
        j++;
        while (j < src.length && prof > 0) {
          if (src[j] === '"' || ((src[j] === '$' || src[j] === '@') && /^[$@]*"/.test(src.slice(j, j + 3)))) {
            j = saltarCadena(j);
            continue;
          }
          if (src[j] === '{') prof++;
          else if (src[j] === '}') prof--;
          j++;
        }
        cadena(j - 1, j);
        tramo = j;
        continue;
      }
      if (interpolada && c === '}' && src[j + 1] === '}') { j += 2; continue; }
      j++;
    }
    return j;
  }

  let i = 0;
  while (i < src.length) {
    const c = src[i];
    if (c === '/' && src[i + 1] === '/') {
      let j = src.indexOf('\n', i);
      if (j < 0) j = src.length;
      borrar(i, j);
      i = j;
    } else if (c === '/' && src[i + 1] === '*') {
      let j = src.indexOf('*/', i + 2);
      j = j < 0 ? src.length : j + 2;
      borrar(i, j);
      i = j;
    } else if (c === '"' || ((c === '$' || c === '@') && /^[$@]{1,2}"/.test(src.slice(i, i + 3)))) {
      i = saltarCadena(i);
    } else if (c === "'") {
      let j = i + 1;
      while (j < src.length && src[j] !== "'") j += src[j] === '\\' ? 2 : 1;
      cadena(i + 1, j);
      i = j + 1;
    } else if (c === '#' && /^[ \t]*$/.test(src.slice(src.lastIndexOf('\n', i - 1) + 1, i))) {
      let j = src.indexOf('\n', i);
      if (j < 0) j = src.length;
      borrar(i, j);
      i = j;
    } else i++;
  }
  return out.join('');
}

/** Hash del código sin comentarios ni espacios: cambiar un comentario no marca nada para revisar. */
export function hashDeCodigo(src) {
  return hash(tapar(src, { soloComentarios: true }).replace(/\s+/g, ' ').trim());
}

const CIERRE = { '(': ')', '[': ']', '{': '}' };

function cierre(m, i) {
  const abre = m[i], cierra = CIERRE[abre];
  let prof = 0;
  for (; i < m.length; i++) {
    if (m[i] === abre) prof++;
    else if (m[i] === cierra && --prof === 0) return i;
  }
  return m.length - 1;
}

/** Resumen de los comentarios /// que están justo encima de la posición dada. */
function resumenEncima(src, inicio) {
  const lineas = [];
  let fin = src.lastIndexOf('\n', inicio - 1);
  while (fin > 0) {
    const ini = src.lastIndexOf('\n', fin - 1) + 1;
    const l = src.slice(ini, fin).trim();
    if (!l.startsWith('///')) break;
    lineas.unshift(l.slice(3).trim());
    fin = ini - 1;
  }
  const xml = lineas.join('\n');
  const limpiar = (t) => t
    .replace(/<see\s+cref="(?:[A-Z]:)?([^"]+)"\s*\/>/g, '`$1`')
    .replace(/<paramref\s+name="([^"]+)"\s*\/>/g, '`$1`')
    .replace(/<c>(.*?)<\/c>/gs, '`$1`')
    .replace(/<\/?[a-zA-Z][^>]*>/g, ' ')
    .replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&')
    .replace(/\s+/g, ' ').trim();
  const s = xml.match(/<summary>([\s\S]*?)<\/summary>/);
  return s ? limpiar(s[1]) : '';
}

export function leerCSharp(srcCrudo, ruta) {
  const src = srcCrudo.replace(/^\uFEFF/, '').replace(/\r\n/g, '\n');
  const m = tapar(src);
  const saltos = [-1];
  for (let i = 0; i < src.length; i++) if (src[i] === '\n') saltos.push(i);
  const linea = (pos) => {
    let a = 0, b = saltos.length - 1;
    while (a < b) {
      const c = (a + b + 1) >> 1;
      if (saltos[c] < pos) a = c; else b = c - 1;
    }
    return a + 1;
  };
  const tipos = [];
  let espacio = '';

  function encabezado(txt) {
    // Saca los atributos [..] del principio y achica espacios.
    let t = txt;
    for (;;) {
      const r = t.match(/^\s*\[/);
      if (!r) break;
      t = t.slice(cierre(t, r[0].length - 1) + 1);
    }
    return t;
  }

  function leerAmbito(ini, fin, dueño) {
    let i = ini;
    while (i < fin) {
      while (i < fin && /[\s;]/.test(m[i])) i++;
      if (i >= fin) break;
      const inicio = i;
      // Los atributos del principio se saltan enteros.
      while (m[i] === '[') { i = cierre(m, i) + 1; while (/\s/.test(m[i])) i++; }
      const desdeNombre = i;
      let igual = -1, flecha = -1, cuerpo = -1;
      for (; i < fin; i++) {
        const c = m[i];
        if (c === '(' || c === '[') { i = cierre(m, i); continue; }
        if (c === ';') break;
        if (c === '=' && m[i + 1] === '>') { if (flecha < 0) flecha = i; i++; continue; }
        if (c === '=' && !/[=<>!]/.test(m[i - 1]) && m[i + 1] !== '=') { if (igual < 0 && flecha < 0) igual = i; continue; }
        if (c === '{') {
          if (igual >= 0 || flecha >= 0) { i = cierre(m, i); continue; }
          cuerpo = i;
          break;
        }
      }
      let final;
      const corte = [igual, flecha, cuerpo].filter((x) => x >= 0);
      const cab = m.slice(desdeNombre, corte.length ? Math.min(...corte) : Math.min(i, fin));
      const cabReal = src.slice(desdeNombre, desdeNombre + cab.length);
      if (cuerpo >= 0) {
        final = cierre(m, cuerpo);
        let k = final + 1;
        while (/\s/.test(m[k])) k++;
        if (m[k] === '=' && m[k + 1] !== '=' && m[k + 1] !== '>') { // propiedad con valor inicial
          while (k < fin && m[k] !== ';') k = CIERRE[m[k]] ? cierre(m, k) + 1 : k + 1;
          final = k;
        }
      } else final = Math.min(i, fin - 1);
      clasificar({ inicio, desdeNombre, cab, cabReal, igual, flecha, cuerpo, final, dueño });
      i = final + 1;
    }
  }

  function clasificar(d) {
    const cab = encabezado(d.cab);
    if (!cab.trim() || /^\s*using\b/.test(cab)) return;
    const ns = cab.match(/^\s*namespace\s+([\w.]+)/);
    if (ns) {
      espacio = ns[1];
      if (d.cuerpo >= 0) leerAmbito(d.cuerpo + 1, d.final, null);
      return;
    }
    const mt = cab.match(/\b(class|struct|interface|enum|record)\s+(\w+)/u);
    if (mt && !/[(]/.test(cab.slice(0, mt.index))) {
      const nombre = d.dueño ? `${d.dueño.nombre}.${mt[2]}` : mt[2];
      const resto = cab.slice(mt.index + mt[0].length).replace(/\bwhere\b[\s\S]*/, '');
      const dosPuntos = resto.indexOf(':');
      const tipo = {
        nombre, corto: mt[2], clase: mt[1], espacio, archivo: ruta,
        mods: cab.slice(0, mt.index).trim().split(/\s+/).filter(Boolean),
        bases: dosPuntos >= 0 ? resto.slice(dosPuntos + 1).split(',').map((s) => s.trim()).filter(Boolean) : [],
        linea: linea(d.desdeNombre + d.cab.indexOf(mt[2], d.cab.indexOf(mt[1]))),
        desde: linea(d.inicio), hasta: linea(d.final), ini: d.inicio, fin: d.final + 1,
        resumen: resumenEncima(src, src.lastIndexOf('\n', d.inicio) + 1),
        hash: hashDeCodigo(src.slice(d.inicio, d.final + 1)),
        miembros: [],
      };
      tipos.push(tipo);
      if (mt[1] === 'enum') {
        let p = d.cuerpo + 1;
        for (const parte of m.slice(p, d.final).split(',')) {
          const v = parte.match(/^\s*(?:\[[^\]]*\]\s*)*(\w+)/u);
          if (v) {
            const pos = p + parte.indexOf(v[1]);
            tipo.miembros.push({
              nombre: v[1], clase: 'valor', firma: v[1], mods: [], linea: linea(pos), desde: linea(pos), hasta: linea(pos),
              ini: pos, fin: p + parte.length, resumen: resumenEncima(src, src.lastIndexOf('\n', pos) + 1), hash: hash(parte.trim()),
            });
          }
          p += parte.length + 1;
        }
      } else if (d.cuerpo >= 0) leerAmbito(d.cuerpo + 1, d.final, tipo);
      return;
    }
    if (!d.dueño) return;
    miembro(d, cab);
  }

  function miembro(d, cab) {
    const t = d.dueño;
    let nombre, clase;
    const sinCtor = cab.replace(/\)\s*:\s*(this|base)\s*\([\s\S]*$/, ')');
    // El último grupo de paréntesis del encabezado, si lo hay, son los parámetros.
    let pares = null;
    for (let k = 0; k < sinCtor.length; k++) if (sinCtor[k] === '(') { const f = cierre(sinCtor, k); pares = [k, f]; k = f; }
    const antes = pares ? sinCtor.slice(0, pares[0]) : '';
    const nm = pares && antes.match(/(\boperator\s*\S+|\w+)\s*(?:<[^>]*>)?\s*$/u);
    if (nm && !/^(static|public|private|internal|protected|readonly|abstract|override)$/.test(nm[1])) {
      nombre = nm[1].replace(/\s+/g, ' ');
      clase = nombre === t.corto ? 'constructor' : nombre.startsWith('operator') ? 'operador' : 'método';
    } else if (/\bthis\s*\[/.test(cab)) { nombre = 'this[]'; clase = 'indexador'; } else {
      const ids = cab.match(/[\w]+/gu);
      if (!ids) return;
      if (/\bevent\b/.test(cab)) clase = 'evento';
      else if (/\bconst\b/.test(cab)) clase = 'constante';
      else if (d.cuerpo >= 0 || d.flecha >= 0) clase = 'propiedad';
      else clase = 'campo';
      nombre = ids[ids.length - 1];
    }
    const pos = d.desdeNombre + Math.max(0, nombre === 'this[]' ? d.cab.search(/\bthis\b/) : d.cab.lastIndexOf(nombre, pares ? d.cab.length - (cab.length - pares[0]) : undefined));
    t.miembros.push({
      nombre, clase,
      firma: src.slice(d.desdeNombre, d.desdeNombre + d.cab.length).replace(/\s+/g, ' ').trim(),
      mods: cab.match(/\b(public|private|protected|internal|static|override|abstract|virtual|readonly)\b/g) || [],
      extension: /\(\s*this\s+\w/.test(cab),
      serializado: /SerializeField/.test(m.slice(d.inicio, d.desdeNombre)),
      linea: linea(pos), desde: linea(d.inicio), hasta: linea(d.final), ini: d.inicio, fin: d.final + 1,
      resumen: resumenEncima(src, src.lastIndexOf('\n', d.inicio) + 1),
      hash: hashDeCodigo(src.slice(d.inicio, d.final + 1)),
    });
  }

  leerAmbito(0, m.length, null);
  const usings = [...m.matchAll(/^\s*using\s+(?:static\s+)?([\w.]+)\s*;/gm)].map((x) => x[1]);
  return { ruta, src, tapado: m, linea, tipos, usings, lineas: src.split('\n').length - (src.endsWith('\n') ? 1 : 0) };
}

/** Relaciones entre tipos propios, por menciones en el código (sin comentarios ni cadenas). */
export function relacionar(archivos) {
  const porCorto = new Map();
  const extensiones = new Map();
  for (const a of archivos) for (const t of a.tipos) {
    if (!porCorto.has(t.corto)) porCorto.set(t.corto, []);
    porCorto.get(t.corto).push(t);
    for (const mi of t.miembros) if (mi.extension) extensiones.set(mi.nombre, t.nombre);
  }
  const rel = [];
  for (const a of archivos) {
    const { tapado: m } = a;
    // De adentro hacia afuera: cada mención es del tipo más interno que la contiene.
    const ordenados = [...a.tipos].sort((x, y) => (x.fin - x.ini) - (y.fin - y.ini));
    const acum = new Map();
    for (const r of m.matchAll(/[\p{L}_][\p{L}\p{N}_]*/gu)) {
      const id = r[0], pos = r.index;
      let destino = null;
      const previo = m.slice(Math.max(0, pos - 60), pos);
      const trasPunto = /\.\s*$/.test(previo);
      if (porCorto.has(id)) {
        const cand = porCorto.get(id);
        const calificador = previo.match(/([\p{L}\p{N}_]+)\s*\.\s*$/u)?.[1];
        const anidado = cand.find((t) => t.nombre.includes('.') && t.nombre.split('.')[0] === calificador);
        const mismoArchivo = cand.find((t) => t.nombre.includes('.') && t.archivo === a.ruta);
        if (trasPunto) destino = anidado || (/^(Core|Presentation|Infrastructure)$/.test(calificador ?? '') ? cand[0] : null);
        else destino = mismoArchivo || cand.find((t) => !t.nombre.includes('.')) || null;
      } else if (trasPunto && extensiones.has(id) && /^\s*\(/.test(m.slice(pos + id.length, pos + id.length + 5))) {
        destino = { nombre: extensiones.get(id) };
      }
      if (!destino) continue;
      const origen = ordenados.find((t) => t.ini <= pos && pos < t.fin);
      if (!origen || origen.nombre === destino.nombre) continue;
      const mi = origen.miembros.find((x) => x.ini <= pos && pos < x.fin);
      // Una propiedad que se llama igual que un tipo (MenuTimings.ResumeGrace) no es una mención.
      const sigue = m.slice(pos + id.length, pos + id.length + 40).trimStart();
      if (mi && (/^=(?![=>])/.test(sigue) || (mi.nombre === id && /^(\{|=>|;)/.test(sigue)))) continue;
      let modo = 'usa';
      if (!mi && origen.bases.some((b) => b.replace(/<.*/, '') === id)) modo = 'implementa';
      else if (/\bnew\s*$/.test(previo) && /^\s*[({[]/.test(m.slice(pos + id.length, pos + id.length + 5))) modo = 'crea';
      else if (mi && (mi.clase === 'campo' || mi.clase === 'evento')) modo = 'guarda';
      const clave = `${origen.nombre}>${destino.nombre}`;
      if (!acum.has(clave)) acum.set(clave, { de: origen.nombre, a: destino.nombre, n: 0, modos: new Set(), en: new Map() });
      const x = acum.get(clave);
      x.n++;
      x.modos.add(modo);
      const l = a.linea(pos), k = mi ? mi.nombre : '';
      if (!x.en.has(k)) x.en.set(k, l);
    }
    for (const x of acum.values()) {
      rel.push({ de: x.de, a: x.a, n: x.n, modos: [...x.modos].sort(), en: [...x.en].map(([miembro, l]) => ({ miembro, linea: l })) });
    }
  }
  return rel;
}


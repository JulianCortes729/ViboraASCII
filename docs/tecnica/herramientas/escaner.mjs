// Parte 1 de la documentación: todo lo que se puede sacar del repositorio sin que nadie
// lo escriba a mano. Solo lee; no modifica nada del juego.

import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join, basename } from 'node:path';
import { execFileSync } from 'node:child_process';
import { hash, leerCSharp, relacionar } from './csharp.mjs';

/** Qué se escanea. Fuera de estas carpetas nada influye en la documentación. */
const RAICES = ['Assets', 'Packages', 'ProjectSettings'];
const DOCS = ['docs']; // se listan en el explorador; no cuentan para el commit del juego

/** Terceros o generado: no se listan ni se analizan. */
const EXCLUIDO = [
  /^Assets\/TextMesh Pro\//, /\.meta$/, /\.csproj$/, /\.slnx?$/, /~$/,
  /^docs\/tecnica\//,
  /^Packages\/(?!manifest\.json$|packages-lock\.json$)/,
];

const EXT_TEXTO = /\.(cs|asmdef|rsp|asset|unity|inputactions|json|txt|md|mat|shader)$/i;

function listar(raiz, rel, salida) {
  const dir = join(raiz, rel);
  if (!existsSync(dir)) return;
  for (const e of readdirSync(dir, { withFileTypes: true }).sort((a, b) => (a.name < b.name ? -1 : 1))) {
    const r = `${rel}/${e.name}`;
    if (EXCLUIDO.some((x) => x.test(e.isDirectory() ? `${r}/` : r))) continue;
    if (e.isDirectory()) listar(raiz, r, salida);
    else salida.push(r);
  }
}

const git = (raiz, ...args) => {
  try {
    return execFileSync('git', ['-C', raiz, ...args], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim();
  } catch { return null; }
};

function leerGit(raiz) {
  // El commit que importa es el último que tocó el juego: si fuera HEAD, versionar la propia
  // documentación la dejaría "atrasada" enseguida.
  const l = git(raiz, 'log', '-1', '--format=%H%x09%cs%x09%s', '--', ...RAICES);
  if (!l) return { disponible: false };
  const [commit, fecha, ...asunto] = l.split('\t');
  const sucios = (git(raiz, 'status', '--porcelain', '--', ...RAICES) || '').split('\n').filter(Boolean).map((x) => x.slice(3));
  return { disponible: true, commit, corto: commit.slice(0, 7), fecha, asunto: asunto.join('\t'), sucios };
}

function tipoDeArchivo(r) {
  if (/^docs\//.test(r)) return 'documentación';
  if (/^Assets\/Tests\//.test(r)) return 'test';
  if (/\.cs$/.test(r)) return 'script';
  if (/\.(asmdef|rsp|inputactions)$|^Packages\/|^ProjectSettings\/|^Assets\/Settings\//.test(r)) return 'configuración';
  if (/\.unity$/.test(r)) return 'escena';
  return 'recurso';
}

/** Lee un escalar del YAML de Unity; las cadenas partidas en varias líneas se rearman. */
function yamlTexto(txt, clave) {
  const r = txt.match(new RegExp(`^  ${clave}: (.*)$`, 'm'));
  if (!r) return null;
  const q = r[1][0];
  if (q !== '"' && q !== "'") return r[1].trim();
  const ini = r.index + r[0].length - r[1].length + 1;
  let fin = ini;
  for (; fin < txt.length; fin++) {
    if (q === '"' && txt[fin] === '\\') { fin++; continue; }
    if (txt[fin] === q) { if (q === "'" && txt[fin + 1] === "'") { fin++; continue; } break; }
  }
  // Plegado de YAML: un salto simple es un espacio; n saltos seguidos son n-1 saltos. Unity
  // conserva los espacios antes del salto (son parte del mapa), así que no se recortan.
  let v = txt.slice(ini, fin).replace(/\n((?:[ \t]*\n)*)[ \t]*/g, (_, vac) => {
    const n = (vac.match(/\n/g) || []).length;
    return n === 0 ? ' ' : '\n'.repeat(n);
  });
  if (q === '"') v = v.replace(/\\(x[0-9A-Fa-f]{2}|n|"|\\| )/g, (_, e) => (e === 'n' ? '\n' : e[0] === 'x' ? String.fromCharCode(parseInt(e.slice(1), 16)) : e));
  return v;
}

function leerNiveles(textos, guids) {
  const cat = textos['Assets/Levels/LevelCatalog.asset'];
  if (!cat) return [];
  const orden = [...cat.matchAll(/^  - \{fileID: \d+, guid: (\w+)/gm)].map((x) => guids[x[1]]).filter(Boolean);
  return orden.map((ruta, i) => {
    const t = textos[ruta], num = (k) => Number(yamlTexto(t, k));
    const mapa = yamlTexto(t, '_map') ?? '';
    return {
      numero: i + 1, ruta, nombre: yamlTexto(t, '_displayName'), mapa,
      transitables: (mapa.match(/[.@0]/g) || []).length,
      objetivo: num('_foodTarget'), largo: num('_initialLength'), direccion: num('_startDirection'),
      base: num('_baseTicksPerSecond'), porManzana: num('_speedPerFood'), maxima: num('_maxTicksPerSecond'),
    };
  });
}

function leerEscena(txt, guids) {
  if (!txt) return [];
  const bloques = txt.split(/^--- /m).slice(1).map((b) => ({ id: b.match(/&(-?\d+)/)?.[1], clase: b.match(/^!u!(\d+)/)?.[1], b }));
  const objetos = bloques.filter((x) => x.clase === '1').map((x) => ({ id: x.id, nombre: x.b.match(/m_Name: (.*)/)?.[1], componentes: [] }));
  const dueño = new Map(objetos.map((o) => [o.id, o]));
  const nombreDe = new Map();
  for (const x of bloques) {
    const go = dueño.get(x.b.match(/m_GameObject: \{fileID: (-?\d+)/)?.[1]);
    if (!go) continue;
    const ident = x.b.match(/m_EditorClassIdentifier: .*::(\S+)/)?.[1];
    if (!ident) continue;
    const corto = ident.split('.').pop();
    nombreDe.set(x.id, corto);
    go.componentes.push({ tipo: corto, propio: ident.startsWith('Vibora.'), bloque: x.b, campos: [] });
  }
  for (const o of objetos) for (const c of o.componentes) {
    if (c.propio) for (const r of c.bloque.matchAll(/^  (_\w+): (.*)$/gm)) {
      const ref = r[2].match(/\{fileID: (-?\d+)(?:, guid: (\w+))?/);
      let valor = r[2];
      if (ref) valor = ref[2] ? (guids[ref[2]] ?? `guid ${ref[2]}`) : (nombreDe.get(ref[1]) ?? (ref[1] === '0' ? 'sin asignar' : ref[1]));
      if (valor !== '') c.campos.push({ nombre: r[1], valor, ref: Boolean(ref) });
    }
    delete c.bloque;
  }
  return objetos.filter((o) => o.componentes.length).map(({ nombre, componentes }) => ({ nombre, componentes }));
}

function leerAcciones(txt, escenaTxt) {
  if (!txt) return [];
  const j = JSON.parse(txt);
  const lista = [];
  for (const mapa of j.maps) for (const a of mapa.actions) {
    lista.push({
      mapa: mapa.name, nombre: a.name, tipo: a.type,
      teclas: mapa.bindings.filter((b) => b.action === a.name && !b.isComposite).map((b) => b.path),
    });
  }
  return lista;
}

function contarTests(txt) {
  // Casos declarados: [Test] y cada [TestCase(...)]. Los [TestCaseSource] y [Values] se
  // multiplican al correr, así que el número real del Test Runner es mayor o igual.
  return (txt.match(/\[(?:Test|UnityTest|TestCase)\b(?!Source)/g) || []).length;
}

export function escanear(raiz) {
  const rutas = [];
  for (const r of [...RAICES, ...DOCS]) listar(raiz, r, rutas);

  const archivos = {}, textos = {}, cs = [], guids = {};
  for (const r of rutas) {
    const crudo = readFileSync(join(raiz, r));
    // Igual que git: sin bytes nulos al principio es texto. Si no, un checkout con otro fin de línea parecería un cambio.
    const esTexto = EXT_TEXTO.test(r) || !crudo.subarray(0, 8000).includes(0);
    const txt = esTexto ? crudo.toString('utf8').replace(/\r\n/g, '\n') : null;
    archivos[r] = { hash: hash(esTexto ? txt : crudo), tipo: tipoDeArchivo(r) };
    if (esTexto && crudo.length < 3_000_000) {
      textos[r] = txt;
      if (/\.(cs|asmdef|json|inputactions|rsp)$/.test(r)) archivos[r].lineas = txt.split('\n').length - (txt.endsWith('\n') ? 1 : 0);
    }
    if (/\.cs$/.test(r)) cs.push(leerCSharp(txt, r));
    const meta = join(raiz, `${r}.meta`);
    if (existsSync(meta)) {
      const g = readFileSync(meta, 'utf8').match(/^guid: (\w+)/m);
      if (g) guids[g[1]] = r;
    }
  }

  // Asambleas: cada .cs pertenece al .asmdef de la carpeta más cercana hacia arriba.
  const asambleas = rutas.filter((r) => /\.asmdef$/.test(r)).map((r) => {
    const j = JSON.parse(textos[r]);
    const refs = (j.references || []).map((x) => {
      const g = x.replace(/^GUID:/, '');
      return x.startsWith('GUID:') && guids[g] ? basename(guids[g], '.asmdef') : x;
    });
    return {
      nombre: j.name, ruta: r, carpeta: r.slice(0, r.lastIndexOf('/')), referencias: refs,
      sinMotor: Boolean(j.noEngineReferences), soloEditor: (j.includePlatforms || []).includes('Editor'),
      esTest: /Tests/.test(j.name),
    };
  });
  const asambleaDe = (r) => asambleas.filter((a) => r.startsWith(`${a.carpeta}/`)).sort((a, b) => b.carpeta.length - a.carpeta.length)[0]?.nombre ?? '(sin asamblea)';

  const produccion = cs.filter((a) => archivos[a.ruta].tipo !== 'test');
  const pruebas = cs.filter((a) => archivos[a.ruta].tipo === 'test');
  const tipos = {};
  for (const a of produccion) {
    archivos[a.ruta].tipos = a.tipos.map((t) => t.nombre);
    archivos[a.ruta].asamblea = asambleaDe(a.ruta);
    for (const t of a.tipos) {
      if (tipos[t.nombre]) throw new Error(`Dos tipos con el mismo nombre: ${t.nombre} (${tipos[t.nombre].archivo} y ${t.archivo})`);
      tipos[t.nombre] = { ...t, asamblea: asambleaDe(a.ruta), usings: a.usings };
    }
  }
  const relaciones = relacionar(produccion).sort((a, b) => (a.de + a.a < b.de + b.a ? -1 : 1));

  // Qué tests mencionan a cada tipo de producción (por nombre, sin comentarios).
  const cortos = new Map(Object.values(tipos).filter((t) => !t.nombre.includes('.')).map((t) => [t.nombre, t]));
  const tests = pruebas.map((a) => {
    archivos[a.ruta].asamblea = asambleaDe(a.ruta);
    const menciona = [...new Set(a.tapado.match(/[\p{L}_][\p{L}\p{N}_]*/gu) || [])].filter((x) => cortos.has(x)).sort();
    return { ruta: a.ruta, nombre: basename(a.ruta, '.cs'), casos: contarTests(a.tapado), menciona, asamblea: archivos[a.ruta].asamblea };
  });

  const manifest = textos['Packages/manifest.json'] ? JSON.parse(textos['Packages/manifest.json']).dependencies : {};
  const ps = textos['ProjectSettings/ProjectSettings.asset'] ?? '';
  const ajuste = (k) => ps.match(new RegExp(`^  ${k}: (.*)$`, 'm'))?.[1] ?? null;
  const escenaRuta = 'Assets/Scenes/Game.unity';
  const settings = {};
  for (const r of ['Assets/Settings/MenuConfig.asset']) {
    if (textos[r]) settings[r] = [...textos[r].matchAll(/^  (_\w+): (.+)$/gm)].map((x) => [x[1], x[2]]);
  }
  const paleta = textos['Assets/Settings/AsciiPalette.asset'];
  if (paleta) {
    settings['Assets/Settings/AsciiPalette.asset'] = [...paleta.matchAll(/^  (_\w+):\n    _glyph: (.*)\n    _color: \{r: ([\d.]+), g: ([\d.]+), b: ([\d.]+)/gm)].map((x) => {
      const hex = [x[3], x[4], x[5]].map((v) => Math.round(Number(v) * 255).toString(16).padStart(2, '0')).join('');
      const g = x[2].trim().replace(/^'(.*)'$/, '$1').replace(/^"\\x([0-9A-F]{2})"$/i, (_, h) => String.fromCharCode(parseInt(h, 16)));
      return [x[1], g, `#${hex}`];
    });
  }

  return {
    archivos, tipos, relaciones, tests, asambleas,
    paquetes: manifest,
    niveles: leerNiveles(textos, guids),
    escena: { ruta: escenaRuta, objetos: leerEscena(textos[escenaRuta], guids) },
    acciones: leerAcciones(textos['Assets/Settings/InputSystem_Actions.inputactions']),
    settings,
    proyecto: {
      nombre: ajuste('productName'), empresa: ajuste('companyName'), version: ajuste('bundleVersion'),
      unity: (readFileSync(join(raiz, 'ProjectSettings/ProjectVersion.txt'), 'utf8').match(/m_EditorVersion: (.*)/) || [])[1]?.trim(),
      runInBackground: ajuste('runInBackground') === '1',
    },
    git: leerGit(raiz),
    textos,
    fuentes: Object.fromEntries(produccion.map((a) => [a.ruta, a.src])),
    tapados: Object.fromEntries(produccion.map((a) => [a.ruta, a.tapado])),
  };
}

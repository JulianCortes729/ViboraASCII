// Prueba de punta a punta del mecanismo de actualización. Trabaja sobre una copia temporal del
// proyecto: cambia código ahí, actualiza, mira qué detecta y borra la copia. El proyecto real
// solo se lee, y al final se comprueba que quedó igual byte por byte. Los grupos no dependen
// entre sí: cada uno usa su propia copia y corren a la vez.

import { cpSync, mkdtempSync, rmSync, readFileSync, writeFileSync, existsSync, readdirSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';
import { tmpdir } from 'node:os';
import { execFile } from 'node:child_process';
import { hash } from './csharp.mjs';

const COPIAR = ['Assets', 'Packages', 'ProjectSettings', 'docs', 'CLAUDE.md', 'README.md'];
const LOOP = 'Assets/Scripts/Core/GameLoop.cs', FLUJOS = 'docs/tecnica/conocimiento/flujos.md';

function huellas(dir, base = dir, r = {}) {
  for (const n of readdirSync(dir)) {
    const p = join(dir, n);
    if (statSync(p).isDirectory()) huellas(p, base, r); else r[relative(base, p).replaceAll('\\', '/')] = hash(readFileSync(p, 'latin1'));
  }
  return r;
}
const iguales = (a, b) => JSON.stringify(a) === JSON.stringify(b);
const deCarpetas = (raiz, l) => Object.fromEntries(l.map((d) => [d, huellas(join(raiz, d))]));

const copiar = (de, a) => { for (const x of COPIAR) if (existsSync(join(de, x))) cpSync(join(de, x), join(a, x), { recursive: true, filter: (s) => !s.replaceAll('\\', '/').includes('/Assets/TextMesh Pro') }); };
const correr = (tmp, args) => new Promise((ok) => execFile(process.execPath, [join(tmp, 'docs/tecnica/herramientas/doc.mjs'), ...args], { encoding: 'utf8', maxBuffer: 1 << 26 }, (err, sal, er) => ok({ cod: err ? err.code : 0, txt: sal + er })));

/** Lo que necesita un grupo para trabajar sobre su copia. Junta su informe para no mezclarlo con otros. */
function banco(tmp) {
  const b = { mal: 0, lineas: [] };
  b.titulo = (t) => b.lineas.push(t);
  b.comprobar = (texto, ok, detalle = '') => { b.lineas.push(`  ${ok ? 'bien' : 'MAL '}  ${texto}${ok ? '' : `\n        ${detalle}`}`); if (!ok) b.mal++; };
  b.doc = (...args) => correr(tmp, args);
  b.leer = (r) => readFileSync(join(tmp, r), 'utf8');
  b.escribir = (r, t) => writeFileSync(join(tmp, r), t);
  b.borrar = (r) => rmSync(join(tmp, r));
  b.cambiar = (r, de, a) => { const t = b.leer(r); if (t.search(de) < 0) throw new Error(`La prueba busca "${de}" en ${r} y no está: hay que actualizar probar.mjs`); b.escribir(r, t.replace(de, () => a)); };
  b.estado = () => JSON.parse(b.leer('docs/tecnica/estado.json'));
  b.datos = () => JSON.parse(b.leer('docs/tecnica/index.html').match(/<script type="application\/json" id="datos">([\s\S]*?)<\/script>/)[1]);
  b.manual = () => deCarpetas(tmp, ['docs/tecnica/conocimiento', 'docs/tecnica/notas']);
  return b;
}

async function cambioYConfirmacion({ titulo, comprobar, doc, leer, escribir, cambiar, estado, datos, manual }) {
  const original = leer(LOOP), escritos = manual();
  titulo('1. Sin cambios');
  const h1 = leer('docs/tecnica/index.html'), e1 = leer('docs/tecnica/estado.json');
  let r = await doc('generar');
  comprobar('generar dos veces da los mismos bytes', h1 === leer('docs/tecnica/index.html') && e1 === leer('docs/tecnica/estado.json'));
  r = await doc('revisar');
  comprobar('revisar dice que está al día', r.cod === 0, r.txt);

  titulo('2. Cambia el comportamiento de un método documentado (GameLoop.Step)');
  const linea = datos().datos.tipos.GameLoop.l;
  cambiar(LOOP, /(?<=public StepOutcome Step\(\)\s*\{)/, ' int pruebaDocumentacion = 1;');
  cambiar(LOOP, 'using System;', '// línea de prueba\n// otra\nusing System;');
  const h2 = leer('docs/tecnica/index.html');
  r = await doc('revisar');
  comprobar('revisar avisa y sale con 1', r.cod === 1 && r.txt.includes('GameLoop.Step'), r.txt);
  comprobar('revisar no escribe nada', h2 === leer('docs/tecnica/index.html'));
  comprobar('marca las explicaciones que citan el método', /\n {2}partida: [^\n]*GameLoop/.test(r.txt) && /\n {2}flujo-paso: [^\n]*GameLoop\.Step/.test(r.txt), r.txt);
  comprobar('no marca lo que no lo cita', !/\n {2}(sonido|flujo-volumen|observer): /.test(r.txt), r.txt);
  r = await doc('generar');
  comprobar('el HTML muestra el código nuevo', leer('docs/tecnica/index.html').includes('pruebaDocumentacion'));
  comprobar('los números de línea se corrigieron solos', datos().datos.tipos.GameLoop.l === linea + 2, `${linea} → ${datos().datos.tipos.GameLoop.l}`);
  comprobar('las explicaciones quedaron intactas', iguales(escritos, manual()));
  comprobar('la página del sistema avisa que puede estar desactualizada', datos().paginas['sistemas/partida'].h.includes('class="aviso'));
  comprobar('el historial registra el cambio', JSON.stringify(estado().historial[0]).includes('GameLoop.Step'));
  r = await doc('generar');
  comprobar('volver a generar no borra el aviso', Object.keys(datos().meta).length > 0 && datos().meta.pendientes > 0);

  titulo('3. Confirmar una revisión');
  await doc('confirmar', 'partida');
  r = await doc('revisar');
  comprobar('la confirmada deja de figurar y las otras siguen', !/\n {2}partida: /.test(r.txt) && /\n {2}flujo-paso: /.test(r.txt), r.txt);

  titulo('4. Deshacer el cambio');
  escribir(LOOP, original);
  await doc('generar');
  await doc('confirmar', 'partida');
  r = await doc('revisar');
  comprobar('vuelve a estar al día', r.cod === 0, r.txt);
}

async function comentariosYClases({ leer, titulo, comprobar, doc, escribir, borrar }) {
  const original = leer(LOOP);
  titulo('5. Cambia solo un comentario');
  escribir(LOOP, `// comentario nuevo\n${original}`);
  let r = await doc('revisar');
  comprobar('no pide revisar explicaciones', !r.txt.includes('Explicaciones para revisar'), r.txt);
  comprobar('avisa que el HTML tiene líneas viejas', r.cod === 1, r.txt);
  escribir(LOOP, original);

  titulo('6. Clase nueva y dependencia nueva');
  escribir('Assets/Scripts/Core/PruebaDoc.cs', 'namespace Vibora.Core\n{\n    public sealed class PruebaDoc { private readonly GridModel _grid; public PruebaDoc(GridModel grid) { _grid = grid; } }\n}\n');
  r = await doc('revisar');
  comprobar('figura como nueva y sin explicar', /Sin explicar:[\s\S]*PruebaDoc/.test(r.txt), r.txt);
  comprobar('detecta la relación nueva', /PruebaDoc > GridModel/.test(r.txt), r.txt);
  borrar('Assets/Scripts/Core/PruebaDoc.cs');
}

async function bajas({ titulo, comprobar, doc, leer, escribir, borrar, datos, manual }) {
  const original = leer(LOOP), escritos = manual();
  titulo('7. Se renombra un método citado');
  escribir(LOOP, original.replaceAll('SpawnFood', 'SpawnFoodRenombrado'));
  let r = await doc('generar');
  comprobar('la referencia rota se informa', /Referencias rotas:[\s\S]*GameLoop\.SpawnFood/.test(r.txt), r.txt);
  comprobar('la explicación se conserva y la referencia se ve rota', datos().paginas['flujos/flujo-comer'].h.includes('rota') && iguales(escritos, manual()));
  comprobar('validar sale con 1', (await doc('validar')).cod === 1);
  escribir(LOOP, original);
  await doc('generar');

  titulo('8. Desaparece un archivo de explicaciones');
  const flujos = leer(FLUJOS), h8 = leer('docs/tecnica/index.html');
  borrar(FLUJOS);
  r = await doc('generar');
  comprobar('generar se niega y dice cuáles faltan', r.cod === 2 && r.txt.includes('flujo-paso') && h8 === leer('docs/tecnica/index.html'), r.txt);
  escribir(FLUJOS, flujos);

  titulo('9. Estado final');
  await doc('generar');
  r = await doc('revisar');
  comprobar('con todo restaurado, al día', r.cod === 0, r.txt);
  comprobar('las explicaciones terminan igual que al empezar', iguales(escritos, manual()));
}

export async function probar(raiz) {
  const PROPIAS = ['Assets', 'docs/tecnica'];
  const antes = deCarpetas(raiz, PROPIAS);
  const tmp = mkdtempSync(join(tmpdir(), 'vibora-doc-'));
  let mal = 0;
  try {
    // La copia no tiene git: se parte de una generación confirmada para comparar contra algo conocido.
    const base = join(tmp, 'base');
    copiar(raiz, base);
    await correr(base, ['generar', '--aceptar-bajas']);
    await correr(base, ['confirmar', '--todo']);
    const grupos = await Promise.all([cambioYConfirmacion, comentariosYClases, bajas].map(async (f, i) => {
      const dir = join(tmp, String(i));
      copiar(base, dir);
      const b = banco(dir);
      await f(b);
      return b;
    }));
    for (const b of grupos) { console.log(b.lineas.join('\n')); mal += b.mal; }
  } finally {
    rmSync(tmp, { recursive: true, force: true });
  }
  const intacto = iguales(antes, deCarpetas(raiz, PROPIAS));
  console.log(`  ${intacto ? 'bien' : 'MAL '}  el proyecto real no cambió`);
  if (!intacto) mal++;
  console.log(mal ? `\n${mal} comprobaciones fallaron.` : '\nTodas las comprobaciones pasaron.');
  return mal ? 1 : 0;
}

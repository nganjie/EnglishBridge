// Vérifie la bibliothèque SCSS `ds` : tous les mixins compilent, et un jeton inconnu
// arrête la compilation avec un message qui le nomme. Lancé par `npm run test:styles`.
import * as sass from 'sass';

const loadPaths = ['src/styles', 'node_modules'];
let failures = 0;

function compile(source) {
  return sass.compileString(source, { loadPaths, syntax: 'scss' }).css;
}

function expectOk(name, source) {
  try {
    compile(source);
    console.log(`ok   ${name}`);
  } catch (e) {
    failures++;
    console.error(`FAIL ${name}\n${e.message}`);
  }
}

function expectError(name, source, fragment) {
  try {
    compile(source);
    failures++;
    console.error(`FAIL ${name} : la compilation aurait dû échouer`);
  } catch (e) {
    if (e.message.includes(fragment)) {
      console.log(`ok   ${name}`);
    } else {
      failures++;
      console.error(`FAIL ${name} : message inattendu\n${e.message}`);
    }
  }
}

expectOk(
  'toutes les fonctions et mixins',
  `@use 'ds';
  .a {
    color: ds.color(text); background: ds.tone(mint, bg); padding: ds.space(4);
    border-radius: ds.radius(lg); box-shadow: ds.shadow(md); z-index: ds.z(nav);
    background-image: ds.gradient(hero); width: ds.size(touch);
    @include ds.text(title); @include ds.surface(raised); @include ds.focus-ring;
    @include ds.transition; @include ds.truncate(2); @include ds.skeleton; @include ds.hero;
    @include ds.page-container; @include ds.tone-variants;
    @include ds.up(md) { color: ds.color(accent); }
    @include ds.below(lg) { color: ds.color(accent); }
  }
  .b { @include ds.button(cta, lg); } .c { @include ds.icon-button(ghost, sm); }
  .d { @include ds.chip(sky); } .e { @include ds.filter-chip; } .f { @include ds.badge; }
  .g { @include ds.segmented; @include ds.segmented-strong; } .h { @include ds.progress-bar(mint); }
  .i { @include ds.table; } .j { @include ds.table-scroll; } .k { @include ds.alert(warning); @include ds.alert-variants; }
  .l { @include ds.toast; } .m { @include ds.field; } .n { @include ds.input-with-icon; }
  .o { @include ds.field-label; @include ds.field-error; @include ds.field-hint; }`,
);
expectOk('styles globaux', `@use 'base/root'; @use 'base/reset'; @use 'base/elements';`);
expectError('couleur inconnue', `@use 'ds'; .a { color: ds.color(txt); }`, 'Jeton de couleur inconnu : txt');
expectError('espacement inconnu', `@use 'ds'; .a { padding: ds.space(9); }`, 'espacement inconnu : 9');
expectError('ton inconnu', `@use 'ds'; .a { color: ds.tone(pink); }`, 'Ton inconnu : pink');
expectError('style de texte inconnu', `@use 'ds'; .a { @include ds.text(huge); }`, 'Style de texte inconnu : huge');
expectError('variante de bouton inconnue', `@use 'ds'; .a { @include ds.button(fancy); }`, 'Variante de bouton inconnue : fancy');
expectError('point de rupture inconnu', `@use 'ds'; .a { @include ds.up(xxl) { color: red; } }`, 'Point de rupture inconnu : xxl');

if (failures > 0) {
  console.error(`\n${failures} vérification(s) en échec`);
  process.exit(1);
}
console.log('\nBibliothèque ds : toutes les vérifications passent');

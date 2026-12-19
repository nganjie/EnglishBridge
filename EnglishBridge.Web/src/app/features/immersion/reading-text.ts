/** Morceau d'une phrase : un mot cliquable ou ce qui l'entoure (espaces, ponctuation). */
export interface TextToken {
  text: string;
  word: boolean;
}

export interface TextSentence {
  text: string;
  tokens: TextToken[];
}

const SENTENCE = /[^.!?…]+(?:[.!?…]+["'’”)\]]*)?\s*/g;
const TOKEN = /\p{L}[\p{L}'’-]*\p{L}|\p{L}|[^\p{L}]+/gu;

/**
 * Découpe un texte anglais en paragraphes, phrases et mots, pour que chaque mot soit cliquable et emporte
 * sa phrase (spec immersion, IM4).
 */
export function splitText(text: string): TextSentence[][] {
  return text
    .split(/\n\s*\n|\r?\n/)
    .map((p) => p.trim())
    .filter((p) => p.length > 0)
    .map((paragraph) =>
      (paragraph.match(SENTENCE) ?? [paragraph]).map((sentence) => ({
        text: sentence.trim(),
        tokens: (sentence.match(TOKEN) ?? []).map((t) => ({ text: t, word: /^\p{L}/u.test(t) })),
      })),
    );
}

/** Forme comparée d'un mot, comme côté API : minuscules, apostrophe droite. */
export function wordKey(word: string): string {
  return word.toLowerCase().replace(/[’‘]/g, "'");
}

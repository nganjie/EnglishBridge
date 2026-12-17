import { Tone } from './ui/tone';

export interface DomainVisual {
  icon: string;
  tone: Tone;
}

const KEYWORDS: Array<[RegExp, string]> = [
  [/famil|relation|personne|quotidien|maison/i, 'users'],
  [/nourrit|cuisine|repas|aliment|restaurant/i, 'utensils'],
  [/voyage|transport|tourisme|ville/i, 'plane'],
  [/travail|métier|bureau|entreprise|profession/i, 'briefcase'],
  [/communic|convers|parler|expression/i, 'message-circle'],
  [/loisir|culture|musique|sport|cinéma/i, 'headphones'],
  [/grammaire|base|fondament/i, 'graduation-cap'],
];

const TONES: Tone[] = ['violet', 'coral', 'sky', 'mint', 'sun'];

/**
 * Icône et ton d'un domaine, déduits de son nom et de sa position :
 * le contenu ne porte pas d'illustration, l'interface en choisit une stable.
 */
export function domainVisual(name: string, index: number): DomainVisual {
  const icon = KEYWORDS.find(([pattern]) => pattern.test(name))?.[1] ?? 'layers';
  return { icon, tone: TONES[index % TONES.length] };
}

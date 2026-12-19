import { splitText, wordKey } from './reading-text';

describe('splitText', () => {
  it('découpe en paragraphes, phrases et mots, ponctuation à part', () => {
    const paragraphs = splitText('I woke up early. It’s cold!\n\nThe well-known café opened.');

    expect(paragraphs.length).toBe(2);
    expect(paragraphs[0].map((s) => s.text)).toEqual(['I woke up early.', 'It’s cold!']);
    const words = paragraphs[0][1].tokens.filter((t) => t.word).map((t) => t.text);
    expect(words).toEqual(['It’s', 'cold']);
    expect(paragraphs[1][0].tokens.filter((t) => t.word).map((t) => t.text)).toEqual(['The', 'well-known', 'café', 'opened']);
    expect(paragraphs[0][0].tokens.map((t) => t.text).join('')).toBe('I woke up early. ');
  });

  it('garde une phrase sans ponctuation finale', () => {
    expect(splitText('No full stop here')[0][0].text).toBe('No full stop here');
  });

  it('compare les mots sans la casse ni l’apostrophe typographique', () => {
    expect(wordKey('It’s')).toBe("it's");
  });
});

/** Intervalle court et lisible, affiché sous un bouton de note : « 1 min », « 10 min », « 3 j », « 2 mois », « 1 an ». */
export function formatInterval(seconds: number): string {
  const minutes = Math.round(seconds / 60);
  if (minutes < 60) {
    return `${Math.max(minutes, 1)} min`;
  }

  const hours = Math.round(minutes / 60);
  if (hours < 24) {
    return `${hours} h`;
  }

  const days = Math.round(hours / 24);
  if (days < 31) {
    return `${days} j`;
  }

  const months = Math.round(days / 30.4);
  if (months < 12) {
    return `${months} mois`;
  }

  const years = Math.round((days / 365) * 10) / 10;
  return `${years.toLocaleString('fr-FR')} ${years >= 2 ? 'ans' : 'an'}`;
}

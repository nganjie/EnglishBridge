/** Entrée de navigation de l'espace apprenant. N'y figurent que les fonctionnalités livrées. */
export interface NavItem {
  label: string;
  /** Nom d'icône Lucide enregistré dans shared/icons.ts (NAMED_ICONS). */
  icon: string;
  link: string;
  exact: boolean;
}

export const LEARNER_NAV: NavItem[] = [{ label: 'Parcours', icon: 'book-open', link: '/', exact: true }];

export const ADMIN_NAV_ITEM: NavItem = { label: 'Administration', icon: 'settings', link: '/admin', exact: false };

/** Entrée de navigation de l'espace apprenant. N'y figurent que les fonctionnalités livrées. */
export interface NavItem {
  label: string;
  /** Nom d'icône Lucide enregistré dans shared/icons.ts (NAMED_ICONS). */
  icon: string;
  link: string;
  exact: boolean;
  /** Absente de la barre d'onglets du mobile, trop étroite (accessible depuis le profil). */
  sidebarOnly?: boolean;
}

export const LEARNER_NAV: NavItem[] = [
  { label: 'Parcours', icon: 'book-open', link: '/', exact: true },
  { label: 'Session', icon: 'layers', link: '/session', exact: false },
  { label: 'Réviser', icon: 'rotate-ccw', link: '/reviser', exact: false },
  { label: 'Tests', icon: 'clipboard-check', link: '/tests', exact: false, sidebarOnly: true },
  { label: 'Écrire', icon: 'pencil', link: '/ecrire', exact: false, sidebarOnly: true },
  { label: 'Parler', icon: 'message-circle', link: '/parler', exact: false, sidebarOnly: true },
  { label: 'Immersion', icon: 'headphones', link: '/immersion', exact: false, sidebarOnly: true },
  { label: 'Progression', icon: 'chart-column', link: '/progression', exact: false },
];

export const PROFILE_NAV_ITEM: NavItem = { label: 'Profil', icon: 'user', link: '/profil', exact: false };

export const ADMIN_NAV_ITEM: NavItem = { label: 'Administration', icon: 'settings', link: '/admin', exact: false };

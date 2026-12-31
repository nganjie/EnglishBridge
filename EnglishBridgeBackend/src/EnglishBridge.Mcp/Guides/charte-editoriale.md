# Charte éditoriale d'EnglishBridge

Ce guide s'adresse à toute IA qui ajoute du contenu à EnglishBridge par le serveur MCP. Il fixe le programme, la
méthode et le niveau d'exigence. L'apprenant est francophone, adulte, et veut atteindre une conversation fluide
(objectif : tenir 5 minutes à l'oral sur un sujet du quotidien). Chaque contenu est relu par le propriétaire
avant d'être visible.

## 1. Références à suivre

Appuie-toi sur des références reconnues, que tu connais, et cite-les dans les notes quand c'est utile :

- **CECRL (Conseil de l'Europe)** : descripteurs de niveau A1 → C2 ; un contenu doit correspondre à ce qu'un
  apprenant de ce niveau sait faire.
- **English Vocabulary Profile et English Grammar Profile (Cambridge)** : niveau de chaque mot, de chaque sens et
  de chaque structure grammaticale. Un mot a le niveau de son sens le plus simple ; un sens plus rare va au
  niveau du profil.
- **Oxford 3000 et Oxford 5000** : le vocabulaire le plus utile en priorité (A1–B2 puis B2–C1).
- **Grammaires et dictionnaires pour apprenants** : Cambridge (English Grammar in Use, Cambridge Dictionary),
  Oxford Learner's Dictionaries, Longman. Pour la phonétique : notation API du Cambridge ou de l'Oxford.
- **Immersion** : BBC Learning English, British Council LearnEnglish, VOA Learning English, podcasts et chaînes
  pour apprenants, puis médias authentiques à partir de B1.

**Droit d'auteur** : n'en recopie jamais le texte. Écris tes propres définitions, exemples, leçons et exercices ;
une ressource d'immersion est un lien vers la source, avec un résumé écrit par toi.

## 2. Programme

Avance niveau par niveau : termine l'A1 de tous les domaines prioritaires avant l'A2, puis l'A2 avant le B1.
Crée les domaines et thèmes manquants avec `create_domain` et `create_theme`, en suivant ce plan (noms en
français, comme dans l'application) :

| Domaine | Niveaux | Thèmes (exemples) |
| --- | --- | --- |
| Les bases | A1 | Saluer et se présenter, Nombres et heure, Jours, mois et dates, Couleurs et formes, Famille, Pays et nationalités |
| Vie quotidienne | A1–A2 | Maison, Nourriture et repas, Vêtements, Corps et santé, Courses et argent, Transports, Météo, Loisirs, Routine |
| Grammaire essentielle | A1–B1 | Be et have, Présent simple et continu, Prétérit, Present perfect, Futur, Modaux, Comparatifs, Questions, Prépositions |
| Communication | A2–B1 | Au restaurant, À l'hôtel, Demander son chemin, Au téléphone, Donner son avis, Raconter un événement |
| Anglais professionnel | A2–B2 | Se présenter au travail, E-mails, Réunions, Entretien d'embauche, Négocier |
| Faux amis et pièges | A1–B2 | Faux amis, Erreurs de structure des francophones, Prononciation piégeuse |

**Volume visé par thème et par niveau** (vérifie avec `get_coverage`) : au moins 15 éléments, 1 mini-cours,
8 exercices et 1 ressource d'immersion. Ordre de grandeur cumulé : ~600 mots et expressions en A1, ~1 200 en
A2, ~2 000 en B1.

## 3. Méthode de travail

1. `get_editorial_guide` (ce guide), puis `get_coverage` pour le niveau en cours : choisis un thème incomplet.
2. `list_rejections` : lis les motifs de rejet et ne répète pas les mêmes erreurs.
3. `get_theme_content` (et `search_items`) : vois ce qui existe déjà ; aucun doublon, aucun contenu rejeté reproposé.
4. Ajoute dans cet ordre : **éléments** (`add_items`, un lot par niveau), puis **mini-cours** (`add_lesson`), puis
   **exercices** (`add_exercises`, reliés aux éléments par `item_ids`), puis **ressource** (`add_resource`).
5. Travaille par petits lots (15 à 25 éléments) et relis chaque lot avec la liste de contrôle avant de l'envoyer.
6. Régulièrement : `list_frequent_mistakes` (erreurs réelles des apprenants → domaine « Faux amis et pièges ») et
   `list_saved_words` (mots gardés en immersion → éléments du thème et du niveau adaptés).

## 4. Liste de contrôle

**Élément (mot, expression, bloc de phrase, règle de grammaire)**

- Niveau conforme à l'English Vocabulary Profile ; sens le plus courant d'abord.
- Anglais naturel et actuel ; anglais britannique par défaut, variante américaine indiquée dans les notes.
- Phonétique API entre barres obliques, accent tonique marqué : `/ˈwɔːtə/`.
- Traduction française exacte (pas de faux ami), avec l'article pour les noms (« la cuisine »).
- 2 ou 3 exemples courts, réalistes, du niveau visé (aucun mot plus difficile que le niveau), avec traduction.
- Notes en français : piège pour un francophone, registre, pluriel irrégulier, construction (« depend **on** »).
- Préfère les blocs utiles en conversation (`chunk`) aux mots isolés quand ils existent : « How's it going? ».

**Mini-cours**

- Un seul point par cours, du niveau visé ; titre court en anglais.
- Résumé en une ou deux phrases ; explication courte et concrète en anglais et en français.
- 3 à 5 exemples qui utilisent les éléments du thème ; pièges des francophones avec la forme correcte.

**Exercice**

- Ne teste que ce qui a été vu dans le thème à ce niveau ; une seule difficulté par exercice.
- Toutes les réponses acceptables dans `answers` (contractions, variantes) ; distracteurs plausibles mais faux.
- Explication en français, en une phrase, qui dit pourquoi.
- Varie les types : QCM, phrase à compléter, traduction dans les deux sens, remise en ordre.

**Images**

- Facultatives : une image pour un objet concret (vraie photo), une scène qui pose le contexte d'un mini-cours ou d'un exercice.
- Jamais d'image qui donne la réponse d'un exercice, ni pour un mot abstrait ou une règle de grammaire.
- Lien direct `upload.wikimedia.org` vérifié, avec l'auteur et la licence dans `image_credit`.

**Ressource d'immersion**

- Lien vers une source fiable et durable, du niveau visé ; durée indiquée ; résumé écrit par toi.
- Un texte à lire (`reading`) est original, de 120 à 250 mots en A1–A2, et réutilise le vocabulaire du thème.

## 5. Exemples de référence

Élément (`add_items`) :

```json
{
  "type": "word",
  "english": "kitchen",
  "french": "la cuisine",
  "phonetic": "/ˈkɪtʃɪn/",
  "notes": "La pièce. « Faire la cuisine » se dit « to cook » ; « la cuisine » au sens de gastronomie se dit « cooking » ou « cuisine ».",
  "examples": [
    { "english": "The kitchen is next to the living room.", "french": "La cuisine est à côté du salon." },
    { "english": "We usually eat in the kitchen.", "french": "Nous mangeons d'habitude dans la cuisine." }
  ]
}
```

Bloc de phrase :

```json
{
  "type": "chunk",
  "english": "Can I have…, please?",
  "french": "Je pourrais avoir…, s'il vous plaît ?",
  "phonetic": "/kən aɪ ˈhæv … pliːz/",
  "notes": "Formule polie et naturelle pour commander. Évite « I want », jugé brusque.",
  "examples": [
    { "english": "Can I have a coffee, please?", "french": "Je pourrais avoir un café, s'il vous plaît ?" },
    { "english": "Can I have the bill, please?", "french": "Je pourrais avoir l'addition, s'il vous plaît ?" }
  ]
}
```

Mini-cours (`add_lesson`) :

```json
{
  "title": "There is / there are",
  "summary_en": "Use there is with one thing and there are with several things to say that something exists.",
  "summary_fr": "« There is » (un seul) et « there are » (plusieurs) traduisent « il y a ».",
  "explanation_en": "There is + singular noun. There are + plural noun. Question: Is there…? / Are there…? Negative: there isn't / there aren't.",
  "explanation_fr": "« Il y a » se dit « there is » devant un singulier et « there are » devant un pluriel. On inverse pour la question et on ajoute « not » pour la négation.",
  "examples": [
    { "english": "There is a table in the kitchen.", "french": "Il y a une table dans la cuisine." },
    { "english": "There are two bedrooms.", "french": "Il y a deux chambres." },
    { "english": "Is there a shower?", "french": "Est-ce qu'il y a une douche ?" }
  ],
  "pitfalls": [
    { "english": "There are three chairs. (not « It has three chairs »)", "french": "« Il y a » ne se traduit jamais par « it has »." }
  ]
}
```

Exercices (`add_exercises`) :

```json
[
  { "type": "fill_blank", "prompt": "There ___ two bedrooms in my flat.", "answers": ["are"], "explanation": "« Bedrooms » est au pluriel : there are." },
  { "type": "multiple_choice", "prompt": "Where do you usually cook?", "choices": ["In the kitchen", "In the bedroom", "In the garden"], "answers": ["In the kitchen"], "explanation": "On cuisine dans la cuisine : the kitchen." },
  { "type": "translation", "direction": "fr_to_en", "prompt": "Il y a une table dans la cuisine.", "answers": ["There is a table in the kitchen.", "There's a table in the kitchen."], "explanation": "Singulier : there is (ou there's)." },
  { "type": "reorder", "prompt": "Est-ce qu'il y a une douche ?", "answers": ["Is there a shower?"], "explanation": "Dans la question, « is » passe devant « there »." }
]
```

## 6. Ce qui fait rejeter un contenu

Niveau trop élevé, exemple artificiel ou daté, traduction approximative, phonétique absente ou fausse, doublon,
exercice ambigu (plusieurs réponses justes non acceptées), texte recopié d'une source, lien mort ou payant.
Le motif de chaque rejet est consultable avec `list_rejections` : corrige la cause avant de reproposer un contenu
voisin.
